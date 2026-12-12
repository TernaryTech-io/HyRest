using System.Globalization;

namespace HyRest.OnBase.Administration;

/// <summary>An OnBase user, as the Administration API configures it.</summary>
/// <remarks>Properties other than <see cref="OnBaseItemTypeService{TModule,TItem}.Name"/> and
/// <see cref="IsServiceAccount"/> fetch the user's full configuration on first read.</remarks>
public sealed class User : AdministrationItem<UserModel>
{
    internal User(OnBaseAdministration module, UserModel model, bool detailed) : base(module, model, detailed)
    {
    }

    /// <summary>The user's real name.</summary>
    public string? RealName => Detailed(m => m.RealName);

    /// <summary>The user's email address.</summary>
    public string? EmailAddress => Detailed(m => m.EmailAddress);

    /// <summary>Whether the user runs services and applications rather than signing in.</summary>
    /// <remarks>User lists include this, so it never fetches the full configuration.</remarks>
    public bool IsServiceAccount => Item.IsServiceAccount;

    /// <summary>Whether the user can sign in: not deactivated.</summary>
    public bool Active => !Detailed(m => m.Deactivated);

    /// <summary>Whether the user is locked out.</summary>
    public bool Locked => Detailed(m => m.Locked);

    /// <summary>Whether the user must change their password at the next sign-in.</summary>
    public bool ForcePasswordChangeOnNextLogin => Detailed(m => m.ForcePasswordChangeOnNextLogin);

    /// <summary>Whether the user is prevented from changing their own password.</summary>
    public bool DisableChangePassword => Detailed(m => m.DisableChangePassword);

    /// <summary>Whether the user can see most user groups, whatever their membership.</summary>
    public bool UserGroupAdministrator => Detailed(m => m.UserGroupAdministrator);

    /// <summary>Whether the user signs in through an external identity provider.</summary>
    public bool ExternallyAuthenticated => Detailed(m => m.ExternallyAuthenticated);

    /// <summary>The date the account expires, or <see langword="null"/> if it does not.</summary>
    public DateTime? AccountExpires => Detailed(m => m.AccountExpires
        && DateTime.TryParse(m.AccountExpirationDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : (DateTime?)null);

    /// <summary>The user's QA trust level, used by Workflow.</summary>
    public string? QaTrustLevel => Detailed(m => m.QaTrustLevel);

    /// <inheritdoc />
    private protected override Task<UserModel?> FetchAsync(CancellationToken token)
        => Service.GetUser(Item.Id, token);

    /// <summary>Changes the user's settings: <paramref name="change"/> edits a copy of the configuration, which is then sent to OnBase.</summary>
    /// <param name="change">Edits the configuration, for example <c>u =&gt; u.EmailAddress = "..."</c>.</param>
    /// <param name="token">Cancels the request.</param>
    public Task UpdateAsync(Action<UserModel> change, CancellationToken token = default)
        => UpdateWithAsync(change, (m, hash, ct) => Service.UpdateUser(Item.Id, m, hash, ct), token);

    /// <inheritdoc cref="UpdateAsync"/>
    public void Update(Action<UserModel> change) => Sync(ct => UpdateAsync(change, ct));

    /// <summary>Sets the user's password.</summary>
    /// <param name="password">The new password. It must meet the user's password policy.</param>
    /// <param name="forceChangeOnNextLogin">Whether the user must change it again at the next sign-in.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task ChangePasswordAsync(string password, bool forceChangeOnNextLogin = false, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        var body = new UserPasswordModel { Password = password, ForcePasswordChangeOnNextLogin = forceChangeOnNextLogin };
        if (!await Service.ChangePassword(Item.Id, body, token).ConfigureAwait(false))
            throw Gone();
    }

    /// <inheritdoc cref="ChangePasswordAsync"/>
    public void ChangePassword(string password, bool forceChangeOnNextLogin = false)
        => Sync(ct => ChangePasswordAsync(password, forceChangeOnNextLogin, ct));

    /// <summary>The user groups the user belongs to.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<UserGroup>> GetUserGroupsAsync(CancellationToken token = default)
    {
        var memberships = await Service.GetUserGroupMemberships(userId: Item.Id, token: token).ConfigureAwait(false);
        return await Module.UserGroups.WithIdsAsync(memberships?.Items.Select(a => a.UserGroupId) ?? [], token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="GetUserGroupsAsync"/>
    public IReadOnlyList<UserGroup> GetUserGroups() => Sync(GetUserGroupsAsync);

    /// <summary>Makes the user a member of exactly <paramref name="groups"/>, and of no other group.</summary>
    /// <param name="groups">The user's groups.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task SetUserGroupsAsync(IEnumerable<UserGroup> groups, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(groups);
        var body = groups.Select(g => new UserGroupUserAssignmentModel { UserGroupId = g.ItemId, UserId = Item.Id }).ToList();
        if (await Service.SetUserGroupMemberships(body, userId: Item.Id, token: token).ConfigureAwait(false) is null)
            throw Gone();
    }

    /// <inheritdoc cref="SetUserGroupsAsync"/>
    public void SetUserGroups(IEnumerable<UserGroup> groups) => Sync(ct => SetUserGroupsAsync(groups, ct));

    /// <summary>Adds the user to <paramref name="groups"/>, keeping the groups it is already in.</summary>
    /// <param name="groups">The groups to join.</param>
    /// <param name="token">Cancels the requests.</param>
    public async Task AddToUserGroupsAsync(IEnumerable<UserGroup> groups, CancellationToken token = default)
    {
        var current = await GetUserGroupsAsync(token).ConfigureAwait(false);
        await SetUserGroupsAsync(current.Concat(groups).DistinctBy(g => g.ItemId), token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="AddToUserGroupsAsync(IEnumerable{UserGroup}, CancellationToken)"/>
    public Task AddToUserGroupsAsync(params UserGroup[] groups) => AddToUserGroupsAsync(groups, CancellationToken.None);

    /// <summary>Removes the user from <paramref name="groups"/>, keeping its other groups.</summary>
    /// <param name="groups">The groups to leave.</param>
    /// <param name="token">Cancels the requests.</param>
    public async Task RemoveFromUserGroupsAsync(IEnumerable<UserGroup> groups, CancellationToken token = default)
    {
        var leaving = groups.Select(g => g.ItemId).ToHashSet(StringComparer.Ordinal);
        var current = await GetUserGroupsAsync(token).ConfigureAwait(false);
        await SetUserGroupsAsync(current.Where(g => !leaving.Contains(g.ItemId)), token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="RemoveFromUserGroupsAsync(IEnumerable{UserGroup}, CancellationToken)"/>
    public Task RemoveFromUserGroupsAsync(params UserGroup[] groups) => RemoveFromUserGroupsAsync(groups, CancellationToken.None);

    /// <summary>The security keywords assigned directly to the user.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<UserSecurityKeywordModel>> GetSecurityKeywordsAsync(CancellationToken token = default)
        => (await Service.GetUserSecurityKeywords(Item.Id, token).ConfigureAwait(false))?.Items?.ToList() ?? [];
}
