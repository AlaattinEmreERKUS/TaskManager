using TeamTasks.Application.Reports;

namespace TeamTasks.Application.Abstractions;

public interface IReportRepository
{
    /// <param name="today">Son tarihi bu günden önce olan açık görevler gecikmiş sayılır.</param>
    /// <param name="completedSince">Ortalamaya bu andan sonra tamamlanan görevler girer.</param>
    Task<IReadOnlyList<WorkloadRow>> GetWorkloadAsync(
        DateOnly today, DateTimeOffset completedSince, CancellationToken cancellationToken = default);
}
