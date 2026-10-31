using Microsoft.EntityFrameworkCore;

namespace eShopModernized.Data;

public interface ICatalogItemIdGenerator
{
    Task<int> GetNextIdAsync(CatalogDbContext dbContext, CancellationToken cancellationToken = default);
}

public sealed class CatalogItemIdGenerator : ICatalogItemIdGenerator
{
    public async Task<int> GetNextIdAsync(CatalogDbContext dbContext, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        var maxId = await dbContext.CatalogItems
            .Select(item => (int?)item.Id)
            .MaxAsync(cancellationToken)
            .ConfigureAwait(false);

        return (maxId ?? 0) + 1;
    }
}
