using HyRest.Utilities;

namespace HyRest.OnBase.Workflow;

/// <summary>
/// An API task: a task an integration runs by name, passing data that the task's
/// task lists use to find (or create) the work item to act on.
/// </summary>
public class WorkflowApiTask : OnBaseItemTypeService<OnBaseWorkflow, ApiTaskModel>
{
    /// <summary>Wraps an API task OnBase returned.</summary>
    public WorkflowApiTask(OnBaseWorkflow workflow, ApiTaskModel item) : base(workflow, item)
    {
    }

    /// <summary>Runs the task.</summary>
    /// <remarks>
    /// When the task is configured to create a work item for its On Not Found task list,
    /// <see cref="TaskExecutionResult.CreatedWorkItem"/> holds the item it created.
    /// </remarks>
    /// <param name="data">The data the task expects, serialized as JSON.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The outcome, or <see langword="null"/> if OnBase has no such task.</returns>
    public async Task<TaskExecutionResult?> ExecuteAsync(object? data = null, CancellationToken token = default)
    {
        var result = await Module.Service.ExecuteApiTask(Item.Id, new ExecuteApiTaskModel { Data = data }, token).ConfigureAwait(false);
        return Module.ToResult(result);
    }

    /// <inheritdoc cref="ExecuteAsync"/>
    public TaskExecutionResult? Execute(object? data = null)
        => Sync(ct => ExecuteAsync(data, ct));

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
