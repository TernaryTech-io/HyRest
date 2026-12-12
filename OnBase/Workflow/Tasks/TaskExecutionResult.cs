using System.Text.Json.Serialization;

namespace HyRest.OnBase.Workflow;

/// <summary>The outcome of running an ad hoc, system or API task.</summary>
public sealed class TaskExecutionResult
{
    internal TaskExecutionResult(OnBaseWorkflow workflow, ExecuteTaskResultModel model)
    {
        Model = model;
        if (model is ExecuteTaskCompletedModel completed)
        {
            SkippedWorkItems = completed.Items?
                .Select(i => new SkippedWorkItem(new WorkItem(workflow, i.Type, i.Id ?? string.Empty, i.ClassId), i.Reason))
                .ToList() ?? [];
            if (completed.ApiTask?.CreatedWorkItem is { } created)
                CreatedWorkItem = new WorkItem(workflow, created.Type, created.Id ?? string.Empty, created.ClassId);
        }
        else
        {
            SkippedWorkItems = [];
        }
    }

    /// <summary>The task ran. Some work items may still have been skipped; see <see cref="SkippedWorkItems"/>.</summary>
    public bool IsCompleted => Model is ExecuteTaskCompletedModel;

    /// <summary>The task failed; see <see cref="Problem"/>.</summary>
    public bool IsFailed => Model is ExecuteTaskFailedModel;

    /// <summary>Why the task failed, or <see langword="null"/> when it did not.</summary>
    public ProblemModel? Problem => (Model as ExecuteTaskFailedModel)?.Details;

    /// <summary>The work items the task did not run on, and why.</summary>
    public IReadOnlyList<SkippedWorkItem> SkippedWorkItems { get; }

    /// <summary>The work item an API task created because it found none to act on, or <see langword="null"/>.</summary>
    public WorkItem? CreatedWorkItem { get; }

    /// <summary>What OnBase returned.</summary>
    [JsonIgnore]
    public ExecuteTaskResultModel Model { get; }
}

/// <summary>A work item a task did not run on.</summary>
/// <param name="WorkItem">The work item.</param>
/// <param name="Reason">Why: it was locked, had left the queue, was owned by someone else, or another reason.</param>
public sealed record SkippedWorkItem(WorkItem WorkItem, ItemsReason Reason);
