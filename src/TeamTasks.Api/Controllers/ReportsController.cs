using Microsoft.AspNetCore.Mvc;
using TeamTasks.Application.Reports;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("reports")]
public class ReportsController(ReportService reports) : ControllerBase
{
    [HttpGet("workload")]
    public Task<IReadOnlyList<WorkloadRow>> GetWorkload(CancellationToken cancellationToken) =>
        reports.GetWorkloadAsync(cancellationToken);
}
