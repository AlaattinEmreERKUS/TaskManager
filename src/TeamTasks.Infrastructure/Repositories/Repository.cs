using Microsoft.EntityFrameworkCore;
using TeamTasks.Application.Abstractions;

namespace TeamTasks.Infrastructure.Repositories;

public class Repository<T>(AppDbContext context) : IRepository<T> where T : class
{
    protected AppDbContext Context { get; } = context;

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await Context.Set<T>().FindAsync([id], cancellationToken);

    // FOR UPDATE yerine FOR NO KEY UPDATE: bu satıra foreign key ile bağlanan kayıtların
    // (örneğin yeni bir durum geçmişinin) eklenmesini bekletmez, kilitlenme (deadlock) riskini azaltır.
    public async Task LockAsync(int id, CancellationToken cancellationToken = default)
    {
        var table = Context.Model.FindEntityType(typeof(T))!.GetTableName();
        var sql = "SELECT 1 FROM \"" + table + "\" WHERE \"Id\" = {0} FOR NO KEY UPDATE";
        await Context.Database.ExecuteSqlRawAsync(sql, [id], cancellationToken);
    }

    public void Add(T entity) => Context.Set<T>().Add(entity);

    public void Remove(T entity) => Context.Set<T>().Remove(entity);
}
