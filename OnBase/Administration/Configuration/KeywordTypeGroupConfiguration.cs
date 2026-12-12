using System.Globalization;

namespace HyRest.OnBase.Administration;

/// <summary>A keyword type group's configuration, as the Administration API edits it.</summary>
public sealed class KeywordTypeGroupConfiguration : AdministrationItem<KeywordTypeGroupModel>
{
    internal KeywordTypeGroupConfiguration(OnBaseAdministration module, KeywordTypeGroupModel model, bool detailed) : base(module, model, detailed)
    {
    }

    /// <summary>Whether a document can have several instances of the group.</summary>
    public bool MultiInstance => Detailed(m => m.MultiInstanceKeywordTypeGroup);

    /// <summary>Whether the group's table stores empty values.</summary>
    public bool NullAllowed => Detailed(m => m.NullAllowed);

    /// <summary>Whether the group's table stores the document date.</summary>
    public bool DateStored => Detailed(m => m.DateStored);

    /// <inheritdoc />
    private protected override Task<KeywordTypeGroupModel?> FetchAsync(CancellationToken token)
        => Service.GetKeywordTypeGroup(Item.Id, token);

    /// <summary>Replaces the configuration: <paramref name="change"/> edits a copy, which is then sent to OnBase whole.</summary>
    /// <param name="change">Edits the configuration.</param>
    /// <param name="token">Cancels the request.</param>
    public Task UpdateAsync(Action<KeywordTypeGroupModel> change, CancellationToken token = default)
        => UpdateWithAsync(change, (m, hash, ct) => Service.UpdateKeywordTypeGroup(Item.Id, m, hash, ct), token);

    /// <inheritdoc cref="UpdateAsync"/>
    public void Update(Action<KeywordTypeGroupModel> change) => Sync(ct => UpdateAsync(change, ct));

    /// <summary>The keyword types in the group, in sequence order.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<KeywordTypeConfiguration>> GetKeywordTypesAsync(CancellationToken token = default)
    {
        var members = await Service.GetKeywordTypeGroupMembers(keywordTypeGroupId: Item.Id, token: token).ConfigureAwait(false);
        var ordered = members?.Items
            .OrderBy(m => long.TryParse(m.SequenceNum, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : long.MaxValue)
            .Select(m => m.KeywordTypeId)
            .ToList() ?? [];
        var found = await Module.KeywordTypes.WithIdsAsync(ordered, token).ConfigureAwait(false);
        return found.OrderBy(k => ordered.IndexOf(k.ItemId)).ToList();
    }

    /// <inheritdoc cref="GetKeywordTypesAsync"/>
    public IReadOnlyList<KeywordTypeConfiguration> GetKeywordTypes() => Sync(GetKeywordTypesAsync);

    /// <summary>Puts <paramref name="keywordTypes"/> in the group, in the order given.</summary>
    /// <param name="keywordTypes">The keyword types.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task SetKeywordTypesAsync(IEnumerable<KeywordTypeConfiguration> keywordTypes, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(keywordTypes);
        if (await Service.SetKeywordTypeGroupMembers(Item.Id, KeywordTypeGroupConfigurations.Sequence(keywordTypes, Item.Id), token).ConfigureAwait(false) is null)
            throw Gone();
    }

    /// <inheritdoc cref="SetKeywordTypesAsync"/>
    public void SetKeywordTypes(IEnumerable<KeywordTypeConfiguration> keywordTypes) => Sync(ct => SetKeywordTypesAsync(keywordTypes, ct));
}

/// <summary>The keyword type group configurations, fetched on first use.</summary>
public sealed class KeywordTypeGroupConfigurations : AdministrationCollection<KeywordTypeGroupConfiguration, KeywordTypeGroupModel>
{
    internal KeywordTypeGroupConfigurations(OnBaseAdministration module) : base(module)
    {
    }

    /// <inheritdoc />
    private protected override async Task<IEnumerable<KeywordTypeGroupModel>?> ListAsync(CancellationToken token)
        => (await Service.GetKeywordTypeGroups(token).ConfigureAwait(false))?.Items;

    /// <inheritdoc />
    private protected override Task<KeywordTypeGroupModel?> GetAsync(string id, CancellationToken token)
        => Service.GetKeywordTypeGroup(id, token);

    /// <inheritdoc />
    private protected override KeywordTypeGroupConfiguration Wrap(KeywordTypeGroupModel model, bool detailed) => new(Module, model, detailed);

    /// <summary>Creates a keyword type group.</summary>
    /// <param name="name">The group name.</param>
    /// <param name="keywordTypes">The keyword types in the group, in order.</param>
    /// <param name="configure">Sets other options, such as whether it is multi-instance.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The new keyword type group.</returns>
    public async Task<KeywordTypeGroupConfiguration> CreateAsync(string name, IEnumerable<KeywordTypeConfiguration> keywordTypes,
        Action<KeywordTypeGroupPOST>? configure = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(keywordTypes);
        var model = new KeywordTypeGroupPOST { Name = name, KeywordTypeAssignments = Sequence(keywordTypes, null) };
        configure?.Invoke(model);
        return Created(await Service.CreateKeywordTypeGroup(model, token).ConfigureAwait(false));
    }

    internal static List<KeywordTypeKeywordTypeGroupAssignment> Sequence(IEnumerable<KeywordTypeConfiguration> keywordTypes, string? groupId)
        => keywordTypes.Select((k, i) => new KeywordTypeKeywordTypeGroupAssignment
        {
            KeywordTypeGroupId = groupId,
            KeywordTypeId = k.ItemId,
            SequenceNum = (i + 1).ToString(CultureInfo.InvariantCulture)
        }).ToList();
}
