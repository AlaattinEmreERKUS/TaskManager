using Microsoft.EntityFrameworkCore;
using TeamTasks.Infrastructure;
using Testcontainers.PostgreSql;

namespace TeamTasks.IntegrationTests;

/// <summary>Testler için geçici bir PostgreSQL konteyneri açar ve migration'ları uygular.</summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(_container.GetConnectionString()).Options);

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}
