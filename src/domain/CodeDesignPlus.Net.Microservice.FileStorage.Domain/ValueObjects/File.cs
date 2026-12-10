using Newtonsoft.Json;
namespace CodeDesignPlus.Net.Microservice.FileStorage.Domain.ValueObjects;

/// <summary>
/// A copy of the file in one storage provider, with the result of storing it there.
/// </summary>
public sealed partial class File
{
    /// <summary>
    /// Whether the provider stored the file.
    /// </summary>
    /// <example>true</example>
    [JsonProperty]
    public bool Success { get; private set; }

    /// <summary>
    /// What the provider answered; when it failed, the reason.
    /// </summary>
    /// <example>The file was uploaded successfully.</example>
    [JsonProperty]
    public string Message { get; private set; } = null!;

    /// <summary>
    /// The name, size, type and location of the file.
    /// </summary>
    [JsonProperty]
    public FileDetail FileDetail { get; private set; } = null!;

    /// <summary>
    /// The storage provider that holds this copy.
    /// </summary>
    /// <example>AzureBlobProvider</example>
    [JsonProperty]
    public string Provider { get; private set; } = null!;

    public File()
    {

    }

    public File(bool success, string message, FileDetail fileDetail, string provider)
    {
        DomainGuard.IsNull(fileDetail, Errors.FileDetailIsInvalid);
        DomainGuard.IsNullOrEmpty(provider, Errors.ProviderIsInvalid);

        Success = success;
        Message = message;
        FileDetail = fileDetail;
        Provider = provider;
    }

    public static File Create(bool success, string message, FileDetail fileDetail, string provider)
    {
        return new File(success, message, fileDetail, provider);
    }
}
