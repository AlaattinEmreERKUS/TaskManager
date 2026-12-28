using Microsoft.EntityFrameworkCore;
using TeamTasks.Application.Abstractions;
using TeamTasks.Domain;

namespace TeamTasks.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) =>
        await SaveChangesAsync(cancellationToken);

    async Task<T> IUnitOfWork.InTransactionAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        // Zaten açık bir transaction varsa ona katılır; sonucu dıştaki işlem belirler.
        if (Database.CurrentTransaction is not null)
            return await action();

        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        var result = await action();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
