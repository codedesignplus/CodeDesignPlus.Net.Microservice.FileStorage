using System.Collections.Concurrent;
using CodeDesignPlus.Net.File.Storage.Abstractions.Providers;
using CodeDesignPlus.Net.Microservice.FileStorage.Application.FileStorage;
using CodeDesignPlus.Net.Microservice.FileStorage.Application.FileStorage.Queries.GetFileStorageById;
using CodeDesignPlus.Net.Microservice.FileStorage.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.FileStorage.Application.Test.FileStorage.Queries.GetFileStorageById;

/// <summary>
/// The query by id reads the record from the cache as complete as from the database (pendings/797).
/// </summary>
public class GetFileStorageByIdQueryHandlerTest
{
    private readonly Mock<IFileStorageRepository> repository = new();
    private readonly Mock<IUserContext> user = new();
    private readonly Mock<ICacheManager> cache = new();
    private readonly ConcurrentDictionary<string, string> entries = new();
    private readonly Guid tenant = Guid.NewGuid();

    public GetFileStorageByIdQueryHandlerTest()
    {
        user.SetupGet(x => x.Tenant).Returns(tenant);

        // Each value is kept as the text the serializer of the SDK writes, the same way Redis keeps it.
        cache.Setup(x => x.ExistsAsync(It.IsAny<string>())).ReturnsAsync((string key) => entries.ContainsKey(key));
        cache.Setup(x => x.SetAsync(It.IsAny<string>(), It.IsAny<FileStorageDto>(), It.IsAny<TimeSpan?>()))
            .Callback((string key, FileStorageDto value, TimeSpan? _) => entries[key] = JsonSerializer.Serialize(value))
            .Returns(Task.CompletedTask);
        cache.Setup(x => x.GetAsync<FileStorageDto>(It.IsAny<string>())).ReturnsAsync((string key) => JsonSerializer.Deserialize<FileStorageDto>(entries[key]));
    }

    [Fact]
    public async Task Handle_SecondRead_ComesFromTheCacheWithTheWholeFile()
    {
        var aggregate = Stored();
        repository.Setup(x => x.FindVisibleAsync(aggregate.Id, tenant, It.IsAny<CancellationToken>())).ReturnsAsync(aggregate);

        var handler = new GetFileStorageByIdQueryHandler(repository.Object, Mapper(), cache.Object, user.Object);

        var first = await handler.Handle(new GetFileStorageByIdQuery(aggregate.Id), CancellationToken.None);
        var second = await handler.Handle(new GetFileStorageByIdQuery(aggregate.Id), CancellationToken.None);

        repository.Verify(x => x.FindVisibleAsync(aggregate.Id, tenant, It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(entries.ContainsKey(FileStorageCache.KeyOf(tenant, aggregate.Id)));

        var expected = Assert.Single(first.Files);
        var file = Assert.Single(second.Files);

        Assert.True(file.Success);
        Assert.Equal(expected.Message, file.Message);
        Assert.Equal(expected.Provider, file.Provider);
        Assert.NotNull(file.FileDetail);
        Assert.Equal("acta.pdf", file.FileDetail.FullName);
        Assert.Equal("acta", file.FileDetail.Name);
        Assert.Equal(".pdf", file.FileDetail.Extension);
        Assert.Equal(2048, file.FileDetail.Size);
        Assert.Equal(expected.FileDetail.Version, file.FileDetail.Version);
        Assert.Equal(expected.FileDetail.Mime.MimeType, file.FileDetail.Mime.MimeType);
        Assert.Equal("acta.pdf", file.FileDetail.Metadata.File);
        Assert.Equal("assembly-minutes", file.FileDetail.Metadata.Target);
        Assert.Equal(expected.FileDetail.Metadata.Uri, file.FileDetail.Metadata.Uri);
        Assert.Equal(expected.FileDetail.Metadata.UriDownload, file.FileDetail.Metadata.UriDownload);
        Assert.Equal(expected.FileDetail.Metadata.UriViewInBrowser, file.FileDetail.Metadata.UriViewInBrowser);
        Assert.Equal(nameof(TypeProviders.AzureBlobProvider), file.FileDetail.Metadata.Provider);
    }

    [Fact]
    public void Metadata_Create_KeepsTheProvider()
    {
        var metadata = Metadata.Create("acta.pdf", "assembly-minutes", new Uri("https://blob.example.com"), "https://blob.example.com/d", "https://blob.example.com/v", "AzureBlobProvider");

        Assert.Equal("AzureBlobProvider", metadata.Provider);
    }

    private static IMapper Mapper()
    {
        var config = new TypeAdapterConfig();

        config.Scan(typeof(Application.Setup.MapsterConfigFileStorage).Assembly);

        return new Mapper(config);
    }

    private FileStorageAggregate Stored()
    {
        var detail = new File.Storage.Abstractions.Models.FileDetail(new Uri("https://blob.example.com"), "assembly-minutes", "acta.pdf", TypeProviders.AzureBlobProvider);
        var model = new File.Storage.Abstractions.Models.File("acta.pdf") { Detail = detail };
        var response = new File.Storage.Abstractions.Models.Response(model, TypeProviders.AzureBlobProvider);

        var metadata = Metadata.Create(detail.File, detail.Target, detail.Uri, detail.UriDownload, detail.UriViewInBrowser, response.Provider);
        var fileDetail = FileDetail.Create(model.Extension, model.FullName, model.Name, metadata, 2048, model.Version.ToString(), false, model.Mime);
        var file = Domain.ValueObjects.File.Create(true, "The file was uploaded successfully.", fileDetail, response.Provider);

        var aggregate = FileStorageAggregate.Create(Guid.NewGuid(), "acta.pdf", "assembly-minutes", tenant, Guid.NewGuid());

        aggregate.AddFile(file, Guid.NewGuid());

        return aggregate;
    }
}
