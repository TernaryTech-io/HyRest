using Ternary.Data.Conversion.Extensions;

namespace HyRest.OnBase.Workflow;

/// <summary>The work items read from a queue, with the columns OnBase shows for them.</summary>
public sealed class QueueQueryResult
{
    internal QueueQueryResult(OnBaseWorkflow workflow, Queue queue, QueueQueryResultModel model)
    {
        Queue = queue;
        Model = model;
        Columns = model.DisplayColumns?.OrderBy(c => c.Index).ToList() ?? [];
        WorkItems = model.Items?.Select(i => WorkItem.FromQueueResult(workflow, queue, i, Columns)).ToList() ?? [];
        FilterId = string.IsNullOrEmpty(model.FilterId) ? 0 : model.FilterId.ConvertTo<long>();
    }

    /// <summary>The queue the items were read from.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public Queue Queue { get; }

    /// <summary>The columns OnBase shows for the queue, in display order.</summary>
    public IReadOnlyList<DisplayColumnConfigurationModel> Columns { get; }

    /// <summary>The work items, each with its column values.</summary>
    public IReadOnlyList<WorkItem> WorkItems { get; }

    /// <summary>The id of the filter OnBase applied, or 0 when none was applied.</summary>
    public long FilterId { get; }

    /// <summary>What OnBase returned.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public QueueQueryResultModel Model { get; }
}
