namespace CodeDesignPlus.Net.Microservice.FileStorage.Application.FileStorage.Commands.DeleteFileStorage;

/// <summary>
/// Deletes a file: the record is marked as deleted and its content is removed from the storage.
/// </summary>
/// <param name="Id">The identifier of the file. <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example></param>
[DtoGenerator]
public record DeleteFileStorageCommand(Guid Id) : ICommand;

public class Validator : AbstractValidator<DeleteFileStorageCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
    }
}
