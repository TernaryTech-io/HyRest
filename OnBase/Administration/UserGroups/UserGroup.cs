using HyRest.OnBase.ApiServices;

namespace HyRest.OnBase.Administration;

/// <summary>An OnBase user group, as the Administration API configures it: its members, rights and security.</summary>
public sealed class UserGroup : AdministrationItem<UserGroupModel>
{
    internal UserGroup(OnBaseAdministration module, UserGroupModel model, bool detailed) : base(module, model, detailed)
    {
    }

    /// <summary>The number of the password policy that overrides the default for the group's members, if any.</summary>
    public string? PasswordPolicyNumberOverride => Detailed(m => m.PasswordPolicyNumberOverride);

    /// <inheritdoc />
    private protected override Task<UserGroupModel?> FetchAsync(CancellationToken token)
        => Service.GetUserGroup(Item.Id, token);

    /// <summary>Changes the group's settings: <paramref name="change"/> edits a copy of the configuration, which is then sent to OnBase.</summary>
    /// <param name="change">Edits the configuration.</param>
    /// <param name="token">Cancels the request.</param>
    public Task UpdateAsync(Action<UserGroupModel> change, CancellationToken token = default)
        => UpdateWithAsync(change, (m, hash, ct) => Service.UpdateUserGroup(Item.Id, m, hash, ct), token);

    /// <inheritdoc cref="UpdateAsync"/>
    public void Update(Action<UserGroupModel> change) => Sync(ct => UpdateAsync(change, ct));

    // ---- Members ----

