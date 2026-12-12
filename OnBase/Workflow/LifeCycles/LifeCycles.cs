namespace HyRest.OnBase.Workflow;

/// <summary>The life cycles the user can see, fetched from OnBase on first use. Look items up by id, name or system name.</summary>
public class LifeCycles : OnBaseItemTypeCollectionService<OnBaseWorkflow, LifeCycle>
{
    internal LifeCycles(OnBaseWorkflow workflow) : base(workflow)
    {
    }

    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        var col = await Module.Service.GetLifeCycles(token).ConfigureAwait(false);
        foreach (var item in col?.Items ?? [])
            Add(new LifeCycle(Module, item));
    }

    /// <inheritdoc />
    protected override async Task<LifeCycle?> GetOne(string id, CancellationToken token = default)
    {
        var model = await Module.Service.GetLifeCycle(id, token).ConfigureAwait(false);
        return model is null ? null : new LifeCycle(Module, model);
    }
}
