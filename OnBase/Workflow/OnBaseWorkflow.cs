using HyRest.OnBase.ApiServices;
using HyRest.Utilities;

namespace HyRest.OnBase.Workflow;

/// <summary>The OnBase Workflow API: life cycles, queues, work items and tasks.</summary>
/// <remarks>
/// Life cycles, queues, system tasks, API tasks and approval roles are fetched from OnBase on first use
/// and can be looked up by id, name or system name. Work items come from a queue, see
/// <see cref="Queue.GetWorkItemsAsync(WorkflowFilter?, int?, CancellationToken)"/>, or from
/// <see cref="GetWorkItem(WorkItemTypeEnum, string, string?)"/> when the id is already known.
/// </remarks>
public sealed partial class OnBaseWorkflow : OnBaseModule<OnBaseWorkflowService>, IOnBaseWorkflow
{
    private readonly OnBaseApp _app;

    internal OnBaseWorkflow(OnBaseApp app, OnBaseWorkflowService service) : base(app, service)
    {
        _app = app;
        LifeCycles = new LifeCycles(this);
        Queues = new Queues(this);
        SystemTasks = new SystemTasks(this);
        ApiTasks = new ApiTasks(this);
        ApprovalRoles = new ApprovalRoles(this);
    }

    /// <summary>The life cycles the user can see.</summary>
    public LifeCycles LifeCycles { get; }

    /// <summary>The queues the user can see, in every life cycle.</summary>
    public Queues Queues { get; }

    /// <summary>Every system task the user can run. To narrow them to one work item type, use <see cref="GetSystemTasksAsync"/>.</summary>
    public SystemTasks SystemTasks { get; }

    /// <summary>The API tasks the user can run.</summary>
    public ApiTasks ApiTasks { get; }

    /// <summary>The Workflow Approval Management roles.</summary>
    public ApprovalRoles ApprovalRoles { get; }

    /// <summary>The Document Management API, for opening the document behind a work item.</summary>
    internal OnBaseCore Core => _app.Core;

    /// <summary>
    /// Refers to a work item by id, without calling OnBase. Use it to run a task on, or read the
    /// workflow locations and history of, an item whose id is already known.
    /// </summary>
    /// <param name="type">What the work item is: a document, a WorkView object and so on.</param>
    /// <param name="id">The work item id, such as the document handle.</param>
    /// <param name="classId">The WorkView class id; required for WorkView objects, ignored otherwise.</param>
    public WorkItem GetWorkItem(WorkItemTypeEnum type, string id, string? classId = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        return new WorkItem(this, type, id, classId);
    }

    /// <summary>Refers to <paramref name="document"/> as a work item, without calling OnBase.</summary>
    public WorkItem GetWorkItem(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return new WorkItem(this, WorkItemTypeEnum.Document, document.Id.ToString());
    }

    /// <summary>
    /// Gets the system tasks that can run on one kind of work item.
    /// </summary>
    /// <param name="type">The work item type.</param>
    /// <param name="itemTypeId">Narrows the tasks to one document type or WorkView class.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<SystemTask>> GetSystemTasksAsync(WorkItemTypeEnum type, string? itemTypeId = null, CancellationToken token = default)
    {
        var col = await Service.GetSystemTasks(type, itemTypeId, token).ConfigureAwait(false);
        return col?.Items.Select(i => new SystemTask(this, i)).ToList() ?? [];
    }

    /// <inheritdoc cref="GetSystemTasksAsync"/>
    public IReadOnlyList<SystemTask> GetSystemTasks(WorkItemTypeEnum type, string? itemTypeId = null)
        => SyncBridge.Run(ct => GetSystemTasksAsync(type, itemTypeId, ct), App.RequestTimeOut);

    /// <summary>
    /// Cancels a task that stopped to wait for user interaction.
    /// </summary>
    /// <param name="operationId">The operation id OnBase returned with the interaction request.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns><see langword="false"/> if OnBase has no such operation.</returns>
    public Task<bool> CancelTaskAsync(string operationId, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(operationId);
        return Service.CancelTask(operationId, token);
    }

    /// <inheritdoc cref="CancelTaskAsync"/>
    public bool CancelTask(string operationId)
        => SyncBridge.Run(ct => CancelTaskAsync(operationId, ct), App.RequestTimeOut);

    /// <summary>Checks that the Workflow API is up, and returns the versions it reports.</summary>
    /// <param name="token">Cancels the request.</param>
    public Task<Response?> HealthCheckAsync(CancellationToken token = default)
        => Service.HealthCheck(token);

    /// <inheritdoc cref="HealthCheckAsync"/>
    public Response? HealthCheck()
        => SyncBridge.Run(HealthCheckAsync, App.RequestTimeOut);

    internal TaskExecutionResult? ToResult(ExecuteTaskResultModel? model)
        => model is null ? null : new TaskExecutionResult(this, model);

    internal static ExecuteTaskModel ToExecuteModel(IEnumerable<WorkItem> workItems)
    {
        ArgumentNullException.ThrowIfNull(workItems);
        var items = workItems.Select(w => w.ToModel()).ToList();
        if (items.Count == 0)
            throw new ArgumentException("Pass at least one work item.", nameof(workItems));
        return new ExecuteTaskModel { WorkItems = items };
    }
}
