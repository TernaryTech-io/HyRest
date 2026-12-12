using HyRest.Utilities;

namespace HyRest.OnBase.Workflow;

/// <summary>A filter that narrows the work items read from a queue.</summary>
public class WorkflowFilter : OnBaseItemTypeService<OnBaseWorkflow, WorkflowFilterModel>
{
    /// <summary>Wraps a filter OnBase returned for <paramref name="queue"/>.</summary>
    public WorkflowFilter(OnBaseWorkflow workflow, Queue queue, WorkflowFilterModel item) : base(workflow, item)
    {
        Queue = queue;
    }

    /// <summary>The queue the filter was read from.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public Queue Queue { get; }

    /// <summary>Gets the work items in <see cref="Queue"/> that pass this filter.</summary>
    /// <param name="maxResults">The most items to return; OnBase defaults to 2000.</param>
    /// <param name="token">Cancels the request.</param>
    public Task<QueueQueryResult> GetWorkItemsAsync(int? maxResults = null, CancellationToken token = default)
        => Queue.GetWorkItemsAsync(this, maxResults, token);

    /// <inheritdoc cref="GetWorkItemsAsync"/>
    public QueueQueryResult GetWorkItems(int? maxResults = null)
        => Queue.GetWorkItems(this, maxResults);

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
