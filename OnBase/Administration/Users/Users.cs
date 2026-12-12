namespace HyRest.OnBase.Administration;

/// <summary>The OnBase users the current user can administer, fetched on first use.</summary>
public sealed class Users : AdministrationCollection<User, UserModel>
{
    internal Users(OnBaseAdministration module) : base(module)
    {
    }

    /// <inheritdoc />
    private protected override async Task<IEnumerable<UserModel>?> ListAsync(CancellationToken token)
        => (await Service.GetUsers(token: token).ConfigureAwait(false))?.Items;

    /// <inheritdoc />
    private protected override Task<UserModel?> GetAsync(string id, CancellationToken token)
        => Service.GetUser(id, token);

    /// <inheritdoc />
    private protected override User Wrap(UserModel model, bool detailed) => new(Module, model, detailed);

    /// <summary>Creates a user.</summary>
    /// <param name="name">The user name.</param>
    /// <param name="password">The initial password. It must meet the password policy.</param>
    /// <param name="userGroups">The groups the user joins.</param>
    /// <param name="configure">Sets other options on the new user, such as the real name or email address.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The new user.</returns>
    public async Task<User> CreateAsync(string name, string password, IEnumerable<UserGroup>? userGroups = null,
        Action<UserPOSTModel>? configure = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentException.ThrowIfNullOrEmpty(password);
        var model = new UserPOSTModel { Name = name, Password = password };
        foreach (var group in userGroups ?? [])
            model.UserGroupIds.Add(checked((int)group.Id));
        configure?.Invoke(model);
        return Created(await Service.CreateUser(model, token).ConfigureAwait(false));
    }

    /// <inheritdoc cref="CreateAsync"/>
    public User Create(string name, string password, IEnumerable<UserGroup>? userGroups = null, Action<UserPOSTModel>? configure = null)
        => Sync(ct => CreateAsync(name, password, userGroups, configure, ct));
}
