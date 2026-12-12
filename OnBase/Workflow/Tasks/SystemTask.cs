using HyRest.Utilities;

namespace HyRest.OnBase.Workflow;

/// <summary>A system task: a task that runs on work items wherever they are, without a queue.</summary>
public class SystemTask : OnBaseItemTypeService<OnBaseWorkflow, SystemTaskModel>
{
    /// <summary>Wraps a system task OnBase returned.</summary>
    public SystemTask(OnBaseWorkflow workflow, SystemTaskModel item) : base(workflow, item)
    {
    }

    /// <summary>The id of the task's small icon.</summary>
    public string? SmallImageId => Item.SmallImageID;

    /// <summary>The id of the task's large icon.</summary>
    public string? LargeImageId => Item.LargeImageId;

    /// <summary>Runs the task on <paramref name="workItems"/>.</summary>
    /// <remarks>OnBase does not answer until the task has finished, so a long task can run into the request timeout.</remarks>
    /// <param name="workItems">The work items; at least one.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The outcome, or <see langword="null"/> if OnBase has no such task.</returns>
    public async Task<TaskExecutionResult?> ExecuteAsync(IEnumerable<WorkItem> workItems, CancellationToken token = default)
    {
        var request = OnBaseWorkflow.ToExecuteModel(workItems);
        var result = await Module.Service.ExecuteSystemTask(Item.Id, request, token).ConfigureAwait(false);
        return Module.ToResult(result);
    }

    /// <inheritdoc cref="ExecuteAsync"/>
    public TaskExecutionResult? Execute(params IEnumerable<WorkItem> workItems)
        => Sync(ct => ExecuteAsync(workItems, ct));

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
