namespace HyRest.OnBase.Administration;

/// <summary>The OnBase user groups the current user can administer, fetched on first use.</summary>
public sealed class UserGroups : AdministrationCollection<UserGroup, UserGroupModel>
{
    internal UserGroups(OnBaseAdministration module) : base(module)
    {
    }

    /// <inheritdoc />
    private protected override async Task<IEnumerable<UserGroupModel>?> ListAsync(CancellationToken token)
        => (await Service.GetUserGroups(token).ConfigureAwait(false))?.Items;

    /// <inheritdoc />
    private protected override Task<UserGroupModel?> GetAsync(string id, CancellationToken token)
        => Service.GetUserGroup(id, token);

    /// <inheritdoc />
    private protected override UserGroup Wrap(UserGroupModel model, bool detailed) => new(Module, model, detailed);

    /// <summary>Creates a user group.</summary>
    /// <param name="name">The group name.</param>
    /// <param name="members">The users who join the group.</param>
    /// <param name="configure">Sets other options on the new group.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The new group.</returns>
    public async Task<UserGroup> CreateAsync(string name, IEnumerable<User>? members = null, Action<UserGroupPOST>? configure = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        var model = new UserGroupPOST { Name = name, UserIds = members?.Select(u => checked((int)u.Id)).ToList() };
        configure?.Invoke(model);
        return Created(await Service.CreateUserGroup(model, token).ConfigureAwait(false));
    }

    /// <inheritdoc cref="CreateAsync"/>
    public UserGroup Create(string name, IEnumerable<User>? members = null, Action<UserGroupPOST>? configure = null)
        => Sync(ct => CreateAsync(name, members, configure, ct));
}
