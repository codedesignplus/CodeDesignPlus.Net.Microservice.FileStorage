using Newtonsoft.Json;
using CodeDesignPlus.Net.File.Storage.Abstractions;
using CodeDesignPlus.Net.Core.Abstractions.Attributes;

namespace CodeDesignPlus.Net.Microservice.FileStorage.Domain.ValueObjects;

/// <summary>
/// The name, size, type and location of a stored file.
/// </summary>
public sealed partial class FileDetail
{
    /// <summary>
    /// The extension of the file, with its dot.
    /// </summary>
    /// <example>.pdf</example>
    [JsonProperty]
    public string Extension { get; private set; } = null!;

    /// <summary>
    /// The name of the file with its extension, as it was uploaded.
    /// </summary>
    /// <example>soat.pdf</example>
    [JsonProperty]
    public string FullName { get; private set; } = null!;

    /// <summary>
    /// The name of the file without its extension.
    /// </summary>
    /// <example>soat</example>
    [JsonProperty]
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Where the file is stored and how to reach it.
    /// </summary>
    [JsonProperty]
    public Metadata Metadata { get; private set; } = null!;

    /// <summary>
    /// The size of the file, in bytes.
    /// </summary>
    /// <example>248576</example>
    [NotMoney]
    [JsonProperty]
    public long Size { get; private set; } = 0;

    /// <summary>
    /// The version of the file in the provider: it goes up each time a file with the same name is stored in the same folder.
    /// </summary>
    /// <example>1.0.0</example>
    [JsonProperty]
    public string Version { get; private set; } = null!;

    /// <summary>
    /// Whether the provider stored the file under a new name. Files keep their original name, so it is always false.
    /// </summary>
    /// <example>false</example>
    [JsonProperty]
    public bool Renowned { get; private set; } = false;

    /// <summary>
    /// The media type of the file.
    /// </summary>
    [JsonProperty]
    public ApacheMime Mime { get; private set; } = null!;

    public FileDetail()
    {
    }

    public FileDetail(string extension, string fullName, string name, Metadata metadata, long size, string version, bool renowned, ApacheMime mime)
    {
        DomainGuard.IsNullOrEmpty(extension, Errors.ExtensionIsInvalid);
        DomainGuard.IsNullOrEmpty(fullName, Errors.FullNameIsInvalid);
        DomainGuard.IsNullOrEmpty(name, Errors.FullNameIsInvalid);
        DomainGuard.IsNull(metadata, Errors.MetadataIsInvalid);
        DomainGuard.IsTrue(size <= 1, Errors.FileSizeIsInvalid);
        DomainGuard.IsNullOrEmpty(version, Errors.VersionIsInvalid);
        DomainGuard.IsNull(mime, Errors.FileIsInvalid);

        this.Extension = extension;
        this.FullName = fullName;
        this.Name = name;
        this.Metadata = metadata;
        this.Size = size;
        this.Version = version;
        this.Renowned = renowned;
        this.Mime = mime;
    }
    public static FileDetail Create(string extension, string fullName, string name, Metadata detail, long size, string version, bool renowned, ApacheMime mime)
    {
        return new FileDetail(extension, fullName, name, detail, size, version, renowned, mime);
    }
}
