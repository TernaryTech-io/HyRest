namespace HyRest.OnBase.Workflow;

/// <summary>Every system task the user can run, fetched from OnBase on first use. Look items up by id, name or system name.</summary>
public class SystemTasks : OnBaseItemTypeCollectionService<OnBaseWorkflow, SystemTask>
{
    internal SystemTasks(OnBaseWorkflow workflow) : base(workflow)
    {
    }

    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        var col = await Module.Service.GetSystemTasks(null, null, token).ConfigureAwait(false);
        foreach (var item in col?.Items ?? [])
            Add(new SystemTask(Module, item));
    }

    /// <inheritdoc />
    protected override async Task<SystemTask?> GetOne(string id, CancellationToken token = default)
    {
        var model = await Module.Service.GetSystemTask(id, token).ConfigureAwait(false);
        return model is null ? null : new SystemTask(Module, model);
    }
}
