using CodeDesignPlus.Net.File.Storage.Abstractions;
using Microsoft.Extensions.Options;

namespace CodeDesignPlus.Net.Microservice.FileStorage.Application.FileStorage.Commands.DeleteFileStorage;

public class DeleteFileStorageCommandHandler(IFileStorageRepository repository, IFileStorage fileStorage, IUserContext user, IPubSub pubsub, IOptions<FileScopeOptions> scope, ICacheManager cache) : ICommandHandler<DeleteFileStorageCommand>
{
    public async ValueTask<Unit> Handle(DeleteFileStorageCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);
        
        var aggregate = await repository.FindVisibleAsync(request.Id, user.Tenant, cancellationToken);

        ApplicationGuard.IsNull(aggregate, Errors.FileStorageDoesNotExists);
        ApplicationGuard.IsTrue(aggregate!.Tenant == Guid.Empty && aggregate.CreatedBy != user.IdUser, Errors.FileStorageDoesNotExists);

        aggregate.Delete(user.IdUser);

        await repository.UpdateAsync(aggregate, cancellationToken);

        await FileStorageCache.EvictAsync(cache, aggregate.Id, aggregate.Tenant, user.Tenant);

        // Se borra el blob real de cada archivo, no el nombre original: ese puede ser el de otro registro (pendings/167).
        foreach (var file in aggregate.Files)
        {
            var (name, folder) = FileScope.BlobOf(file, aggregate.Target);

            await fileStorage.DeleteAsync(name, folder, scope.Value.ContainerOf(aggregate.Tenant), cancellationToken);
        }

        await pubsub.PublishAsync(aggregate.GetAndClearEvents(), cancellationToken);

        return Unit.Value;
    }
}
