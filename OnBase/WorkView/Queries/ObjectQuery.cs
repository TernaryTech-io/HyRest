using System.Collections;
using System.Globalization;

namespace HyRest.OnBase.WorkView;

/// <summary>
/// A query for the objects of a class, built without a saved filter.
/// </summary>
/// <example>
/// <code>
/// var result = await cls.CreateQuery()
///     .Where("Status", Operator.Equal, "Open")
///     .And("Amount", Operator.GreaterThan, 1000m)
///     .Select("Name", "Amount", "Customer.Name")
///     .OrderBy("Amount", SortOrder.DESC)
///     .Take(100)
///     .ExecuteAsync();
/// </code>
/// </example>
public sealed class ObjectQuery : OnBaseRestService
{
    private readonly List<PendingConstraint> _constraints = [];
    private readonly List<string> _columns = [];
    private readonly List<(string Target, SortOrder Order)> _sorts = [];
    private bool _openNext;
    private int _maxResults = 2000;
    private bool _distinct;
    private bool _truncate = true;
    private WorkViewObject? _context;

    internal ObjectQuery(OnBaseWorkView module, Class cls) : base(module) => Class = cls;

    private OnBaseWorkView WorkView => (OnBaseWorkView)Module;

    /// <summary>The class queried.</summary>
    public Class Class { get; }

    /// <summary>Adds a constraint, joined to the previous one with AND.</summary>
    /// <param name="identifier">The attribute name, id or data address; a dotted path follows relations.</param>
    /// <param name="op">How to compare.</param>
    /// <param name="value">
    /// The value: one of the attribute's type, or text. Text starting with <c>%</c> is sent as a filter macro,
    /// such as <c>%U</c> for the current user. For <see cref="Operator.In"/> and <see cref="Operator.NotIn"/>,
    /// pass a list. Ignored for <see cref="Operator.Null"/> and <see cref="Operator.NotNull"/>.
    /// </param>
    public ObjectQuery Where(string identifier, Operator op, object? value = null) => Add(identifier, op, value, Connector.And);

    /// <inheritdoc cref="Where"/>
    public ObjectQuery And(string identifier, Operator op, object? value = null) => Add(identifier, op, value, Connector.And);

    /// <summary>Adds a constraint, joined to the previous one with OR.</summary>
    /// <inheritdoc cref="Where" path="/param"/>
    public ObjectQuery Or(string identifier, Operator op, object? value = null) => Add(identifier, op, value, Connector.Or);

    /// <summary>Opens a parenthesis before the next constraint.</summary>
    public ObjectQuery OpenGroup()
    {
        _openNext = true;
        return this;
    }

    /// <summary>Closes a parenthesis after the last constraint.</summary>
    /// <exception cref="InvalidOperationException">There is no constraint to close the group after.</exception>
    public ObjectQuery CloseGroup()
    {
        if (_constraints.Count == 0)
            throw new InvalidOperationException("Add a constraint before closing a group.");
        _constraints[^1].Close = true;
        return this;
    }

    /// <summary>Chooses the columns to return. Without it, every attribute of the class is returned.</summary>
    /// <param name="identifiers">Attribute names, ids or data addresses; dotted paths follow relations.</param>
    public ObjectQuery Select(params IEnumerable<string> identifiers)
    {
        _columns.AddRange(identifiers);
        return this;
    }

    /// <summary>Sorts the results by an attribute; call it again to add further sort keys.</summary>
    public ObjectQuery OrderBy(string identifier, SortOrder order = SortOrder.ASC)
    {
        _sorts.Add((identifier, order));
        return this;
    }

