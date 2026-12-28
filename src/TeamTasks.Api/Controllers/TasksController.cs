using Microsoft.AspNetCore.Mvc;
using TeamTasks.Api.CurrentUser;
using TeamTasks.Api.Idempotency;
using TeamTasks.Application.Tasks;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("tasks")]
public class TasksController(TaskService tasks) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<TaskSummary>> List([FromQuery] TaskListQuery query, CancellationToken cancellationToken) =>
        tasks.ListAsync(query, cancellationToken);

    [HttpGet("{id:int}")]
    public Task<TaskDetail> Get(int id, CancellationToken cancellationToken) =>
        tasks.GetAsync(id, cancellationToken);

    [HttpPost]
    [TypeFilter<IdempotencyFilter>]
    [ProducesResponseType<TaskDetail>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(SaveTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await tasks.CreateAsync(request, cancellationToken);
        return Created($"/tasks/{task.Id}", task);
    }

    [HttpPut("{id:int}")]
    public Task<TaskDetail> Update(int id, SaveTaskRequest request, CancellationToken cancellationToken) =>
        tasks.UpdateAsync(id, request, cancellationToken);

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await tasks.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:int}/status")]
    public Task<TaskDetail> ChangeStatus(int id, ChangeStatusRequest request, CancellationToken cancellationToken) =>
        tasks.ChangeStatusAsync(id, request.Status!.Value, HttpContext.GetCurrentUser(), cancellationToken);

    [HttpGet("{id:int}/status-changes")]
    public Task<IReadOnlyList<StatusChangeResponse>> GetStatusChanges(int id, CancellationToken cancellationToken) =>
        tasks.GetStatusChangesAsync(id, cancellationToken);

    [HttpPost("{id:int}/subtasks")]
    [TypeFilter<IdempotencyFilter>]
    [ProducesResponseType<SubTaskResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddSubTask(int id, AddSubTaskRequest request, CancellationToken cancellationToken)
    {
        var subTask = await tasks.AddSubTaskAsync(id, request.Title!, cancellationToken);
        return Created($"/tasks/{id}", subTask);
    }

    [HttpPut("{id:int}/subtasks/{subTaskId:int}/complete")]
    public Task<SubTaskResponse> CompleteSubTask(int id, int subTaskId, CancellationToken cancellationToken) =>
        tasks.CompleteSubTaskAsync(id, subTaskId, cancellationToken);
}
