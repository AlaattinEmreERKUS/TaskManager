using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using TeamTasks.Infrastructure;
using Testcontainers.PostgreSql;

namespace TeamTasks.IntegrationTests;

/// <summary>Testler için geçici bir PostgreSQL konteyneri açar ve API'yi ona bağlı olarak başlatır.</summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public WebApplicationFactory<Program> Api { get; private set; } = null!;

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(_container.GetConnectionString()).Options);

    public async Task DeleteAllTasksAsync()
    {
        await using var context = CreateContext();
        await context.Tasks.ExecuteDeleteAsync();
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        Api = new WebApplicationFactory<Program>().WithWebHostBuilder(
            host => host.UseSetting("ConnectionStrings:Default", _container.GetConnectionString()));
        Api.CreateClient().Dispose(); // uygulamayı başlatır, migration'lar da burada çalışır
    }

    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        await _container.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "database";
}
