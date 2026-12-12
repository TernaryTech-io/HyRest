using HyRest.OnBase.ApiServices;

namespace HyRest.OnBase.Workflow;

/// <summary>The OnBase Workflow API: life cycles, queues, work items and tasks.</summary>
public sealed partial class OnBaseWorkflow : OnBaseModule<OnBaseWorkflowService>, IOnBaseWorkflow
{
    internal OnBaseWorkflow(OnBaseApp app, OnBaseWorkflowService service) : base(app, service)
    {
    }
}
