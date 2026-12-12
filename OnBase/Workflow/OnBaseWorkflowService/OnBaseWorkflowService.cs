using HyRest.Cache;
using Microsoft.Extensions.Logging;

namespace HyRest.OnBase.ApiServices;

/// <summary>Calls the OnBase Workflow REST API.</summary>
/// <remarks>Life cycles and queues are cached per user, like the other configuration items.</remarks>
public partial class OnBaseWorkflowService : OnBaseService<IOnBaseWorkflowAPI>, IOnBaseWorkflowService
{
    /// <summary>Created by dependency injection.</summary>
    public OnBaseWorkflowService(OnBaseAppCache cache, OnBaseClientFactory hylandClientFactory, ILogger<OnBaseWorkflowService> logger)
        : base(cache, hylandClientFactory, logger)
    {
    }

    private string Language => Options.DefaultLanguage;

    /// <inheritdoc />
    public async Task<LifeCycleCollectionModel?> GetLifeCycles(CancellationToken token = default)
    {
        var col = await Run(api => api.GetLifeCycles(null, null, Language), token).ConfigureAwait(false);
        foreach (var item in col?.Items ?? [])
            await Cache.SetAsync(item, token, CachePrefix).ConfigureAwait(false);
        return col;
    }

    /// <inheritdoc />
    public async Task<LifeCycleModel?> GetLifeCycle(string lifeCycleId, CancellationToken token = default)
    {
        if (Cache.TryGetValue(lifeCycleId, out LifeCycleModel? cached, CachePrefix))
            return cached;
        var item = await Run(api => api.GetLifeCycleById(lifeCycleId, Language), token).ConfigureAwait(false);
        if (item is not null)
            await Cache.SetAsync(item, token, CachePrefix).ConfigureAwait(false);
        return item;
    }

    /// <inheritdoc />
    public async Task<QueueCollectionModel?> GetQueues(string? lifeCycleId = null, CancellationToken token = default)
    {
        var col = await Run(api => api.GetQueues(null, null, lifeCycleId, null, Language), token).ConfigureAwait(false);
        foreach (var item in col?.Items ?? [])
            await Cache.SetAsync(item, token, CachePrefix).ConfigureAwait(false);
        return col;
    }

    /// <inheritdoc />
    public async Task<QueueModel?> GetQueue(string queueId, CancellationToken token = default)
    {
        if (Cache.TryGetValue(queueId, out QueueModel? cached, CachePrefix))
            return cached;
        var item = await Run(api => api.GetQueueById(queueId, Language), token).ConfigureAwait(false);
        if (item is not null)
            await Cache.SetAsync(item, token, CachePrefix).ConfigureAwait(false);
        return item;
    }

    /// <inheritdoc />
    public Task<WorkflowFilterCollectionModel?> GetQueueFilters(string queueId, CancellationToken token = default)
        => Run(api => api.GetInboxFiltersByQueueId(queueId, Language), token);

    /// <inheritdoc />
    public Task<QueueQueryResultModel?> GetQueueWorkItems(string queueId, QueueWorkItemQueryModel query, CancellationToken token = default)
        => Run(api => api.GetQueueWorkItems(queueId, query), token);

    /// <inheritdoc />
    public Task<AdHocTaskCollectionModel?> GetAdHocTasks(string queueId, CancellationToken token = default)
        => Run(api => api.GetAdHocTasks(queueId, Language), token);

    /// <inheritdoc />
    public Task<AdHocTaskModel?> GetAdHocTask(string adHocTaskId, CancellationToken token = default)
        => Run(api => api.GetAdHocTaskById(adHocTaskId, Language), token);

    /// <inheritdoc />
    public Task<ExecuteTaskResultModel?> ExecuteAdHocTask(string adHocTaskId, string queueId, ExecuteTaskModel request, CancellationToken token = default)
        => Run(api => api.ExecuteAdHocTask(adHocTaskId, queueId, request, Language), token);

    /// <inheritdoc />
    public Task<SystemTaskCollectionModel?> GetSystemTasks(WorkItemTypeEnum? workItemType = null, string? itemTypeId = null, CancellationToken token = default)
        => Run(api => api.GetSystemTasks(null, null, workItemType, itemTypeId, Language), token);

