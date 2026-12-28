using Microsoft.EntityFrameworkCore;
using TeamTasks.Application.Abstractions;

namespace TeamTasks.Infrastructure.Idempotency;

public class IdempotencyStore(AppDbContext context, TimeProvider clock) : IIdempotencyStore
{
    // Birincil anahtar (UserId, Key) aynı anahtarın iki kez eklenmesini engeller. Aynı anda gelen ikinci istek
    // INSERT'te birincinin transaction'ını bekler: o tamamlanırsa ON CONFLICT'e düşer, geri alınırsa kendisi ekler.
    public async Task<SavedResponse?> ReserveAsync(
        int userId, string key, string requestHash, CancellationToken cancellationToken = default)
    {
        var inserted = await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "IdempotencyRecords" ("UserId", "Key", "RequestHash", "StatusCode", "Body", "CreatedAt")
            VALUES ({userId}, {key}, {requestHash}, 0, '', {clock.GetUtcNow()})
            ON CONFLICT DO NOTHING
            """, cancellationToken);
        if (inserted == 1)
            return null;

        return await Find(userId, key)
            .Select(r => new SavedResponse(r.RequestHash, r.StatusCode, r.Location, r.Body))
            .SingleAsync(cancellationToken);
    }

    public Task SaveResponseAsync(
        int userId, string key, SavedResponse response, CancellationToken cancellationToken = default) =>
        Find(userId, key).ExecuteUpdateAsync(
            update => update
                .SetProperty(r => r.StatusCode, response.StatusCode)
                .SetProperty(r => r.Location, response.Location)
                .SetProperty(r => r.Body, response.Body),
            cancellationToken);

    private IQueryable<IdempotencyRecord> Find(int userId, string key) =>
        context.Set<IdempotencyRecord>().Where(r => r.UserId == userId && r.Key == key);
}
