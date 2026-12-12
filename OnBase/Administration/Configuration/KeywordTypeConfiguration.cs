using System.Globalization;

namespace HyRest.OnBase.Administration;

/// <summary>A keyword type's configuration, as the Administration API edits it.</summary>
public sealed class KeywordTypeConfiguration : AdministrationItem<KeywordTypeModel>
{
    internal KeywordTypeConfiguration(OnBaseAdministration module, KeywordTypeModel model, bool detailed) : base(module, model, detailed)
    {
    }

    /// <summary>The kind of value the keyword holds.</summary>
    public KeywordTypeDataType DataType => Detailed(m => m.DataType);

    /// <summary>For alphanumeric keyword types, the longest value allowed.</summary>
    public int MaxLength => Detailed(m => m.MaxLength);

    /// <summary>Whether values are upper case or mixed case.</summary>
    public KeywordTypeCasing Casing => Detailed(m => m.Casing);

    /// <summary>Whether values must be unique, must already exist, or are unrestricted.</summary>
    public KeywordTypeUsageRestrictions UsageRestrictions => Detailed(m => m.UsageRestrictions);

    /// <summary>Whether the keyword type offers a dataset: a list of values to pick from.</summary>
    public bool DatasetEnabled => Detailed(m => m.DatasetEnabled);

    /// <inheritdoc />
    private protected override Task<KeywordTypeModel?> FetchAsync(CancellationToken token)
        => Service.GetKeywordType(Item.Id, token);

    /// <summary>Replaces the configuration: <paramref name="change"/> edits a copy, which is then sent to OnBase whole.</summary>
    /// <param name="change">Edits the configuration.</param>
    /// <param name="token">Cancels the request.</param>
    public Task UpdateAsync(Action<KeywordTypeModel> change, CancellationToken token = default)
        => UpdateWithAsync(change, (m, hash, ct) => Service.UpdateKeywordType(Item.Id, m, hash, ct), token);

    /// <inheritdoc cref="UpdateAsync"/>
    public void Update(Action<KeywordTypeModel> change) => Sync(ct => UpdateAsync(change, ct));

    /// <summary>Changes settings with JSON Patch commands, such as <c>PatchCommand.Replace("/display/autoDisplay", true)</c>.</summary>
    /// <param name="commands">The changes.</param>
    /// <param name="token">Cancels the request.</param>
    public Task PatchAsync(IEnumerable<PatchCommand> commands, CancellationToken token = default)
        => PatchWithAsync(commands, (c, ct) => Service.PatchKeywordType(Item.Id, c, ct), token);

    /// <inheritdoc cref="PatchAsync(IEnumerable{PatchCommand}, CancellationToken)"/>
    public Task PatchAsync(params PatchCommand[] commands) => PatchAsync(commands, CancellationToken.None);

    /// <summary>The keyword type's dataset values, in order.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<string>> GetDatasetAsync(CancellationToken token = default)
    {
        var dataset = await Service.GetDataset(Item.Id, token).ConfigureAwait(false);
        return dataset?.Items
            .OrderBy(v => long.TryParse(v.KeywordSeqNum, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : long.MaxValue)
            .Select(v => v.KeywordValue ?? "")
            .ToList() ?? [];
    }

    /// <inheritdoc cref="GetDatasetAsync"/>
    public IReadOnlyList<string> GetDataset() => Sync(GetDatasetAsync);

    /// <summary>Replaces the keyword type's dataset with <paramref name="values"/>, numbered in the order given.</summary>
    /// <param name="values">The dataset values.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task SetDatasetAsync(IEnumerable<string> values, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(values);
        var body = values.Select((v, i) => new KeywordDatasetValueModel
        {
            KeywordSeqNum = (i + 1).ToString(CultureInfo.InvariantCulture),
            KeywordValue = v
        }).ToList();
        if (await Service.SetDataset(Item.Id, body, token).ConfigureAwait(false) is null)
            throw Gone();
    }

    /// <inheritdoc cref="SetDatasetAsync"/>
    public void SetDataset(IEnumerable<string> values) => Sync(ct => SetDatasetAsync(values, ct));

    /// <summary>The document types that use the keyword type.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<DocumentTypeConfiguration>> GetDocumentTypesAsync(CancellationToken token = default)
    {
        var assignments = await Service.GetKeywordTypeAssignments(keywordTypeId: Item.Id, token: token).ConfigureAwait(false);
        return await Module.DocumentTypes.WithIdsAsync(assignments?.Items.Select(a => a.DocumentTypeId) ?? [], token).ConfigureAwait(false);
    }
}

/// <summary>The keyword type configurations, fetched on first use.</summary>
public sealed class KeywordTypeConfigurations : AdministrationCollection<KeywordTypeConfiguration, KeywordTypeModel>
{
    internal KeywordTypeConfigurations(OnBaseAdministration module) : base(module)
    {
    }

    /// <inheritdoc />
    private protected override async Task<IEnumerable<KeywordTypeModel>?> ListAsync(CancellationToken token)
        => (await Service.GetKeywordTypes(token).ConfigureAwait(false))?.Items;

    /// <inheritdoc />
    private protected override Task<KeywordTypeModel?> GetAsync(string id, CancellationToken token)
        => Service.GetKeywordType(id, token);

    /// <inheritdoc />
    private protected override KeywordTypeConfiguration Wrap(KeywordTypeModel model, bool detailed) => new(Module, model, detailed);

    /// <summary>Creates a keyword type.</summary>
    /// <param name="name">The keyword type name.</param>
    /// <param name="dataType">The kind of value it holds.</param>
    /// <param name="maxLength">For alphanumeric keyword types, the longest value allowed.</param>
    /// <param name="configure">Sets other options.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The new keyword type.</returns>
    public async Task<KeywordTypeConfiguration> CreateAsync(string name, KeywordTypeDataType dataType, int maxLength = 0,
        Action<KeywordTypeModel>? configure = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        var model = new KeywordTypeModel { Name = name, DataType = dataType, MaxLength = maxLength };
        configure?.Invoke(model);
        return Created(await Service.CreateKeywordType(model, token).ConfigureAwait(false));
    }
}
