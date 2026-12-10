namespace CodeDesignPlus.Net.Microservice.FileStorage.Application.FileStorage;

/// <summary>
/// The cache entry of the query of a file by its id (pendings/797).
/// </summary>
/// <remarks>
/// The key carries the tenant of whoever reads it, so the record of one tenant never answers another (pendings/168). Any
/// change to the record removes the entries it can reach: the one of the tenant that owns it and the one of the tenant
/// that changes it. A platform file read from other tenants keeps their entries until they expire.
/// </remarks>
public static class FileStorageCache
{
    /// <summary>
    /// The key of the file for a tenant.
    /// </summary>
    /// <param name="tenant">The tenant that reads the file.</param>
    /// <param name="id">The id of the file.</param>
    /// <returns>The key, as <c>{tenant}:{id}</c>.</returns>
    public static string KeyOf(Guid tenant, Guid id) => $"{tenant}:{id}";

    /// <summary>
    /// Removes the entries of the file for the given tenants.
    /// </summary>
    /// <param name="cache">The cache.</param>
    /// <param name="id">The id of the file.</param>
    /// <param name="tenants">The tenants whose entries are removed; repeated ones are removed once.</param>
    public static async Task EvictAsync(ICacheManager cache, Guid id, params Guid[] tenants)
    {
        foreach (var tenant in tenants.Distinct())
        {
            await cache.RemoveAsync(KeyOf(tenant, id));
        }
    }
}
