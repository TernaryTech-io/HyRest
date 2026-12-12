namespace HyRest.OnBase.Workflow;

/// <summary>The API tasks the user can run, fetched from OnBase on first use. Look items up by id, name or system name.</summary>
public class ApiTasks : OnBaseItemTypeCollectionService<OnBaseWorkflow, WorkflowApiTask>
{
    internal ApiTasks(OnBaseWorkflow workflow) : base(workflow)
    {
    }

    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        var col = await Module.Service.GetApiTasks(token).ConfigureAwait(false);
        foreach (var item in col?.Items ?? [])
            Add(new WorkflowApiTask(Module, item));
    }

    /// <inheritdoc />
    protected override async Task<WorkflowApiTask?> GetOne(string id, CancellationToken token = default)
    {
        var model = await Module.Service.GetApiTask(id, token).ConfigureAwait(false);
        return model is null ? null : new WorkflowApiTask(Module, model);
    }
}
