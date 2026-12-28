using TeamTasks.Application.Abstractions;

namespace TeamTasks.Application.Reports;

public class ReportService(IReportRepository reports, TimeProvider clock)
{
    private const int CompletionWindowDays = 30;

    public Task<IReadOnlyList<WorkloadRow>> GetWorkloadAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return reports.GetWorkloadAsync(
            DateOnly.FromDateTime(now.UtcDateTime), now.AddDays(-CompletionWindowDays), cancellationToken);
    }
}
