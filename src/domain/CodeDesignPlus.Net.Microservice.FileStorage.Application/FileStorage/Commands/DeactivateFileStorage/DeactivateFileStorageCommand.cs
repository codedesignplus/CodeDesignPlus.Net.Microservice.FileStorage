namespace CodeDesignPlus.Net.Microservice.FileStorage.Application.FileStorage.Commands.DeactivateFileStorage;

/// <summary>
/// Deactivates a file: it can no longer be downloaded or linked, and its content stays in the storage.
/// </summary>
/// <param name="Id">The identifier of the file. <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example></param>
[DtoGenerator]
public record DeactivateFileStorageCommand(Guid Id) : ICommand;

public class Validator : AbstractValidator<DeactivateFileStorageCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
    }
}
