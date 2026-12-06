using CodeDesignPlus.Net.File.Storage.Abstractions;
using CodeDesignPlus.Net.File.Storage.Abstractions.Models;
using Microsoft.Extensions.Options;

namespace CodeDesignPlus.Net.Microservice.FileStorage.Application.FileStorage.Queries.GetSignedUrlById;

public class GetSignedUrlByIdQueryHandler(IFileStorageRepository repository, IFileStorage fileStorage, IUserContext user, IOptions<FileScopeOptions> scope) : IQueryHandler<GetSignedUrlByIdQuery, FileDetail>
{
    public async ValueTask<FileDetail> Handle(GetSignedUrlByIdQuery request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var aggregate = await repository.FindVisibleAsync(request.Id, user.Tenant, cancellationToken);

        ApplicationGuard.IsNull(aggregate, Errors.FileNotFound);
        ApplicationGuard.IsFalse(aggregate!.IsActive, Errors.FileNotFound);

        var stored = aggregate.Files.FirstOrDefault(x => x.Success);

        ApplicationGuard.IsNull(stored, Errors.FileNotFound);

        var (name, folder) = FileScope.BlobOf(stored!, aggregate.Target);

        var response = await fileStorage.GetSignedUrlAsync(name, folder, TimeSpan.FromMinutes(5), scope.Value.ContainerOf(aggregate.Tenant), cancellationToken);

        return response.File.Detail;
    }
}
