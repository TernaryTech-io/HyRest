using HyRest.Utilities;
using Ternary.Data.Conversion.Extensions;

namespace HyRest.OnBase.Workflow;

/// <summary>A workflow queue: a step in a life cycle that holds work items.</summary>
public class Queue : OnBaseItemTypeService<OnBaseWorkflow, QueueModel>
{
    /// <summary>Wraps a queue OnBase returned.</summary>
    public Queue(OnBaseWorkflow workflow, QueueModel item) : base(workflow, item)
    {
    }

    /// <summary>The id of the life cycle the queue belongs to, or 0 when OnBase did not say.</summary>
    public long LifeCycleId => string.IsNullOrEmpty(Item.LifeCycleId) ? 0 : Item.LifeCycleId.ConvertTo<long>();

    /// <summary>The life cycle the queue belongs to, or <see langword="null"/> if the user cannot see it.</summary>
    public LifeCycle? LifeCycle => LifeCycleId == 0 ? null : Module.LifeCycles.Find(LifeCycleId);

    /// <summary>Where the queue sits in its life cycle.</summary>
    public int Sequence => Item.Sequence;

    /// <summary>The id of the queue's small icon.</summary>
    public string? SmallImageId => Item.SmallImageID;

    /// <summary>The id of the queue's large icon.</summary>
    public string? LargeImageId => Item.LargeImageID;

    /// <summary>The filters the user can apply to the queue's work items.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<WorkflowFilter>> GetFiltersAsync(CancellationToken token = default)
    {
        var col = await Module.Service.GetQueueFilters(Item.Id, token).ConfigureAwait(false);
        return col?.Items?.Select(f => new WorkflowFilter(Module, this, f)).ToList() ?? [];
    }

    /// <inheritdoc cref="GetFiltersAsync"/>
    public IReadOnlyList<WorkflowFilter> GetFilters() => Sync(GetFiltersAsync);

    /// <summary>
    /// Gets the work items in the queue that the current user can work on.
    /// </summary>
    /// <remarks>
    /// In a standard queue that is every item; in a load balanced queue, the items assigned to the user;
    /// in a life cycle with ownership, the items the user owns and the items nobody owns; in an approval
    /// queue, the items waiting for the user's approval.
    /// </remarks>
    /// <param name="filter">
    /// The filter to apply, from <see cref="GetFiltersAsync"/>. When <see langword="null"/>, the queue's
    /// default filter applies, if it has one.
    /// </param>
    /// <param name="maxResults">The most items to return; OnBase defaults to 2000.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The work items and the columns to show for them; empty if the queue does not exist or the user cannot see it.</returns>
    public Task<QueueQueryResult> GetWorkItemsAsync(WorkflowFilter? filter = null, int? maxResults = null, CancellationToken token = default)
        => QueryAsync(new QueueWorkItemQueryModel
        {
            QueryType = QueueWorkItemQueryType.CurrentUserWorkItems,
            // OnBase refuses applyDefaultFilter together with filterId.
            FilterId = filter is null ? null : checked((int)filter.Id),
            MaxResults = maxResults,
        }, token);

    /// <inheritdoc cref="GetWorkItemsAsync(WorkflowFilter?, int?, CancellationToken)"/>
    public QueueQueryResult GetWorkItems(WorkflowFilter? filter = null, int? maxResults = null)
        => Sync(ct => GetWorkItemsAsync(filter, maxResults, ct));

    /// <summary>
    /// Gets the work items in the queue that the current user can work on, without the queue's default filter.
    /// </summary>
    /// <param name="maxResults">The most items to return; OnBase defaults to 2000.</param>
    /// <param name="token">Cancels the request.</param>
    public Task<QueueQueryResult> GetAllWorkItemsAsync(int? maxResults = null, CancellationToken token = default)
        => QueryAsync(new QueueWorkItemQueryModel
        {
            QueryType = QueueWorkItemQueryType.CurrentUserWorkItems,
            ApplyDefaultFilter = false,
            MaxResults = maxResults,
        }, token);

    /// <inheritdoc cref="GetAllWorkItemsAsync(int?, CancellationToken)"/>
    public QueueQueryResult GetAllWorkItems(int? maxResults = null)
        => Sync(ct => GetAllWorkItemsAsync(maxResults, ct));

    private async Task<QueueQueryResult> QueryAsync(QueueWorkItemQueryModel query, CancellationToken token)
    {
        var result = await Module.Service.GetQueueWorkItems(Item.Id, query, token).ConfigureAwait(false);
        return new QueueQueryResult(Module, this, result ?? new QueueQueryResultModel());
    }

    /// <summary>The ad hoc tasks the user can run on work items in this queue.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<AdHocTask>> GetAdHocTasksAsync(CancellationToken token = default)
    {
        var col = await Module.Service.GetAdHocTasks(Item.Id, token).ConfigureAwait(false);
        return col?.Items.Select(t => new AdHocTask(Module, this, t)).ToList() ?? [];
    }

    /// <inheritdoc cref="GetAdHocTasksAsync"/>
    public IReadOnlyList<AdHocTask> GetAdHocTasks() => Sync(GetAdHocTasksAsync);

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
