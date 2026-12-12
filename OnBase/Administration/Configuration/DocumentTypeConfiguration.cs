namespace HyRest.OnBase.Administration;

/// <summary>A document type's configuration, as the Administration API edits it.</summary>
/// <remarks>To store or retrieve documents of this type, use the Document Management API's document types instead.</remarks>
public sealed class DocumentTypeConfiguration : AdministrationItem<DocumentTypeModel>
{
    internal DocumentTypeConfiguration(OnBaseAdministration module, DocumentTypeModel model, bool detailed) : base(module, model, detailed)
    {
    }

    /// <summary>The id of the document type group the document type is in.</summary>
    public string? DocumentTypeGroupId => Detailed(m => m.DocumentTypeGroupId);

    /// <summary>The id of the disk group new documents are stored in.</summary>
    public long DefaultDiskGroupId => Detailed(m => m.DefaultDiskGroupId);

    /// <summary>The id of the file type new documents get by default.</summary>
    public long DefaultFileFormatId => Detailed(m => m.DefaultFileFormatId);

    /// <summary>The auto-name string that builds a document's name from its keywords.</summary>
    public string? AutoNameString => Detailed(m => m.AutoNameString);

    /// <inheritdoc />
    private protected override Task<DocumentTypeModel?> FetchAsync(CancellationToken token)
        => Service.GetDocumentType(Item.Id, token);

    /// <summary>Replaces the configuration: <paramref name="change"/> edits a copy, which is then sent to OnBase whole.</summary>
    /// <param name="change">Edits the configuration.</param>
    /// <param name="token">Cancels the request.</param>
    /// <remarks>To change a few settings without sending the rest, <see cref="PatchAsync(IEnumerable{PatchCommand}, CancellationToken)"/> is lighter.</remarks>
    public Task UpdateAsync(Action<DocumentTypeModel> change, CancellationToken token = default)
        => UpdateWithAsync(change, (m, hash, ct) => Service.UpdateDocumentType(Item.Id, m, hash, ct), token);

    /// <inheritdoc cref="UpdateAsync"/>
    public void Update(Action<DocumentTypeModel> change) => Sync(ct => UpdateAsync(change, ct));

    /// <summary>Changes settings with JSON Patch commands, such as <c>PatchCommand.Replace("/autoNameString", "%N")</c>.</summary>
    /// <param name="commands">The changes.</param>
    /// <param name="token">Cancels the request.</param>
    public Task PatchAsync(IEnumerable<PatchCommand> commands, CancellationToken token = default)
        => PatchWithAsync(commands, (c, ct) => Service.PatchDocumentType(Item.Id, c, ct), token);

    /// <inheritdoc cref="PatchAsync(IEnumerable{PatchCommand}, CancellationToken)"/>
    public Task PatchAsync(params PatchCommand[] commands) => PatchAsync(commands, CancellationToken.None);

    /// <summary>The keyword types on the document type, with their settings such as required or read-only.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<DocumentTypeKeywordTypeAssignment>> GetKeywordTypesAsync(CancellationToken token = default)
        => (await Service.GetDocumentTypeKeywordTypes(Item.Id, token).ConfigureAwait(false))?.Items.ToList() ?? [];

    /// <inheritdoc cref="GetKeywordTypesAsync"/>
    public IReadOnlyList<DocumentTypeKeywordTypeAssignment> GetKeywordTypes() => Sync(GetKeywordTypesAsync);

    /// <summary>Replaces the keyword types on the document type.</summary>
    /// <param name="keywordTypes">The keyword types and their settings. Each one's document type id is set to this document type.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The keyword types as OnBase saved them.</returns>
    public async Task<IReadOnlyList<DocumentTypeKeywordTypeAssignment>> SetKeywordTypesAsync(IEnumerable<DocumentTypeKeywordTypeAssignment> keywordTypes, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(keywordTypes);
        var body = keywordTypes.ToList();
        foreach (var assignment in body)
            assignment.DocumentTypeId = Item.Id;
        var saved = await Service.SetDocumentTypeKeywordTypes(Item.Id, body, token).ConfigureAwait(false) ?? throw Gone();
        return saved.Items.ToList();
    }

