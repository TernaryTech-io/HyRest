namespace HyRest.OnBase.Workflow;

/// <summary>The queues the user can see, in every life cycle, fetched from OnBase on first use. Look items up by id, name or system name.</summary>
/// <remarks>Queue names are only unique within a life cycle; to look a queue up by name, prefer <see cref="LifeCycle.Queues"/>.</remarks>
public class Queues : OnBaseItemTypeCollectionService<OnBaseWorkflow, Queue>
{
    internal Queues(OnBaseWorkflow workflow) : base(workflow)
    {
    }

    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        var col = await Module.Service.GetQueues(null, token).ConfigureAwait(false);
        foreach (var item in col?.Items ?? [])
            Add(new Queue(Module, item));
    }

    /// <inheritdoc />
    protected override async Task<Queue?> GetOne(string id, CancellationToken token = default)
    {
        var model = await Module.Service.GetQueue(id, token).ConfigureAwait(false);
        return model is null ? null : new Queue(Module, model);
    }
}