    /// <inheritdoc />
    public Task<SystemTaskModel?> GetSystemTask(string systemTaskId, CancellationToken token = default)
        => Run(api => api.GetSystemTaskById(systemTaskId, Language), token);

    /// <inheritdoc />
    public Task<ExecuteTaskResultModel?> ExecuteSystemTask(string systemTaskId, ExecuteTaskModel request, CancellationToken token = default)
        => Run(api => api.ExecuteSystemTask(systemTaskId, request, Language), token);

    /// <inheritdoc />
    public Task<bool> CancelTask(string operationId, CancellationToken token = default)
        => Run(api => api.CancelTask(operationId), token);

    /// <inheritdoc />
    public Task<ExecuteTaskResultModel?> ResumeTask(string operationId, ExecuteTaskUIResponseBreakpointModel response, CancellationToken token = default)
        => Run(api => api.ResumeTaskUserInteraction(operationId, response, Language), token);

    /// <inheritdoc />
    public Task<WorkItemLocationCollectionModel?> GetWorkItemLocations(WorkItemTypeEnum workItemType, string id, string? classId = null, CancellationToken token = default)
        => Run(api => api.GetWorkItemLocations(workItemType, id, classId), token);

    /// <inheritdoc />
    public Task<WorkItemWorkFlowHistoryModel?> GetWorkItemHistory(WorkItemTypeEnum workItemType, string id, string? classId = null, string? lifeCycleId = null,
        string? queueId = null, DateTimeOffset? startDate = null, DateTimeOffset? endDate = null, CancellationToken token = default)
        => Run(api => api.GetWorkItemWorkflowHistory(workItemType, id, classId, lifeCycleId, queueId, startDate, endDate), token);

    /// <inheritdoc />
    public Task<ActionCollectionModel?> GetActions(int? lifeCycleId = null, CancellationToken token = default)
        => Run(api => api.GetActions(null, lifeCycleId), token);

    /// <inheritdoc />
    public Task<ActionModel?> GetAction(string actionId, CancellationToken token = default)
        => Run(api => api.GetActionById(actionId), token);

    /// <inheritdoc />
    public Task<RuleCollectionModel?> GetRules(int? lifeCycleId = null, CancellationToken token = default)
        => Run(api => api.GetRules(null, lifeCycleId), token);

    /// <inheritdoc />
    public Task<RuleModel?> GetRule(string ruleId, CancellationToken token = default)
        => Run(api => api.GetRuleById(ruleId), token);

    /// <inheritdoc />
    public Task<TaskListCollectionModel?> GetTaskLists(int? lifeCycleId = null, CancellationToken token = default)
        => Run(api => api.GetTaskLists(null, lifeCycleId), token);

    /// <inheritdoc />
    public Task<TaskListModel?> GetTaskList(string taskListId, CancellationToken token = default)
        => Run(api => api.GetTaskListById(taskListId), token);

    /// <inheritdoc />
    public Task<ApiTaskCollectionModel?> GetApiTasks(CancellationToken token = default)
        => Run(api => api.GetApiTasks(null, null), token);

    /// <inheritdoc />
    public Task<ApiTaskModel?> GetApiTask(string apiTaskId, CancellationToken token = default)
        => Run(api => api.GetApiTaskById(apiTaskId), token);

    /// <inheritdoc />
    public Task<ExecuteTaskResultModel?> ExecuteApiTask(string apiTaskId, ExecuteApiTaskModel request, CancellationToken token = default)
        => Run(api => api.ExecuteApiTask(apiTaskId, request, Language), token);

    /// <inheritdoc />
    public Task<ApprovalRoleCollectionModel?> GetApprovalRoles(CancellationToken token = default)
        => Run(api => api.GetWamApprovalRoles(null, null), token);

    /// <inheritdoc />
    public Task<ApprovalRoleModel?> GetApprovalRole(string approvalRoleId, CancellationToken token = default)
        => Run(api => api.GetWamApprovalRoleById(approvalRoleId), token);

    /// <inheritdoc />
    public Task<Response?> HealthCheck(CancellationToken token = default)
        => Run(api => api.Healthcheck(), token);
}
