namespace HyRest.OnBase.Administration;

/// <summary>A document type group's configuration, as the Administration API edits it.</summary>
public sealed class DocumentTypeGroupConfiguration : AdministrationItem<DocumentTypeGroupModel>
{
    internal DocumentTypeGroupConfiguration(OnBaseAdministration module, DocumentTypeGroupModel model, bool detailed) : base(module, model, detailed)
    {
    }

    /// <summary>Where the group's documents come from, which decides how they are retrieved.</summary>
    public DocumentTypeGroupDocumentSource DocumentSource => Detailed(m => m.DocumentSource);

    /// <summary>Whether Medical Records Management uses the group.</summary>
    public bool UsedInMedicalRecords => Detailed(m => m.UsedInMedicalRecords);

    /// <inheritdoc />
    private protected override Task<DocumentTypeGroupModel?> FetchAsync(CancellationToken token)
        => Service.GetDocumentTypeGroup(Item.Id, token);

    /// <summary>Replaces the configuration: <paramref name="change"/> edits a copy, which is then sent to OnBase whole.</summary>
    /// <param name="change">Edits the configuration.</param>
    /// <param name="token">Cancels the request.</param>
    public Task UpdateAsync(Action<DocumentTypeGroupModel> change, CancellationToken token = default)
        => UpdateWithAsync(change, (m, hash, ct) => Service.UpdateDocumentTypeGroup(Item.Id, m, hash, ct), token);

    /// <inheritdoc cref="UpdateAsync"/>
    public void Update(Action<DocumentTypeGroupModel> change) => Sync(ct => UpdateAsync(change, ct));

    /// <summary>Changes settings with JSON Patch commands, such as <c>PatchCommand.Replace("/name", "Invoices")</c>.</summary>
    /// <param name="commands">The changes.</param>
    /// <param name="token">Cancels the request.</param>
    public Task PatchAsync(IEnumerable<PatchCommand> commands, CancellationToken token = default)
        => PatchWithAsync(commands, (c, ct) => Service.PatchDocumentTypeGroup(Item.Id, c, ct), token);

    /// <inheritdoc cref="PatchAsync(IEnumerable{PatchCommand}, CancellationToken)"/>
    public Task PatchAsync(params PatchCommand[] commands) => PatchAsync(commands, CancellationToken.None);

    /// <summary>The user groups that can use the document type group.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<UserGroup>> GetUserGroupsAsync(CancellationToken token = default)
    {
        var rights = await Service.GetDocumentTypeGroupRights(documentTypeGroupId: Item.Id, token: token).ConfigureAwait(false);
        return await Module.UserGroups.WithIdsAsync(rights?.Items.Select(a => a.UserGroupId) ?? [], token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="GetUserGroupsAsync"/>
    public IReadOnlyList<UserGroup> GetUserGroups() => Sync(GetUserGroupsAsync);

    /// <summary>Makes <paramref name="userGroups"/> the only user groups that can use the document type group.</summary>
    /// <param name="userGroups">The user groups.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task SetUserGroupsAsync(IEnumerable<UserGroup> userGroups, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(userGroups);
        var body = userGroups.Select(g => new UserGroupDocumentTypeGroupAssignment { UserGroupId = g.ItemId, DocumentTypeGroupId = Item.Id });
        if (await Service.SetDocumentTypeGroupRights(Item.Id, body, token).ConfigureAwait(false) is null)
            throw Gone();
    }

    /// <inheritdoc cref="SetUserGroupsAsync"/>
    public void SetUserGroups(IEnumerable<UserGroup> userGroups) => Sync(ct => SetUserGroupsAsync(userGroups, ct));
}

/// <summary>The document type group configurations, fetched on first use.</summary>
public sealed class DocumentTypeGroupConfigurations : AdministrationCollection<DocumentTypeGroupConfiguration, DocumentTypeGroupModel>
{
    internal DocumentTypeGroupConfigurations(OnBaseAdministration module) : base(module)
    {
    }

    /// <inheritdoc />
    private protected override async Task<IEnumerable<DocumentTypeGroupModel>?> ListAsync(CancellationToken token)
        => (await Service.GetDocumentTypeGroups(token).ConfigureAwait(false))?.Items;

    /// <inheritdoc />
    private protected override Task<DocumentTypeGroupModel?> GetAsync(string id, CancellationToken token)
        => Service.GetDocumentTypeGroup(id, token);

    /// <inheritdoc />
    private protected override DocumentTypeGroupConfiguration Wrap(DocumentTypeGroupModel model, bool detailed) => new(Module, model, detailed);

    /// <summary>Creates a document type group.</summary>
    /// <param name="name">The group name.</param>
    /// <param name="userGroups">The user groups that can use it.</param>
    /// <param name="configure">Sets other options.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The new document type group.</returns>
    public async Task<DocumentTypeGroupConfiguration> CreateAsync(string name, IEnumerable<UserGroup>? userGroups = null,
        Action<DocumentTypeGroupPOST>? configure = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        var model = new DocumentTypeGroupPOST { Name = name, UserGroupIds = userGroups?.Select(g => checked((int)g.Id)).ToList() };
        configure?.Invoke(model);
        return Created(await Service.CreateDocumentTypeGroup(model, token).ConfigureAwait(false));
    }
}
