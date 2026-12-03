using Microsoft.EntityFrameworkCore;

namespace EshopCatalog.Data.Seed;

public sealed class CatalogIdGenerator
{
    private readonly SemaphoreSlim _sequenceLock = new(1, 1);
    private int _sequenceId;
    private int _remainingLoIds;

    public const int HiLoIncrement = 10;

    public async Task<int> GetNextSequenceValueAsync(CatalogDbContext db, CancellationToken cancellationToken = default)
    {
        await _sequenceLock.WaitAsync(cancellationToken);
        try
        {
            if (_remainingLoIds == 0)
            {
                var maxId = await db.CatalogItems.MaxAsync(item => (int?)item.Id, cancellationToken) ?? 0;
                _sequenceId = maxId + HiLoIncrement;
                _remainingLoIds = HiLoIncrement - 1;
                return _sequenceId;
            }

            _remainingLoIds--;
            return ++_sequenceId;
        }
        finally
        {
            _sequenceLock.Release();
        }
    }
}
