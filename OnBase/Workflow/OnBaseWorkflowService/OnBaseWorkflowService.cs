using HyRest.Cache;
using Microsoft.Extensions.Logging;

namespace HyRest.OnBase.ApiServices;

/// <summary>Calls the OnBase Workflow REST API.</summary>
public partial class OnBaseWorkflowService : OnBaseService<IOnBaseWorkflowAPI>, IOnBaseWorkflowService
{
    /// <summary>Created by dependency injection.</summary>
    public OnBaseWorkflowService(OnBaseAppCache cache, OnBaseClientFactory hylandClientFactory, ILogger<OnBaseWorkflowService> logger)
        : base(cache, hylandClientFactory, logger)
    {
    }
}