    /// <summary>Returns at most <paramref name="maxResults"/> objects. Defaults to 2000.</summary>
    public ObjectQuery Take(int maxResults)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxResults, 1);
        _maxResults = maxResults;
        return this;
    }

    /// <summary>Returns only distinct rows of the chosen columns.</summary>
    public ObjectQuery Distinct()
    {
        _distinct = true;
        return this;
    }

    /// <summary>Returns text values in full; by default OnBase cuts them after 255 characters.</summary>
    public ObjectQuery WithFullText()
    {
        _truncate = false;
        return this;
    }

    /// <summary>The object that macros in the constraint values refer to.</summary>
    public ObjectQuery WithContext(WorkViewObject context)
    {
        _context = context;
        return this;
    }

    /// <summary>Runs the query.</summary>
    /// <param name="token">Cancels the request.</param>
    /// <exception cref="ArgumentException">A constraint, column or sort names an attribute the class does not have.</exception>
    /// <exception cref="FormatException">A constraint value is not valid for its attribute.</exception>
    public async Task<ObjectQueryResult> ExecuteAsync(CancellationToken token = default)
    {
        var (model, columns) = await BuildAsync(token).ConfigureAwait(false);
        var result = await WorkView.Service.QueryObjects(model, token).ConfigureAwait(false);
        return await ObjectQueryResult.CreateAsync(WorkView, Class, columns, result, token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="ExecuteAsync"/>
    public ObjectQueryResult Execute() => Sync(ExecuteAsync);

    /// <summary>The request the query sends, for logging or inspection.</summary>
    /// <param name="token">Cancels the attribute lookups.</param>
    public async Task<DynamicFilterModelV2> ToModelAsync(CancellationToken token = default)
        => (await BuildAsync(token).ConfigureAwait(false)).Model;

    private ObjectQuery Add(string identifier, Operator op, object? value, Connector join)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        _constraints.Add(new PendingConstraint(identifier, op, value, join, _openNext));
        _openNext = false;
        return this;
    }

    private async Task<(DynamicFilterModelV2 Model, IReadOnlyList<QueryColumn> Columns)> BuildAsync(CancellationToken token)
    {
        var constraints = new List<ConstraintModelV2>();
        for (int i = 0; i < _constraints.Count; i++)
        {
            var pending = _constraints[i];
            var resolved = await Class.ResolveAsync(pending.Target, token).ConfigureAwait(false);
            // A constraint's connector joins it to the next one, so the join chosen for constraint i goes on i - 1.
            if (i > 0)
                constraints[i - 1].Connector = pending.Join;
            constraints.Add(new ConstraintModelV2
            {
                DataAddress = resolved.Address,
                Operator = pending.Operator,
                Value = FormatConstraintValue(resolved.Attribute, pending.Operator, pending.Value),
                Connector = Connector.And,
                LeftParenthesis = pending.Open,
                RightParenthesis = pending.Close,
            });
        }

        var columns = new List<QueryColumn>();
        if (_columns.Count == 0)
        {
            foreach (var attribute in await Class.GetAttributesAsync(token).ConfigureAwait(false))
                columns.Add(new QueryColumn(attribute.DataAddress, null, attribute));
        }
        else
        {
            foreach (var column in _columns)
            {
                var resolved = await Class.ResolveAsync(column, token).ConfigureAwait(false);
                columns.Add(new QueryColumn(resolved.Address, null, resolved.Attribute));
            }
        }

        var sorts = new List<SortModel>();
        foreach (var (target, order) in _sorts)
            sorts.Add(new SortModel { DataAddress = (await Class.ResolveAsync(target, token).ConfigureAwait(false)).Address, SortOrder = order });

        var model = new DynamicFilterModelV2
        {
            ClassId = Class.Id.ToString(),
            Constraints = constraints.Count == 0 ? null : constraints,
            Columns = columns.Select(c => new ColumnModel { DataAddress = c.DataAddress }).ToList(),
            Sorts = sorts.Count == 0 ? null : sorts,
            BaseObject = _context is null ? null : new ObjectResultKeyModel { Key = _context.Key },
            MaxResults = _maxResults,
            ReturnDistinctResults = _distinct ? "true" : "false",
            TruncateTextFields = _truncate ? "true" : "false",
        };
        return (model, columns);
    }

    internal static string FormatConstraintValue(Attribute? attribute, Operator op, object? value)
    {
        if (op is Operator.Null or Operator.NotNull || value is null)
            return string.Empty;
        if (value is string { Length: > 0 } text && text[0] == '%')
            return text;
        if (op is Operator.In or Operator.NotIn && value is IEnumerable list and not string)
            return string.Join(",", list.Cast<object?>().Select(v => FormatOne(attribute, v)));
        return FormatOne(attribute, value);
    }

    private static string FormatOne(Attribute? attribute, object? value)
        => attribute is not null
            ? attribute.Format(value) ?? string.Empty
            : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;

    private sealed class PendingConstraint(string target, Operator op, object? value, Connector join, bool open)
    {
        public string Target { get; } = target;
        public Operator Operator { get; } = op;
        public object? Value { get; } = value;
        public Connector Join { get; } = join;
        public bool Open { get; } = open;
        public bool Close { get; set; }
    }
}
