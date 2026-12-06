using CodeDesignPlus.Net.Security.Abstractions;
using Models = CodeDesignPlus.Net.Security.Abstractions.Models;

namespace CodeDesignPlus.Net.Microservice.FileStorage.Rest.Test.Helpers;

/// <summary>
/// Stands in for the tenant directory, whose snapshots ms-tenants publishes to Redis. The test stack has no
/// ms-tenants, so without this every request carrying <c>X-Tenant</c> is answered with 503 by the tenant context
/// middleware. Any tenant asked for resolves to an active one with a valid license.
/// </summary>
public sealed class FakeTenantDirectory : ITenantDirectory
{
    /// <summary>The name every resolved tenant carries.</summary>
    public const string TenantName = "Malpelo XXI";

    /// <inheritdoc/>
    public Task<Models.Tenant> GetSnapshotAsync(Guid tenantId, CancellationToken cancellationToken = default)
        => Task.FromResult(CreateSnapshot(tenantId));

    /// <inheritdoc/>
    public Task<Models.TenantLookup> LookupAsync(Guid tenantId, CancellationToken cancellationToken = default)
        => Task.FromResult(Models.TenantLookup.Found(CreateSnapshot(tenantId)));

    /// <inheritdoc/>
    public Task<IReadOnlyList<Guid>> GetActiveTenantsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Guid>>([]);

    private static Models.Tenant CreateSnapshot(Guid tenantId)
    {
        var now = SystemClock.Instance.GetCurrentInstant();

        return new Models.Tenant
        {
            Id = tenantId,
            Name = TenantName,
            Metadata = [],
            License = new Models.License
            {
                Id = Guid.NewGuid(),
                Name = "Test license",
                StartDate = now - Duration.FromDays(1),
                ExpirationDate = now + Duration.FromDays(365)
            }
        };
    }
}
