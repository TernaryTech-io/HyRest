namespace HyRest.OnBase.Administration;

/// <summary>A file type's configuration, as the Administration API edits it.</summary>
public sealed class FileTypeConfiguration : AdministrationItem<FileTypeModel>
{
    internal FileTypeConfiguration(OnBaseAdministration module, FileTypeModel model, bool detailed) : base(module, model, detailed)
    {
    }

    /// <summary>The file extension. <c>???</c> means none.</summary>
    public string? Extension => Detailed(m => m.Extension);

    /// <summary>The media type, if one is set.</summary>
    public string? MediaType => Detailed(m => m.MediaType);

    /// <summary>The display type that decides how the file is shown.</summary>
    public string? DisplayType => Detailed(m => m.DisplayType);

    /// <inheritdoc />
    private protected override Task<FileTypeModel?> FetchAsync(CancellationToken token)
        => Service.GetFileType(Item.Id, token);

    /// <summary>Replaces the configuration: <paramref name="change"/> edits a copy, which is then sent to OnBase whole.</summary>
    /// <param name="change">Edits the configuration.</param>
    /// <param name="token">Cancels the request.</param>
    public Task UpdateAsync(Action<FileTypeModel> change, CancellationToken token = default)
        => UpdateWithAsync(change, (m, hash, ct) => Service.UpdateFileType(Item.Id, m, hash, ct), token);

    /// <inheritdoc cref="UpdateAsync"/>
    public void Update(Action<FileTypeModel> change) => Sync(ct => UpdateAsync(change, ct));

    /// <summary>Changes settings with JSON Patch commands, such as <c>PatchCommand.Replace("/mediaType", "application/pdf")</c>.</summary>
    /// <param name="commands">The changes.</param>
    /// <param name="token">Cancels the request.</param>
    public Task PatchAsync(IEnumerable<PatchCommand> commands, CancellationToken token = default)
        => PatchWithAsync(commands, (c, ct) => Service.PatchFileType(Item.Id, c, ct), token);

    /// <inheritdoc cref="PatchAsync(IEnumerable{PatchCommand}, CancellationToken)"/>
    public Task PatchAsync(params PatchCommand[] commands) => PatchAsync(commands, CancellationToken.None);

    /// <summary>Deletes the file type, and removes it from <see cref="OnBaseAdministration.FileTypes"/>.</summary>
    /// <param name="token">Cancels the request.</param>
    /// <returns><see langword="false"/> if OnBase had no such file type.</returns>
    public async Task<bool> DeleteAsync(CancellationToken token = default)
    {
        var deleted = await Service.DeleteFileType(Item.Id, token).ConfigureAwait(false);
        Module.FileTypes.Remove(this);
        return deleted;
    }

    /// <inheritdoc cref="DeleteAsync"/>
    public bool Delete() => Sync(DeleteAsync);
}

/// <summary>The file type configurations, fetched on first use.</summary>
public sealed class FileTypeConfigurations : AdministrationCollection<FileTypeConfiguration, FileTypeModel>
{
    internal FileTypeConfigurations(OnBaseAdministration module) : base(module)
    {
    }

    /// <inheritdoc />
    private protected override async Task<IEnumerable<FileTypeModel>?> ListAsync(CancellationToken token)
        => (await Service.GetFileTypes(token).ConfigureAwait(false))?.Items;

    /// <inheritdoc />
    private protected override Task<FileTypeModel?> GetAsync(string id, CancellationToken token)
        => Service.GetFileType(id, token);

    /// <inheritdoc />
    private protected override FileTypeConfiguration Wrap(FileTypeModel model, bool detailed) => new(Module, model, detailed);

    internal void Remove(FileTypeConfiguration item) => Removed(item);

    /// <summary>The display types a file type can use.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<DisplayTypeModel>> GetDisplayTypesAsync(CancellationToken token = default)
        => (await Service.GetDisplayTypes(token).ConfigureAwait(false))?.Items.ToList() ?? [];

    /// <summary>Creates a file type.</summary>
    /// <param name="name">The file type name.</param>
    /// <param name="displayType">The display type, one of <see cref="GetDisplayTypesAsync"/>.</param>
    /// <param name="extension">The file extension, or <see langword="null"/> for none.</param>
    /// <param name="configure">Sets other options.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The new file type.</returns>
    public async Task<FileTypeConfiguration> CreateAsync(string name, string displayType, string? extension = null,
        Action<FileTypeModel>? configure = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentException.ThrowIfNullOrEmpty(displayType);
        var model = new FileTypeModel { Name = name, DisplayType = displayType };
        if (extension is not null)
            model.Extension = extension;
        configure?.Invoke(model);
        return Created(await Service.CreateFileType(model, token).ConfigureAwait(false));
    }
}