    /// <summary>The keyword type groups on the document type.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<KeywordTypeGroupConfiguration>> GetKeywordTypeGroupsAsync(CancellationToken token = default)
    {
        var assignments = await Service.GetKeywordTypeGroupAssignments(documentTypeId: Item.Id, token: token).ConfigureAwait(false);
        return await Module.KeywordTypeGroups.WithIdsAsync(assignments?.Items.Select(a => a.KeywordTypeGroupId) ?? [], token).ConfigureAwait(false);
    }

    /// <summary>The user groups that can use the document type.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<UserGroup>> GetUserGroupsAsync(CancellationToken token = default)
    {
        var rights = await Service.GetDocumentTypeRights(documentTypeId: Item.Id, token: token).ConfigureAwait(false);
        return await Module.UserGroups.WithIdsAsync(rights?.Items.Select(a => a.UserGroupId) ?? [], token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="GetUserGroupsAsync"/>
    public IReadOnlyList<UserGroup> GetUserGroups() => Sync(GetUserGroupsAsync);

    /// <summary>Makes <paramref name="userGroups"/> the only user groups that can use the document type.</summary>
    /// <param name="userGroups">The user groups.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task SetUserGroupsAsync(IEnumerable<UserGroup> userGroups, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(userGroups);
        var body = userGroups.Select(g => new UserGroupDocumentTypeAssignment { UserGroupId = g.ItemId, DocumentTypeId = Item.Id }).ToList();
        if (await Service.SetDocumentTypeRights(body, documentTypeId: Item.Id, token: token).ConfigureAwait(false) is null)
            throw Gone();
    }

    /// <inheritdoc cref="SetUserGroupsAsync"/>
    public void SetUserGroups(IEnumerable<UserGroup> userGroups) => Sync(ct => SetUserGroupsAsync(userGroups, ct));
}

/// <summary>The document type configurations, fetched on first use.</summary>
public sealed class DocumentTypeConfigurations : AdministrationCollection<DocumentTypeConfiguration, DocumentTypeModel>
{
    internal DocumentTypeConfigurations(OnBaseAdministration module) : base(module)
    {
    }

    /// <inheritdoc />
    private protected override async Task<IEnumerable<DocumentTypeModel>?> ListAsync(CancellationToken token)
        => (await Service.GetDocumentTypes(token).ConfigureAwait(false))?.Items;

    /// <inheritdoc />
    private protected override Task<DocumentTypeModel?> GetAsync(string id, CancellationToken token)
        => Service.GetDocumentType(id, token);

    /// <inheritdoc />
    private protected override DocumentTypeConfiguration Wrap(DocumentTypeModel model, bool detailed) => new(Module, model, detailed);

    /// <summary>Creates a document type.</summary>
    /// <param name="name">The document type name.</param>
    /// <param name="group">The document type group it belongs to.</param>
    /// <param name="defaultDiskGroup">The disk group new documents are stored in.</param>
    /// <param name="defaultFileType">The file type new documents get by default.</param>
    /// <param name="userGroups">The user groups that can use it.</param>
    /// <param name="configure">Sets other options.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The new document type.</returns>
    public async Task<DocumentTypeConfiguration> CreateAsync(string name, DocumentTypeGroupConfiguration group, DiskGroup defaultDiskGroup,
        FileTypeConfiguration defaultFileType, IEnumerable<UserGroup>? userGroups = null, Action<DocumentTypePOST>? configure = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(defaultDiskGroup);
        ArgumentNullException.ThrowIfNull(defaultFileType);
        var model = new DocumentTypePOST
        {
            Name = name,
            DocumentTypeGroupId = group.ItemId,
            DefaultDiskGroupId = defaultDiskGroup.Id,
            DefaultFileFormatId = defaultFileType.Id,
            UserGroupIds = userGroups?.Select(g => checked((int)g.Id)).ToList() ?? []
        };
        configure?.Invoke(model);
        return Created(await Service.CreateDocumentType(model, token).ConfigureAwait(false));
    }
}
