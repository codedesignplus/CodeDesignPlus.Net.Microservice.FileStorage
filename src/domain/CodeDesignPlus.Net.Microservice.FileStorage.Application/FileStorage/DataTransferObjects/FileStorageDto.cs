namespace CodeDesignPlus.Net.Microservice.FileStorage.Application.FileStorage.DataTransferObjects;

/// <summary>
/// A stored file: its identifier, the copies the storage providers keep and whether it is still in use.
/// </summary>
public class FileStorageDto : IDtoBase
{
    /// <summary>
    /// The identifier of the file.
    /// </summary>
    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    public required Guid Id { get; set; }

    /// <summary>
    /// The copies of the file, one for each storage provider that holds it. Uploading the file again with the same
    /// identifier adds a new copy.
    /// </summary>
    public List<Domain.ValueObjects.File> Files { get; set; } = [];

    /// <summary>
    /// Whether the file is in use. A deactivated file can no longer be downloaded or linked.
    /// </summary>
    /// <example>true</example>
    public bool IsActive { get; set; } = true;
}