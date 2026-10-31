using eShopModernized.Data;
using Microsoft.EntityFrameworkCore;

namespace eShopModernized.Services;

public class CatalogItemIdGenerator
{
    public int GetNextSequenceValue(CatalogContext db)
    {
        var maxId = db.CatalogItems.Any() ? db.CatalogItems.Max(ci => ci.Id) : 0;
        return maxId + 1;
    }

    public Task<int> GetNextSequenceValueAsync(CatalogContext db)
    {
        return db.CatalogItems.Select(ci => (int?)ci.Id).MaxAsync().ContinueWith(task => (task.Result ?? 0) + 1);
    }
}
