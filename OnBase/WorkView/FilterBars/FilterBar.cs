using HyRest.Utilities;
using System.Text.Json.Serialization;

namespace HyRest.OnBase.WorkView;

/// <summary>A filter bar: the list of filters an application shows its users.</summary>
public class FilterBar : OnBaseItemTypeService<OnBaseWorkView, FilterBarModel>
{
    private readonly AsyncLazyList<FilterBarItem> _items;

    internal FilterBar(OnBaseWorkView module, Application application, FilterBarModel item) : base(module, item)
    {
        Application = application;
        _items = new(async token =>
        {
            var col = await Module.Service.GetFilterBarItems(Item.Id, token).ConfigureAwait(false);
            return col?.Items.Select(i => new FilterBarItem(Module, this, i)).ToList() ?? [];
        });
    }

    /// <summary>The application the filter bar belongs to.</summary>
    [JsonIgnore]
    public Application Application { get; }

    /// <summary>The filter bar's description.</summary>
    public string? Description => Item.Description;

    /// <summary>Whether users may add their own items to the filter bar.</summary>
    public bool AllowNewItems => Item.AllowNewItems;

    /// <summary>The filter bar's items.</summary>
    [JsonIgnore]
    public IReadOnlyList<FilterBarItem> Items => Sync(GetItemsAsync);

    /// <inheritdoc cref="Items"/>
    /// <param name="token">Cancels the request.</param>
    public Task<IReadOnlyList<FilterBarItem>> GetItemsAsync(CancellationToken token = default) => _items.GetAsync(token);

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}

/// <summary>An item of a filter bar: a filter, under the name the bar shows.</summary>
public class FilterBarItem : OnBaseItemTypeService<OnBaseWorkView, FilterBarItemModel>
{
    internal FilterBarItem(OnBaseWorkView module, FilterBar filterBar, FilterBarItemModel item) : base(module, item)
    {
        FilterBar = filterBar;
    }

    /// <summary>The filter bar the item belongs to.</summary>
    [JsonIgnore]
    public FilterBar FilterBar { get; }

    /// <summary>The item's description.</summary>
    public string? Description => Item.Description;

    /// <summary>The id of the filter the item runs, or 0.</summary>
    public long FilterId => Attribute.ToId(Item.FilterId);

    /// <summary>The filter the item runs, or <see langword="null"/> if the user cannot see it.</summary>
    /// <param name="token">Cancels the request.</param>
    public Task<Filter?> GetFilterAsync(CancellationToken token = default)
        => FilterId == 0 ? Task.FromResult<Filter?>(null) : Module.GetFilterAsync(FilterId.ToString(), token);

    /// <summary>Runs the item's filter.</summary>
    /// <param name="maxResults">The most objects to return; the filter's own limit takes precedence.</param>
    /// <param name="token">Cancels the request.</param>
    /// <exception cref="InvalidOperationException">The filter does not exist or the user cannot see it.</exception>
    public async Task<ObjectQueryResult> ExecuteAsync(int? maxResults = null, CancellationToken token = default)
    {
        var filter = await GetFilterAsync(token).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Filter {FilterId} of filter bar item '{Name}' was not found.");
        return await filter.ExecuteAsync(maxResults, token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="ExecuteAsync"/>
    public ObjectQueryResult Execute(int? maxResults = null) => Sync(ct => ExecuteAsync(maxResults, ct));

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
