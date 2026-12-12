using HyRest.Utilities;
using System.Text.Json.Serialization;

namespace HyRest.OnBase.Workflow;

/// <summary>An ad hoc task: a task a user runs by hand on work items in a queue.</summary>
public class AdHocTask : OnBaseItemTypeService<OnBaseWorkflow, AdHocTaskModel>
{
    /// <summary>Wraps an ad hoc task OnBase returned for <paramref name="queue"/>.</summary>
    public AdHocTask(OnBaseWorkflow workflow, Queue queue, AdHocTaskModel item) : base(workflow, item)
    {
        Queue = queue;
    }

    /// <summary>The queue the task runs in.</summary>
    [JsonIgnore]
    public Queue Queue { get; }

    /// <summary>The name shown to users.</summary>
    public string? DisplayName => Item.DisplayName;

    /// <summary>The id of the task's small icon.</summary>
    public string? SmallImageId => Item.SmallImageId;

    /// <summary>The id of the task's large icon.</summary>
    public string? LargeImageId => Item.LargeImageId;

    /// <summary>
    /// Runs the task on <paramref name="workItems"/>, which must be in <see cref="Queue"/>.
    /// </summary>
    /// <remarks>
    /// OnBase does not answer until the task has finished, so a long task can run into the request timeout.
    /// Items that are locked, have left the queue and so on are skipped and listed in
    /// <see cref="TaskExecutionResult.SkippedWorkItems"/>.
    /// </remarks>
    /// <param name="workItems">The work items; at least one.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The outcome, or <see langword="null"/> if OnBase has no such task.</returns>
    public async Task<TaskExecutionResult?> ExecuteAsync(IEnumerable<WorkItem> workItems, CancellationToken token = default)
    {
        var request = OnBaseWorkflow.ToExecuteModel(workItems);
        var result = await Module.Service.ExecuteAdHocTask(Item.Id, Queue.Id.ToString(), request, token).ConfigureAwait(false);
        return Module.ToResult(result);
    }

    /// <inheritdoc cref="ExecuteAsync"/>
    public TaskExecutionResult? Execute(params IEnumerable<WorkItem> workItems)
        => Sync(ct => ExecuteAsync(workItems, ct));

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
