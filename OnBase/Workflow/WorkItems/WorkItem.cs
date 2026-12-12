using HyRest.Utilities;
using System.Text.Json.Serialization;

namespace HyRest.OnBase.Workflow;

/// <summary>
/// A work item: a document, WorkView object or other item that moves through workflow.
/// </summary>
/// <remarks>
/// Read work items from a queue with <see cref="Queue.GetWorkItemsAsync(WorkflowFilter?, int?, CancellationToken)"/>,
/// or refer to one by id with <see cref="OnBaseWorkflow.GetWorkItem(WorkItemTypeEnum, string, string?)"/>.
/// </remarks>
public sealed class WorkItem : OnBaseRestService
{
    internal WorkItem(OnBaseWorkflow workflow, WorkItemTypeEnum type, string id, string? classId = null,
        Queue? queue = null, IReadOnlyList<WorkItemDisplayValue>? displayValues = null)
        : base(workflow)
    {
        Type = type;
        Id = id;
        ClassId = classId;
        Queue = queue;
        DisplayValues = displayValues ?? [];
    }

    internal static WorkItem FromQueueResult(OnBaseWorkflow workflow, Queue queue, QueueQueryWorkItemResultModel model,
        IReadOnlyList<DisplayColumnConfigurationModel> columns)
    {
        var values = model.DisplayColumns?
            .Select(v => new WorkItemDisplayValue(
                columns.FirstOrDefault(c => c.Index.ToString() == v.Index),
                v.Values?.ToList() ?? []))
            .ToList();
        return new WorkItem(workflow, ToWorkItemType(model.WorkItemType), model.Id ?? string.Empty, model.ClassId, queue, values);
    }

    internal static WorkItemTypeEnum ToWorkItemType(QueueQueryWorkItemResultModelWorkItemType type)
        => Enum.Parse<WorkItemTypeEnum>(type.ToString());

    private OnBaseWorkflow Workflow => (OnBaseWorkflow)Module;

    /// <summary>The work item id, such as the document handle or WorkView object id.</summary>
    public string Id { get; }

    /// <summary>The WorkView class id, for WorkView objects.</summary>
    public string? ClassId { get; }

    /// <summary>What the work item is.</summary>
    public WorkItemTypeEnum Type { get; }

    /// <summary>The queue the work item was read from, or <see langword="null"/> when it was referred to by id.</summary>
    [JsonIgnore]
    public Queue? Queue { get; }

    /// <summary>The values of the queue's display columns, when the item was read from a queue.</summary>
    public IReadOnlyList<WorkItemDisplayValue> DisplayValues { get; }

    /// <summary>The first value of the display column headed <paramref name="heading"/>, or <see langword="null"/>.</summary>
    public string? GetDisplayValue(string heading)
        => DisplayValues.FirstOrDefault(v => string.Equals(v.Heading, heading, StringComparison.OrdinalIgnoreCase))?.Value;

    /// <summary>The id OnBase expects when a task runs on this work item.</summary>
    public WorkItemIDModel ToModel() => new() { Id = Id, ClassId = ClassId, Type = Type };

    /// <summary>The life cycles and queues the work item is in.</summary>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The locations; empty if the item does not exist or the user cannot see it.</returns>
    public async Task<IReadOnlyList<WorkItemLocation>> GetLocationsAsync(CancellationToken token = default)
    {
        var col = await Workflow.Service.GetWorkItemLocations(Type, Id, ClassId, token).ConfigureAwait(false);
        return col?.Items?.Select(l => new WorkItemLocation(Workflow, l)).ToList() ?? [];
    }

    /// <inheritdoc cref="GetLocationsAsync"/>
    public IReadOnlyList<WorkItemLocation> GetLocations() => Sync(GetLocationsAsync);

    /// <summary>The work item's workflow history: when it entered and left a queue, and who moved it.</summary>
    /// <param name="lifeCycle">Narrows the history to one life cycle.</param>
    /// <param name="queue">Narrows the history to one queue.</param>
    /// <param name="startDate">Leaves out entries before this time.</param>
    /// <param name="endDate">Leaves out entries after this time.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The history, or <see langword="null"/> if the item does not exist or the user cannot see it.</returns>
    public Task<WorkItemWorkFlowHistoryModel?> GetHistoryAsync(LifeCycle? lifeCycle = null, Queue? queue = null,
        DateTimeOffset? startDate = null, DateTimeOffset? endDate = null, CancellationToken token = default)
        => Workflow.Service.GetWorkItemHistory(Type, Id, ClassId, lifeCycle?.Id.ToString(), queue?.Id.ToString(), startDate, endDate, token);

    /// <inheritdoc cref="GetHistoryAsync"/>
    public WorkItemWorkFlowHistoryModel? GetHistory(LifeCycle? lifeCycle = null, Queue? queue = null,
        DateTimeOffset? startDate = null, DateTimeOffset? endDate = null)
        => Sync(ct => GetHistoryAsync(lifeCycle, queue, startDate, endDate, ct));

    /// <summary>Opens the document this work item is.</summary>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The document, or <see langword="null"/> if it does not exist or the user cannot see it.</returns>
    /// <exception cref="InvalidOperationException">The work item is not a document.</exception>
    public Task<Document?> GetDocumentAsync(CancellationToken token = default)
    {
        if (Type != WorkItemTypeEnum.Document)
            throw new InvalidOperationException($"Work item {Id} is a {Type}, not a document.");
        return Workflow.Core.GetDocumentByIdAsync(Id, token);
    }

    /// <inheritdoc cref="GetDocumentAsync"/>
    public Document? GetDocument() => Sync(GetDocumentAsync);

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}

/// <summary>A work item's value in one of its queue's display columns.</summary>
/// <param name="Column">The column, or <see langword="null"/> when OnBase did not describe it.</param>
/// <param name="Values">The values; a multi-value keyword can have several.</param>
public sealed record WorkItemDisplayValue(DisplayColumnConfigurationModel? Column, IReadOnlyList<string> Values)
{
    /// <summary>The column heading.</summary>
    public string? Heading => Column?.Heading;

    /// <summary>The first value, or <see langword="null"/>.</summary>
    public string? Value => Values.Count > 0 ? Values[0] : null;
}
