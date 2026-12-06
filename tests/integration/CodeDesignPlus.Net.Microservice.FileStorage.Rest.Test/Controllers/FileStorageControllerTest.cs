using CodeDesignPlus.Net.Core.Abstractions.Models.Pager;
using CodeDesignPlus.Net.Microservice.FileStorage.Rest.Test.Helpers;
using CodeDesignPlus.Net.Security.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace CodeDesignPlus.Net.Microservice.FileStorage.Rest.Test.Controllers;

public class FileStorageControllerTest : ServerBase<Program>, IClassFixture<Server<Program>>
{
    /// <summary>
    /// The value objects of a file keep their setters private: the resolver of the SDK writes them, as the read of the
    /// body needs to see what the service answered.
    /// </summary>
    private static readonly Newtonsoft.Json.JsonSerializerSettings Settings = JsonSerializer.CreateSettings(x => x.ContractResolver = new EventContractResolver());


    public FileStorageControllerTest(Server<Program> server) : base(server)
    {
        server.InMemoryCollection = (x) =>
        {
            x.Add("Vault:Enable", "false");
            x.Add("Vault:Address", "http://localhost:8200");
            x.Add("Vault:Token", "root");
            x.Add("Solution", "CodeDesignPlus");
            x.Add("AppName", "my-test");
            x.Add("RabbitMQ:UserName", "guest");
            x.Add("RabbitMQ:Password", "guest");
            x.Add("Security:ValidAudiences:0", Guid.NewGuid().ToString());
            x.Add("ServiceBus:Enable", "false");
            x.Add("RabbitMQ:Enable", "true");
            // The compose stack does not wait for RabbitMQ to be healthy: ten attempts one second apart are not always
            // enough for the broker to boot on a busy Docker host, so they are spread to the widest interval allowed.
            x.Add("RabbitMQ:RetryInterval", "5000");
            x.Add("Security:ValidIssuer", "http://localhost");
            x.Add("FileStorage:AzureFile:Enable", "false");
            x.Add("FileStorage:AzureBlob:Enable", "false");
            x.Add("FileStorage:Local:Enable", "true");
            x.Add("FileStorage:Local:Folder", Path.Combine(AppDomain.CurrentDomain.BaseDirectory));
        };

        // The stack has no ms-tenants: the snapshot of the tenant sent in X-Tenant comes from a fake.
        server.ConfigureServices = (services) =>
        {
            services.AddSingleton<ITenantDirectory, FakeTenantDirectory>();
        };
    }

    [Fact]
    public async Task GetFiles_ReturnOk()
    {
        var id = Guid.NewGuid();
        var tenant = Guid.NewGuid();

        await this.UploadFileAsync(id, tenant);

        var response = await this.RequestAsync($"http://localhost/api/FileStorage", null, HttpMethod.Get, tenant);

        var json = await response.Content.ReadAsStringAsync();

        var result = JsonSerializer.Deserialize<Pagination<FileStorageDto>>(json, Settings);

        Assert.NotNull(result);
        Assert.NotEmpty(result.Data);

        var file = result.Data.FirstOrDefault(x => x.Id == id);

        Assert.NotNull(file);
        Assert.Equal(id, file.Id);
        Assert.True(file.Files[0].Success);
        Assert.Equal("fake.txt", file.Files[0].FileDetail.FullName);
        // Each file lives in a folder of its own inside the target, so equal names never overwrite each other (pendings/168).
        Assert.Equal($"test/{id}", file.Files[0].FileDetail.Metadata.Target);

        Assert.True(Path.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, tenant.ToString(), "test", id.ToString(), "fake.txt")));
    }


    [Fact]
    public async Task UploadFile_ReturnOk()
    {

        var id = Guid.NewGuid();
        var tenant = Guid.NewGuid();

        await this.UploadFileAsync(id, tenant);

        var file = await this.GetRecordAsync(id, tenant);

        Assert.Equal(id, file.Id);
        Assert.True(file.Files[0].Success);
        Assert.Equal("fake.txt", file.Files[0].FileDetail.FullName);
        // Each file lives in a folder of its own inside the target, so equal names never overwrite each other (pendings/168).
        Assert.Equal($"test/{id}", file.Files[0].FileDetail.Metadata.Target);

        Assert.True(Path.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, tenant.ToString(), "test", id.ToString(), "fake.txt")));
    }


    [Theory]
    [InlineData("attachment")]
    [InlineData("inline")]
    public async Task Download_ContentDisposition_Inline_Attachment(string contentDisposition)
    {
        var path = AppDomain.CurrentDomain.BaseDirectory;
        var filePath = Path.Combine(path, "fake.txt");
        var fileContentExpected = System.IO.File.ReadAllText(filePath);

        var id = Guid.NewGuid();
        var tenant = Guid.NewGuid();

        await this.UploadFileAsync(id, tenant);

        var responseDownload = await this.RequestAsync($"http://localhost/api/FileStorage/download/{id}?viewInBrowser={contentDisposition == "inline"}", null!, HttpMethod.Get, tenant);

        Assert.NotNull(responseDownload);
        Assert.Equal(HttpStatusCode.OK, responseDownload.StatusCode);

        // The name travels in filename* (UTF-8) with an ASCII fallback in filename, so accents do not break the header (pendings/526).
        var disposition = responseDownload.Content.Headers.ContentDisposition;
        Assert.NotNull(disposition);
        Assert.Equal(contentDisposition, disposition.DispositionType);
        Assert.Equal("fake.txt", disposition.FileName);
        Assert.Equal("fake.txt", disposition.FileNameStar);
        Assert.Equal("text/plain", responseDownload.Content.Headers.ContentType?.ToString());

        var contentStream = await responseDownload.Content.ReadAsStreamAsync();

        using var reader = new StreamReader(contentStream);
        var contentString = await reader.ReadToEndAsync();
        Assert.Equal(fileContentExpected, contentString);
    }

    private async Task<FileStorageDto> GetRecordAsync(Guid id, Guid tenant)
    {
        var response = await this.RequestAsync($"http://localhost/api/FileStorage/{id}", null, HttpMethod.Get, tenant);

        var json = await response.Content.ReadAsStringAsync();

        return JsonSerializer.Deserialize<FileStorageDto>(json, Settings);
    }

    private async Task<HttpResponseMessage> RequestAsync(string uri, HttpContent? content, HttpMethod method, Guid tenant)
    {
        var httpRequestMessage = new HttpRequestMessage()
        {
            RequestUri = new Uri(uri),
            Content = content,
            Method = method,
        };
        httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("TestAuth");
        httpRequestMessage.Headers.Add("X-Tenant", tenant.ToString());

        var response = await Client.SendAsync(httpRequestMessage);

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"{method} {uri} answered {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        }

        return response;
    }


    private async Task UploadFileAsync(Guid id, Guid tenant)
    {
        var path = AppDomain.CurrentDomain.BaseDirectory;
        var filePath = Path.Combine(path, "fake.txt");

        var stream = new MemoryStream(System.IO.File.ReadAllBytes(filePath))
        {
            Position = 0
        };

        var content = new MultipartFormDataContent
        {
            { new StringContent(id.ToString()), "id" },
            { new StreamContent(stream)
                {
                    Headers =
                    {
                        ContentType = new MediaTypeHeaderValue("text/plain")
                    }
                }, "file", "fake.txt" },
            { new StringContent("test"), "target" },
            { new StringContent("false"), "renowned" }
        };

        var response = await this.RequestAsync("http://localhost/api/FileStorage/upload", content, HttpMethod.Post, tenant);

        Assert.NotNull(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


}