    /// <summary>The users in the group.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<User>> GetMembersAsync(CancellationToken token = default)
    {
        var memberships = await Service.GetUserGroupMemberships(userGroupId: Item.Id, token: token).ConfigureAwait(false);
        return await Module.Users.WithIdsAsync(memberships?.Items.Select(a => a.UserId) ?? [], token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="GetMembersAsync"/>
    public IReadOnlyList<User> GetMembers() => Sync(GetMembersAsync);

    /// <summary>Makes <paramref name="users"/> the group's only members.</summary>
    /// <param name="users">The members.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task SetMembersAsync(IEnumerable<User> users, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(users);
        var body = users.Select(u => new UserGroupUserAssignmentModel { UserGroupId = Item.Id, UserId = u.ItemId }).ToList();
        if (await Service.SetUserGroupMemberships(body, userGroupId: Item.Id, token: token).ConfigureAwait(false) is null)
            throw Gone();
    }

    /// <inheritdoc cref="SetMembersAsync"/>
    public void SetMembers(IEnumerable<User> users) => Sync(ct => SetMembersAsync(users, ct));

    /// <summary>Adds <paramref name="users"/> to the group, keeping its other members.</summary>
    /// <param name="users">The users to add.</param>
    /// <param name="token">Cancels the requests.</param>
    public async Task AddMembersAsync(IEnumerable<User> users, CancellationToken token = default)
    {
        var current = await GetMembersAsync(token).ConfigureAwait(false);
        await SetMembersAsync(current.Concat(users).DistinctBy(u => u.ItemId), token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="AddMembersAsync(IEnumerable{User}, CancellationToken)"/>
    public Task AddMembersAsync(params User[] users) => AddMembersAsync(users, CancellationToken.None);

    /// <summary>Removes <paramref name="users"/> from the group, keeping its other members.</summary>
    /// <param name="users">The users to remove.</param>
    /// <param name="token">Cancels the requests.</param>
    public async Task RemoveMembersAsync(IEnumerable<User> users, CancellationToken token = default)
    {
        var leaving = users.Select(u => u.ItemId).ToHashSet(StringComparer.Ordinal);
        var current = await GetMembersAsync(token).ConfigureAwait(false);
        await SetMembersAsync(current.Where(u => !leaving.Contains(u.ItemId)), token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="RemoveMembersAsync(IEnumerable{User}, CancellationToken)"/>
    public Task RemoveMembersAsync(params User[] users) => RemoveMembersAsync(users, CancellationToken.None);

    // ---- Rights ----

    /// <summary>The group's privileges: what its members can do with documents, folders, batches and client features.</summary>
    public async Task<UserGroupPrivilegesModel> GetPrivilegesAsync(CancellationToken token = default)
        => await Service.GetPrivileges(Item.Id, token).ConfigureAwait(false) ?? throw Gone();

    /// <summary>Changes the group's privileges: reads them, applies <paramref name="change"/>, and sends them back with their content hash.</summary>
    /// <param name="change">Edits the privileges.</param>
    /// <param name="token">Cancels the requests.</param>
    /// <returns>The privileges as OnBase saved them.</returns>
    public Task<UserGroupPrivilegesModel> UpdatePrivilegesAsync(Action<UserGroupPrivilegesModel> change, CancellationToken token = default)
        => UpdateRightsAsync(Service.GetPrivileges, Service.UpdatePrivileges, change, token);

    /// <summary>The group's configuration rights: what its members can configure.</summary>
    public async Task<UserGroupConfigurationRightsModel> GetConfigurationRightsAsync(CancellationToken token = default)
        => await Service.GetConfigurationRights(Item.Id, token).ConfigureAwait(false) ?? throw Gone();

    /// <summary>Changes the group's configuration rights: reads them, applies <paramref name="change"/>, and sends them back with their content hash.</summary>
    /// <param name="change">Edits the rights.</param>
    /// <param name="token">Cancels the requests.</param>
    /// <returns>The rights as OnBase saved them.</returns>
    public Task<UserGroupConfigurationRightsModel> UpdateConfigurationRightsAsync(Action<UserGroupConfigurationRightsModel> change, CancellationToken token = default)
        => UpdateRightsAsync(Service.GetConfigurationRights, Service.UpdateConfigurationRights, change, token);

    /// <summary>The group's product rights.</summary>
    public async Task<UserGroupProductRightsModel> GetProductRightsAsync(CancellationToken token = default)
        => await Service.GetProductRights(Item.Id, token).ConfigureAwait(false) ?? throw Gone();

    /// <summary>Changes the group's product rights: reads them, applies <paramref name="change"/>, and sends them back with their content hash.</summary>
    /// <param name="change">Edits the rights.</param>
    /// <param name="token">Cancels the requests.</param>
    /// <returns>The rights as OnBase saved them.</returns>
    public Task<UserGroupProductRightsModel> UpdateProductRightsAsync(Action<UserGroupProductRightsModel> change, CancellationToken token = default)
        => UpdateRightsAsync(Service.GetProductRights, Service.UpdateProductRights, change, token);

    private async Task<T> UpdateRightsAsync<T>(Func<string, CancellationToken, Task<T?>> get, Func<string, T, string?, CancellationToken, Task<T?>> put,
        Action<T> change, CancellationToken token) where T : HylandBase
    {
        ArgumentNullException.ThrowIfNull(change);
        var current = await get(Item.Id, token).ConfigureAwait(false) ?? throw Gone();
        var hash = IOnBaseAdministrationService.ContentHash(current);
        change(current);
        return await put(Item.Id, current, hash, token).ConfigureAwait(false) ?? throw Gone();
    }

    // ---- Document types ----

    /// <summary>The document types the group can use.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<DocumentTypeConfiguration>> GetDocumentTypesAsync(CancellationToken token = default)
    {
        var rights = await Service.GetDocumentTypeRights(userGroupId: Item.Id, token: token).ConfigureAwait(false);
        return await Module.DocumentTypes.WithIdsAsync(rights?.Items.Select(a => a.DocumentTypeId) ?? [], token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="GetDocumentTypesAsync"/>
    public IReadOnlyList<DocumentTypeConfiguration> GetDocumentTypes() => Sync(GetDocumentTypesAsync);

    /// <summary>Makes <paramref name="documentTypes"/> the only document types the group can use.</summary>
    /// <param name="documentTypes">The document types.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task SetDocumentTypesAsync(IEnumerable<DocumentTypeConfiguration> documentTypes, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(documentTypes);
        var body = documentTypes.Select(d => new UserGroupDocumentTypeAssignment { UserGroupId = Item.Id, DocumentTypeId = d.ItemId }).ToList();
        if (await Service.SetDocumentTypeRights(body, userGroupId: Item.Id, token: token).ConfigureAwait(false) is null)
            throw Gone();
    }

    /// <inheritdoc cref="SetDocumentTypesAsync"/>
    public void SetDocumentTypes(IEnumerable<DocumentTypeConfiguration> documentTypes) => Sync(ct => SetDocumentTypesAsync(documentTypes, ct));

    /// <summary>The document type groups the group can use.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<DocumentTypeGroupConfiguration>> GetDocumentTypeGroupsAsync(CancellationToken token = default)
    {
        var rights = await Service.GetDocumentTypeGroupRights(userGroupId: Item.Id, token: token).ConfigureAwait(false);
        return await Module.DocumentTypeGroups.WithIdsAsync(rights?.Items.Select(a => a.DocumentTypeGroupId) ?? [], token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="GetDocumentTypeGroupsAsync"/>
    public IReadOnlyList<DocumentTypeGroupConfiguration> GetDocumentTypeGroups() => Sync(GetDocumentTypeGroupsAsync);

    /// <summary>The security keywords assigned to the group.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<UserGroupSecurityKeywordModel>> GetSecurityKeywordsAsync(CancellationToken token = default)
        => (await Service.GetUserGroupSecurityKeywords(Item.Id, token).ConfigureAwait(false))?.Items?.ToList() ?? [];
}
