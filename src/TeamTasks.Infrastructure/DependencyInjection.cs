using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeamTasks.Application.Abstractions;
using TeamTasks.Infrastructure.Idempotency;
using TeamTasks.Infrastructure.Repositories;

namespace TeamTasks.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();
        return services;
    }
}
