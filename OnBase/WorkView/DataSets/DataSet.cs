using System.Collections;

namespace HyRest.OnBase.WorkView;

/// <summary>A WorkView data set: the list of values an attribute or entry constraint offers.</summary>
public sealed class DataSet : OnBaseRestService
{
    private readonly DataSetModel _item;

    internal DataSet(OnBaseWorkView module, DataSetModel item) : base(module) => _item = item;

    private OnBaseWorkView WorkView => (OnBaseWorkView)Module;

    /// <summary>The data set id.</summary>
    public long Id => Attribute.ToId(_item.DataSetId);

    /// <summary>Whether the values are configured, or come from a filter.</summary>
    public DataSetType Type => _item.DataSetType;

    /// <summary>For a cascading data set, the id of its parent, or 0.</summary>
    public long ParentDataSetId => Attribute.ToId(_item.ParentDataSetId);

    /// <summary>For a filter-backed data set, the id of the filter, or 0.</summary>
    public long FilterId => Attribute.ToId(_item.FilterId);

    /// <summary>Gets the values.</summary>
    /// <param name="parentValue">For a cascading data set, the value chosen in the parent data set.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<DataSetValues> GetValuesAsync(string? parentValue = null, CancellationToken token = default)
    {
        if (Type == DataSetType.FilterBacked)
            return await SearchAsync(token: token).ConfigureAwait(false);
        return new DataSetValues(await WorkView.Service.GetDataSetValues(Id.ToString(), parentValue, token).ConfigureAwait(false));
    }

    /// <inheritdoc cref="GetValuesAsync"/>
    public DataSetValues GetValues(string? parentValue = null) => Sync(ct => GetValuesAsync(parentValue, ct));

    /// <summary>Searches the values of a filter-backed data set.</summary>
    /// <param name="searchTerm">Narrows the values.</param>
    /// <param name="context">The object the values are for, if the filter refers to it.</param>
    /// <param name="maxResults">The most values to return; OnBase defaults to 50.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<DataSetValues> SearchAsync(string? searchTerm = null, WorkViewObject? context = null, int? maxResults = null,
        CancellationToken token = default)
    {
        var query = new FilterDataSetModelV2 { Key = context?.Key, SearchTerm = searchTerm, MaxResults = maxResults };
        return new DataSetValues(await WorkView.Service.QueryDataSet(Id.ToString(), query, token).ConfigureAwait(false));
    }
}

/// <summary>The values of a data set.</summary>
public sealed class DataSetValues : IReadOnlyList<DataSetValue>
{
    private readonly List<DataSetValue> _items;

    internal static DataSetValues Empty { get; } = new(null);

    internal DataSetValues(DataSetValueCollectionModel? model)
    {
        _items = model?.Items?.Select(i => new DataSetValue(i.DisplayValue, i.BackingValue)).ToList() ?? [];
        HasExceededMaxResults = model?.HasExceededMaxResults ?? false;
        MaximumResultsAllowed = model?.MaximumResultsAllowed ?? 0;
    }

    /// <summary>Whether there were more values than were returned.</summary>
    public bool HasExceededMaxResults { get; }

    /// <summary>The most values OnBase returns.</summary>
    public int MaximumResultsAllowed { get; }

    /// <inheritdoc />
    public DataSetValue this[int index] => _items[index];

    /// <inheritdoc />
    public int Count => _items.Count;

    /// <inheritdoc />
    public IEnumerator<DataSetValue> GetEnumerator() => _items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>A value of a data set.</summary>
/// <param name="DisplayValue">What users see.</param>
/// <param name="BackingValue">What is stored; for a filter-backed data set, often an object id.</param>
public sealed record DataSetValue(string? DisplayValue, string? BackingValue);
