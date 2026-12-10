using Newtonsoft.Json;
namespace CodeDesignPlus.Net.Microservice.FileStorage.Domain.ValueObjects;

/// <summary>
/// Where a stored file lives and how to reach it.
/// </summary>
public sealed partial class Metadata
{
    /// <summary>
    /// The name of the file in the storage.
    /// </summary>
    /// <example>soat.pdf</example>
    [JsonProperty]
    public string File { get; private set; } = null!;

    /// <summary>
    /// The address of the file in the storage. It cannot be read without a signed link.
    /// </summary>
    /// <example>https://storageaccount.blob.core.windows.net/0f8fad5b-d9cb-469f-a165-70867728950e/vehicle-documents/3fa85f64-5717-4562-b3fc-2c963f66afa6/soat.pdf</example>
    [JsonProperty]
    public Uri Uri { get; private set; } = null!;

    /// <summary>
    /// The folder of the file in the storage: the folder it was uploaded to, followed by its identifier.
    /// </summary>
    /// <example>vehicle-documents/3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    [JsonProperty]
    public string Target { get; private set; } = null!;

    /// <summary>
    /// Kept for compatibility: download the file with the download of this API and the identifier of the file.
    /// </summary>
    /// <example>https://api.example.com/api/v1/filestorage/download/1?file=soat.pdf&amp;target=vehicle-documents/3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    [JsonProperty]
    public string UriDownload { get; private set; } = null!;

    /// <summary>
    /// Kept for compatibility: open the file with the download of this API, the identifier of the file and <c>viewInBrowser=true</c>.
    /// </summary>
    /// <example>https://api.example.com/api/v1/filestorage/download/1?viewInBrowser=true&amp;file=soat.pdf&amp;target=vehicle-documents/3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    [JsonProperty]
    public string UriViewInBrowser { get; private set; } = null!;

    /// <summary>
    /// A temporary link to read the file. It only comes in the response of the temporary link; anyone with it can read the file until it expires.
    /// </summary>
    /// <example>https://storageaccount.blob.core.windows.net/0f8fad5b-d9cb-469f-a165-70867728950e/vehicle-documents/3fa85f64-5717-4562-b3fc-2c963f66afa6/soat.pdf?sv=2025-01-05&amp;se=2026-12-05T15%3A35%3A00Z&amp;sr=b&amp;sp=r&amp;sig=Xb2q8e1Zr0bS9tWq4n2p7y3k6m1c0v5d8f3g2h1j4k0%3D</example>
    public Uri SignedUrl { get; set; }

    /// <summary>
    /// When the temporary link expires, in UTC.
    /// </summary>
    /// <example>2026-12-05T15:35:00Z</example>
    public DateTime? SignedUrlExpiration { get; set; }

    /// <summary>
    /// The storage provider that holds the file.
    /// </summary>
    /// <example>AzureBlobProvider</example>
    [JsonProperty]
    public string Provider { get; private set; } = null!;

    public Metadata()
    {

    }

    public Metadata(string file, string target, Uri uri, string uriDownload, string uriViewInBrowser, string provider)
    {
        DomainGuard.IsNullOrEmpty(file, Errors.FileIsInvalid);
        DomainGuard.IsNullOrEmpty(target, Errors.TargetIsInvalid);
        DomainGuard.IsNull(uri, Errors.UriIsInvalid);
        DomainGuard.IsNullOrEmpty(uriDownload, Errors.UriDownloadIsInvalid);
        DomainGuard.IsNullOrEmpty(uriViewInBrowser, Errors.UriViewInBrowserIsInvalid);

        this.File = file;
        this.Target = target;
        this.Uri = uri;
        this.UriDownload = uriDownload;
        this.UriViewInBrowser = uriViewInBrowser;
        this.Provider = provider;
    }

    public static Metadata Create(string file, string target, Uri uri, string uriDownload, string uriViewInBrowser, string provider)
    {
        return new Metadata(file, target, uri, uriDownload, uriViewInBrowser, provider);
    }
}
