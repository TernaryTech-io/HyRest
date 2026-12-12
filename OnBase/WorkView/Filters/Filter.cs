using HyRest.Utilities;
using System.Text.Json.Serialization;

namespace HyRest.OnBase.WorkView;

/// <summary>
/// A WorkView filter: a saved query over a class, with its display columns, entry and fixed constraints and sort order.
/// </summary>
/// <remarks>
/// The list endpoint returns filters without their details. The first use of <see cref="Class"/>,
/// <see cref="Columns"/>, <see cref="EntryConstraints"/>, <see cref="FixedConstraints"/> or
/// <see cref="SortAttributes"/> fetches them.
/// </remarks>
public class Filter : OnBaseItemTypeService<OnBaseWorkView, FilterModel>
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile bool _hydrated;
    private Class? _class;
    private IReadOnlyList<ColumnAttribute> _columns = [];
    private IReadOnlyList<EntryConstraintAttribute> _entryConstraints = [];
    private IReadOnlyList<FixedConstraintAttribute> _fixedConstraints = [];
    private IReadOnlyList<SortAttribute> _sortAttributes = [];

    internal Filter(OnBaseWorkView module, FilterModel item) : base(module, item)
    {
    }

    /// <summary>The id of the class the filter queries, or 0 when it is not known.</summary>
    public long ClassId => Attribute.ToId(Item.ClassId);

    /// <summary>The class the filter queries, or <see langword="null"/> if it is not known or the class is not visible.</summary>
    [JsonIgnore]
    public Class? Class { get { EnsureHydrated(); return _class; } }

    /// <summary>The columns the filter displays.</summary>
    public IReadOnlyList<ColumnAttribute> Columns { get { EnsureHydrated(); return _columns; } }

    /// <summary>The constraints a user fills in when running the filter.</summary>
    public IReadOnlyList<EntryConstraintAttribute> EntryConstraints { get { EnsureHydrated(); return _entryConstraints; } }

    /// <summary>The constraints the filter always applies.</summary>
    public IReadOnlyList<FixedConstraintAttribute> FixedConstraints { get { EnsureHydrated(); return _fixedConstraints; } }

    /// <summary>The sort order of the results.</summary>
    public IReadOnlyList<SortAttribute> SortAttributes { get { EnsureHydrated(); return _sortAttributes; } }

    /// <summary>Starts a run of the filter, to fill in entry constraints first.</summary>
    public FilterQuery CreateQuery() => new(Module, this);

    /// <summary>Runs the filter without entry constraint values.</summary>
    /// <param name="maxResults">The most objects to return; the filter's own limit takes precedence.</param>
    /// <param name="token">Cancels the request.</param>
    public Task<ObjectQueryResult> ExecuteAsync(int? maxResults = null, CancellationToken token = default)
    {
        var query = CreateQuery();
        if (maxResults is { } max)
            query.Take(max);
        return query.ExecuteAsync(token);
    }

    /// <inheritdoc cref="ExecuteAsync"/>
    public ObjectQueryResult Execute(int? maxResults = null) => Sync(ct => ExecuteAsync(maxResults, ct));

    /// <summary>Reads a setting the user saved for the filter.</summary>
    /// <param name="settingType">The setting's name.</param>
    /// <param name="token">Cancels the request.</param>
    public Task<string?> GetUserSettingAsync(string settingType, CancellationToken token = default)
        => Module.GetUserSettingAsync(ObjectType.Filter, Item.Id, settingType, token);

    /// <summary>Saves a setting for the user on the filter.</summary>
    /// <param name="settingType">The setting's name.</param>
    /// <param name="value">The value; JSON is preferred.</param>
    /// <param name="token">Cancels the request.</param>
    public Task SetUserSettingAsync(string settingType, string? value, CancellationToken token = default)
        => Module.SetUserSettingAsync(ObjectType.Filter, Item.Id, settingType, value, token);

    private void EnsureHydrated()
    {
        if (!_hydrated)
            Sync(EnsureHydratedAsync);
    }

    /// <summary>Fetches the filter's details unless they have been fetched already.</summary>
    internal async Task EnsureHydratedAsync(CancellationToken token)
    {
        if (_hydrated)
            return;
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (_hydrated)
                return;
            var details = await Module.Service.GetFilter(Item.Id, token).ConfigureAwait(false);
            if (details is not null)
            {
                Item.ColumnAttributes = details.ColumnAttributes;
                Item.EntryConstraints = details.EntryConstraints;
                Item.FixedConstraints = details.FixedConstraints;
                Item.SortAttributes = details.SortAttributes;
                // The details do not repeat the class; keep the one the list gave.
                Item.ClassId = details.ClassId ?? Item.ClassId;
            }

            _class = ClassId == 0 ? null : await Module.GetClassAsync(ClassId, token).ConfigureAwait(false);
            var columns = new List<ColumnAttribute>();
            foreach (var c in Item.ColumnAttributes)
                columns.Add(new ColumnAttribute(this, c, await ResolveAsync(c.DataAddress, token).ConfigureAwait(false)));
            var entries = new List<EntryConstraintAttribute>();
            foreach (var c in Item.EntryConstraints)
                entries.Add(new EntryConstraintAttribute(Module, this, c, await ResolveAsync(c.DataAddress, token).ConfigureAwait(false)));
            var fixedConstraints = new List<FixedConstraintAttribute>();
            foreach (var c in Item.FixedConstraints)
                fixedConstraints.Add(new FixedConstraintAttribute(this, c, await ResolveAsync(c.DataAddress, token).ConfigureAwait(false)));
            var sorts = new List<SortAttribute>();
            foreach (var c in Item.SortAttributes)
                sorts.Add(new SortAttribute(this, c, await ResolveAsync(c.DataAddress, token).ConfigureAwait(false)));
            (_columns, _entryConstraints, _fixedConstraints, _sortAttributes) = (columns, entries, fixedConstraints, sorts);
            _hydrated = true;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<Attribute?> ResolveAsync(string? address, CancellationToken token)
    {
        if (_class is null || string.IsNullOrEmpty(address))
            return null;
        try
        {
            return (await _class.ResolveAsync(address, token).ConfigureAwait(false)).Attribute;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    internal IReadOnlyList<QueryColumn> QueryColumns
        => _columns.Select(c => new QueryColumn(c.DataAddress ?? string.Empty, c.Heading, c.Attribute)).ToList();

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
