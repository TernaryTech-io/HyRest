using HyRest.OnBase.ApiServices;

namespace HyRest.OnBase.Administration;

/// <summary>
/// The items of one kind in the Administration API, fetched on first use and looked up by id or name.
/// </summary>
/// <remarks>
/// The list holds ids and names only. <see cref="OnBaseItemTypeCollectionService{TModule,TItem}.FindAsync"/> also
/// fetches the full configuration of the item it returns. Call
/// <see cref="OnBaseItemTypeCollectionService{TModule,TItem}.Reset"/> to see items created elsewhere.
/// </remarks>
/// <typeparam name="TItem">The item type.</typeparam>
/// <typeparam name="TModel">The API model behind each item.</typeparam>
public abstract class AdministrationCollection<TItem, TModel> : OnBaseItemTypeCollectionService<OnBaseAdministration, TItem>
    where TItem : AdministrationItem<TModel>
    where TModel : HylandBase, IOnBaseItemType
{
    private protected AdministrationCollection(OnBaseAdministration module) : base(module)
    {
    }

    private protected OnBaseAdministrationService Service => Module.Service;

    /// <summary>Fetches the identifiers of every item.</summary>
    private protected abstract Task<IEnumerable<TModel>?> ListAsync(CancellationToken token);

    /// <summary>Fetches one item's full configuration.</summary>
    private protected abstract Task<TModel?> GetAsync(string id, CancellationToken token);

    /// <summary>Wraps a model.</summary>
    /// <param name="model">The model.</param>
    /// <param name="detailed">Whether the model is the full configuration, rather than identifiers from a list.</param>
    private protected abstract TItem Wrap(TModel model, bool detailed);

    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        foreach (var model in await ListAsync(token).ConfigureAwait(false) ?? [])
            AddOrUpdate(Wrap(model, false));
    }

    /// <inheritdoc />
    protected override async Task<TItem?> GetOne(string id, CancellationToken token = default)
        => await GetAsync(id, token).ConfigureAwait(false) is { } model ? Wrap(model, true) : null;

    /// <summary>Wraps the model OnBase returned for a new item and adds it to the collection.</summary>
    private protected TItem Created(TModel? model)
    {
        if (model is null)
            throw new InvalidOperationException($"OnBase did not return the new {typeof(TItem).Name}.");
        var item = Wrap(model, true);
        AddOrUpdate(item);
        return item;
    }

    /// <summary>Removes a deleted item from the collection.</summary>
    private protected void Removed(TItem item)
    {
        lock (SyncRoot)
            _items.RemoveAll(i => i.Id == item.Id);
    }

    /// <summary>The items whose ids are in <paramref name="ids"/>, in the collection's order.</summary>
    internal async Task<IReadOnlyList<TItem>> WithIdsAsync(IEnumerable<string?> ids, CancellationToken token)
    {
        var wanted = ids.Where(i => !string.IsNullOrEmpty(i)).ToHashSet(StringComparer.Ordinal);
        var items = await ToListAsync(token).ConfigureAwait(false);
        return items.Where(i => wanted.Contains(i.ItemId)).ToList();
    }
}
