using HyRest.Utilities;

namespace HyRest.OnBase.Workflow;

/// <summary>A workflow life cycle: the queues a work item moves through, and the actions, rules and task lists that move it.</summary>
public class LifeCycle : OnBaseItemTypeService<OnBaseWorkflow, LifeCycleModel>
{
    /// <summary>Wraps a life cycle OnBase returned.</summary>
    public LifeCycle(OnBaseWorkflow workflow, LifeCycleModel item) : base(workflow, item)
    {
    }

    /// <summary>The help text configured for the life cycle.</summary>
    public string? HelpText => Item.HelpText;

    /// <summary>The id of the life cycle's small icon.</summary>
    public string? SmallImageId => Item.SmallImageID;

    /// <summary>The life cycle's queues the user can see, in their configured order.</summary>
    public IReadOnlyList<Queue> Queues
        => Module.Queues.Where(q => q.LifeCycleId == Id).OrderBy(q => q.Sequence).ToList();

    /// <inheritdoc cref="Queues"/>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<Queue>> GetQueuesAsync(CancellationToken token = default)
    {
        var all = await Module.Queues.ToListAsync(token).ConfigureAwait(false);
        return all.Where(q => q.LifeCycleId == Id).OrderBy(q => q.Sequence).ToList();
    }

    /// <summary>The actions configured in the life cycle.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<ActionModel>> GetActionsAsync(CancellationToken token = default)
        => (await Module.Service.GetActions(checked((int)Id), token).ConfigureAwait(false))?.Items.ToList() ?? [];

    /// <inheritdoc cref="GetActionsAsync"/>
    public IReadOnlyList<ActionModel> GetActions() => Sync(GetActionsAsync);

    /// <summary>The rules configured in the life cycle.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<RuleModel>> GetRulesAsync(CancellationToken token = default)
        => (await Module.Service.GetRules(checked((int)Id), token).ConfigureAwait(false))?.Items?.ToList() ?? [];

    /// <inheritdoc cref="GetRulesAsync"/>
    public IReadOnlyList<RuleModel> GetRules() => Sync(GetRulesAsync);

    /// <summary>The task lists configured in the life cycle.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<TaskListModel>> GetTaskListsAsync(CancellationToken token = default)
        => (await Module.Service.GetTaskLists(checked((int)Id), token).ConfigureAwait(false))?.Items?.ToList() ?? [];

    /// <inheritdoc cref="GetTaskListsAsync"/>
    public IReadOnlyList<TaskListModel> GetTaskLists() => Sync(GetTaskListsAsync);

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
