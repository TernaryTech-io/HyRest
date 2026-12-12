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
    private readonly object _hydrateLock = new();
    private volatile bool _hydrated;
    private Class? _class;
    private IReadOnlyList<ColumnAttribute> _columns = [];
    private IReadOnlyList<EntryConstraintAttribute> _entryConstraints = [];
    private IReadOnlyList<FixedConstraintAttribute> _fixedConstraints = [];
    private IReadOnlyList<SortAttribute> _sortAttributes = [];

    internal Filter(OnBaseWorkView module, FilterModel item) : base(module, item)
    {
    }

    /// <summary>The class the filter queries, or <see langword="null"/> if OnBase does not say or the class is not visible.</summary>
    public Class? Class
    {
        get { EnsureHydrated(); return _class; }
    }

    /// <summary>The columns the filter displays.</summary>
    public IReadOnlyCollection<ColumnAttribute> Columns
    {
        get { EnsureHydrated(); return _columns; }
    }

    /// <summary>The constraints a user fills in when running the filter.</summary>
    public IReadOnlyCollection<EntryConstraintAttribute> EntryConstraints
    {
        get { EnsureHydrated(); return _entryConstraints; }
    }

    /// <summary>The constraints the filter always applies.</summary>
    public IReadOnlyCollection<FixedConstraintAttribute> FixedConstraints
    {
        get { EnsureHydrated(); return _fixedConstraints; }
    }

    /// <summary>The sort order of the results.</summary>
    public IReadOnlyCollection<SortAttribute> SortAttributes
    {
        get { EnsureHydrated(); return _sortAttributes; }
    }

    private void EnsureHydrated()
    {
        if (_hydrated)
            return;
        lock (_hydrateLock)
        {
            if (_hydrated)
                return;
            Sync(GetFilterDetailsAsync);
            _hydrated = true;
        }
    }

    private async Task GetFilterDetailsAsync(CancellationToken token)
    {
        var details = await Module.Service.GetFilter(Item.Id, token).ConfigureAwait(false);
        if (details != null)
        {
            Item.ColumnAttributes = details.ColumnAttributes;
            Item.EntryConstraints = details.EntryConstraints;
            Item.FixedConstraints = details.FixedConstraints;
            Item.SortAttributes = details.SortAttributes;
            Item.ClassId = details.ClassId;
        }

        _class = Item.ClassId is { } classId ? await Module.Classes.FindAsync(classId, token).ConfigureAwait(false) : null;
        if (_class is not { } cls)
            return;
        _columns = Item.ColumnAttributes.Select(c => new ColumnAttribute(Module, c, cls)).ToList();
        _entryConstraints = Item.EntryConstraints.Select(c => new EntryConstraintAttribute(Module, c, cls)).ToList();
        _fixedConstraints = Item.FixedConstraints.Select(c => new FixedConstraintAttribute(Module, c, cls)).ToList();
        _sortAttributes = Item.SortAttributes.Select(c => new SortAttribute(Module, c, cls)).ToList();
    }
}
