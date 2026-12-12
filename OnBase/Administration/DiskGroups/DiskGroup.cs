namespace HyRest.OnBase.Administration;

/// <summary>An OnBase disk group: where documents are stored. The API reports only its id and name.</summary>
public sealed class DiskGroup : AdministrationItem<DiskGroupModel>
{
    internal DiskGroup(OnBaseAdministration module, DiskGroupModel model) : base(module, model, true)
    {
    }

    /// <inheritdoc />
    private protected override async Task<DiskGroupModel?> FetchAsync(CancellationToken token)
        => (await Service.GetDiskGroups(ids: [Item.Id], token: token).ConfigureAwait(false))?.Items.FirstOrDefault();
}

/// <summary>The OnBase disk groups, fetched on first use.</summary>
public sealed class DiskGroups : AdministrationCollection<DiskGroup, DiskGroupModel>
{
    internal DiskGroups(OnBaseAdministration module) : base(module)
    {
    }

    /// <inheritdoc />
    private protected override async Task<IEnumerable<DiskGroupModel>?> ListAsync(CancellationToken token)
        => (await Service.GetDiskGroups(token: token).ConfigureAwait(false))?.Items;

    /// <inheritdoc />
    private protected override async Task<DiskGroupModel?> GetAsync(string id, CancellationToken token)
        => (await Service.GetDiskGroups(ids: [id], token: token).ConfigureAwait(false))?.Items.FirstOrDefault();

    /// <inheritdoc />
    private protected override DiskGroup Wrap(DiskGroupModel model, bool detailed) => new(Module, model);
}
