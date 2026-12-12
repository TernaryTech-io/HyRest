using HyRest.Utilities;

namespace HyRest.OnBase.Workflow;

/// <summary>The Workflow Approval Management roles, fetched from OnBase on first use. Look items up by id, name or system name.</summary>
public class ApprovalRoles : OnBaseItemTypeCollectionService<OnBaseWorkflow, ApprovalRole>
{
    internal ApprovalRoles(OnBaseWorkflow workflow) : base(workflow)
    {
    }

    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        var col = await Module.Service.GetApprovalRoles(token).ConfigureAwait(false);
        foreach (var item in col?.Items ?? [])
            Add(new ApprovalRole(Module, item));
    }

    /// <inheritdoc />
    protected override async Task<ApprovalRole?> GetOne(string id, CancellationToken token = default)
    {
        var model = await Module.Service.GetApprovalRole(id, token).ConfigureAwait(false);
        return model is null ? null : new ApprovalRole(Module, model);
    }
}

/// <summary>A Workflow Approval Management role.</summary>
public class ApprovalRole : OnBaseItemTypeService<OnBaseWorkflow, ApprovalRoleModel>
{
    /// <summary>Wraps an approval role OnBase returned.</summary>
    public ApprovalRole(OnBaseWorkflow workflow, ApprovalRoleModel item) : base(workflow, item)
    {
    }

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
