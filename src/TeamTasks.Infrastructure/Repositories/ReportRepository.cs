using Microsoft.EntityFrameworkCore;
using TeamTasks.Application.Abstractions;
using TeamTasks.Application.Reports;

namespace TeamTasks.Infrastructure.Repositories;

public class ReportRepository(AppDbContext context) : IReportRepository
{
    // Tamamlanmamış görevlerin CompletedAt değeri null'dır. JOIN koşulu bu sayede yalnızca açık görevleri
    // ve son 30 günde bitenleri okur; daha eski tamamlanmış görevlere hiç bakılmaz.
    // LEFT JOIN, hiç görevi olmayan kullanıcıların da raporda kalmasını sağlar.
    public async Task<IReadOnlyList<WorkloadRow>> GetWorkloadAsync(
        DateOnly today, DateTimeOffset completedSince, CancellationToken cancellationToken = default) =>
        await context.Database.SqlQuery<WorkloadRow>(
            $"""
            SELECT u."Id"   AS "UserId",
                   u."Name" AS "UserName",
                   (COUNT(t."Id") FILTER (WHERE t."CompletedAt" IS NULL))::int AS "OpenTaskCount",
                   (COUNT(t."Id") FILTER (WHERE t."CompletedAt" IS NULL AND t."DueDate" < {today}))::int AS "OverdueTaskCount",
                   (AVG(EXTRACT(EPOCH FROM t."CompletedAt" - t."StartedAt")) / 3600)::float8 AS "AverageCompletionHours"
            FROM "Users" u
            LEFT JOIN "Tasks" t
                   ON t."AssigneeId" = u."Id"
                  AND (t."CompletedAt" IS NULL OR t."CompletedAt" >= {completedSince})
            GROUP BY u."Id", u."Name"
            ORDER BY u."Id"
            """).ToListAsync(cancellationToken);
}
