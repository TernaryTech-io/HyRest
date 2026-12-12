using Ternary.Data.Conversion.Extensions;

namespace HyRest.OnBase.Workflow;

/// <summary>A life cycle and queue that a work item is in.</summary>
public sealed class WorkItemLocation
{
    private readonly OnBaseWorkflow _workflow;

    internal WorkItemLocation(OnBaseWorkflow workflow, WorkItemLocationModel model)
    {
        _workflow = workflow;
        LifeCycleId = string.IsNullOrEmpty(model.LifeCycleId) ? 0 : model.LifeCycleId.ConvertTo<long>();
        QueueId = string.IsNullOrEmpty(model.QueueId) ? 0 : model.QueueId.ConvertTo<long>();
    }

    /// <summary>The life cycle id.</summary>
    public long LifeCycleId { get; }

    /// <summary>The queue id.</summary>
    public long QueueId { get; }

    /// <summary>The life cycle, or <see langword="null"/> if the user cannot see it.</summary>
    public Task<LifeCycle?> GetLifeCycleAsync(CancellationToken token = default)
        => _workflow.LifeCycles.FindAsync(LifeCycleId.ToString(), token);

    /// <summary>The queue, or <see langword="null"/> if the user cannot see it.</summary>
    public Task<Queue?> GetQueueAsync(CancellationToken token = default)
        => _workflow.Queues.FindAsync(QueueId.ToString(), token);
}
