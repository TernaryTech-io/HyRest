using System.Text.Json;
using System.Text.Json.Serialization;
using HyRest.OnBase.ApiServices;
using HyRest.Utilities;

namespace HyRest.OnBase.Administration;

/// <summary>
/// An item configured through the Administration API: a user, a user group, a document type and so on.
/// </summary>
/// <remarks>
/// <para>Items listed by a collection hold only their id and name. The first read of any other property fetches the
/// full configuration; <see cref="OnBaseItemTypeCollectionService{TModule,TItem}.FindAsync"/> returns items that already
/// have it.</para>
/// <para>Changes are made on a copy of the configuration and sent to OnBase in one request. The item takes OnBase's
/// answer only when the request succeeds, so a refused change leaves it as it was.</para>
/// </remarks>
/// <typeparam name="TModel">The API model behind the item.</typeparam>
public abstract class AdministrationItem<TModel> : OnBaseItemTypeService<OnBaseAdministration, TModel>
    where TModel : HylandBase, IOnBaseItemType
{
    private bool _detailed;

    private protected AdministrationItem(OnBaseAdministration module, TModel model, bool detailed) : base(module, model)
    {
        _detailed = detailed;
    }

    private protected OnBaseAdministrationService Service => Module.Service;

    /// <summary>The id as OnBase sends it.</summary>
    [JsonIgnore]
    public string ItemId => Item.Id ?? "";

    /// <summary>Whether the full configuration has been fetched, rather than only the id and name.</summary>
    [JsonIgnore]
    public bool IsDetailed => _detailed;

    /// <summary>
    /// The full configuration, as OnBase last returned it. Treat it as read-only: change the item with its
    /// <c>UpdateAsync</c> method, which sends the change to OnBase.
    /// </summary>
    [JsonIgnore]
    public TModel Model => Detailed(m => m);

    /// <summary>
    /// The <c>X-Custom-Content-Hash</c> OnBase returned with the configuration. Updates send it back, so OnBase can
    /// refuse a change to an item that someone else changed in the meantime.
    /// </summary>
    [JsonIgnore]
    public string? ContentHash => IOnBaseAdministrationService.ContentHash(Item);

    /// <summary>Fetches the item's full configuration again.</summary>
    /// <param name="token">Cancels the request.</param>
    /// <exception cref="InvalidOperationException">OnBase no longer has the item.</exception>
    public async Task ReloadAsync(CancellationToken token = default)
    {
        var model = await FetchAsync(token).ConfigureAwait(false) ?? throw Gone();
        Accept(model);
    }

    /// <inheritdoc cref="ReloadAsync"/>
    public void Reload() => Sync(ReloadAsync);

    /// <summary>Fetches the item's full configuration.</summary>
    private protected abstract Task<TModel?> FetchAsync(CancellationToken token);

    /// <summary>Reads from the full configuration, fetching it first if this item came from a list.</summary>
    private protected T Detailed<T>(Func<TModel, T> read)
    {
        if (!_detailed)
            Sync(ReloadAsync);
        return read(Item);
    }

    /// <summary>Makes <paramref name="model"/> the item's configuration.</summary>
    private protected void Accept(TModel model)
    {
        ReplaceModel(model);
        _detailed = true;
    }

    /// <summary>
    /// Applies <paramref name="change"/> to a copy of the full configuration, sends it with
    /// <paramref name="put"/> and the content hash, and takes OnBase's answer.
    /// </summary>
    private protected async Task UpdateWithAsync(Action<TModel> change, Func<TModel, string?, CancellationToken, Task<TModel?>> put, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (!_detailed)
            await ReloadAsync(token).ConfigureAwait(false);
        var hash = ContentHash;
        var copy = Copy(Item);
        change(copy);
        var result = await put(copy, hash, token).ConfigureAwait(false) ?? throw Gone();
        Accept(result);
    }

    /// <summary>Sends JSON Patch commands with <paramref name="patch"/> and takes OnBase's answer.</summary>
    private protected async Task PatchWithAsync(IEnumerable<PatchCommand> commands, Func<IReadOnlyList<PatchCommand>, CancellationToken, Task<TModel?>> patch, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(commands);
        var list = commands.ToList();
        if (list.Count == 0)
            return;
        var result = await patch(list, token).ConfigureAwait(false) ?? throw Gone();
        Accept(result);
    }

    /// <summary>The error for an item OnBase no longer has.</summary>
    private protected InvalidOperationException Gone()
        => new($"OnBase has no {GetType().Name} with id {Item.Id}, or the user cannot see it.");

    /// <summary>A deep copy of an API model, made through its JSON form.</summary>
    internal static T Copy<T>(T model) where T : class
        => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(model, JsonUtility.ApiOptions), JsonUtility.ApiOptions)
           ?? throw new InvalidOperationException($"Could not copy the {typeof(T).Name}.");
}
