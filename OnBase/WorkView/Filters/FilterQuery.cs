namespace HyRest.OnBase.WorkView;

/// <summary>A run of a saved filter, with values for its entry constraints.</summary>
/// <example>
/// <code>
/// var result = await filter.CreateQuery()
///     .WithValue("Customer Number", 1042)
///     .Take(50)
///     .ExecuteAsync();
/// </code>
/// </example>
public sealed class FilterQuery : OnBaseRestService
{
    private readonly List<(Func<CancellationToken, Task<EntryConstraintAttribute>> Constraint, Operator? Operator, object? Value)> _values = [];
    private int? _maxResults;
    private bool _truncate = true;
    private WorkViewObject? _context;

    internal FilterQuery(OnBaseWorkView module, Filter filter) : base(module) => Filter = filter;

    private OnBaseWorkView WorkView => (OnBaseWorkView)Module;

    /// <summary>The filter to run.</summary>
    public Filter Filter { get; }

    /// <summary>Fills in an entry constraint.</summary>
    /// <param name="constraint">The constraint's prompt, attribute name, attribute id or data address.</param>
    /// <param name="value">The value: one of the attribute's type, or text; text starting with <c>%</c> is sent as a macro.</param>
    /// <param name="op">Overrides the constraint's operator.</param>
    /// <exception cref="ArgumentException">The filter has no such entry constraint (raised when the query runs).</exception>
    public FilterQuery WithValue(string constraint, object? value, Operator? op = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(constraint);
        _values.Add((async token =>
        {
            await Filter.EnsureHydratedAsync(token).ConfigureAwait(false);
            return Filter.EntryConstraints.FirstOrDefault(c => string.Equals(c.Prompt, constraint, StringComparison.OrdinalIgnoreCase))
                ?? Filter.EntryConstraints.FirstOrDefault(c => c.DataAddress == constraint || c.Attribute?.Matches(constraint) == true)
                ?? throw new ArgumentException($"Filter '{Filter.Name}' has no entry constraint '{constraint}'.", nameof(constraint));
        }, op, value));
        return this;
    }

    /// <inheritdoc cref="WithValue(string, object?, Operator?)"/>
    public FilterQuery WithValue(EntryConstraintAttribute constraint, object? value, Operator? op = null)
    {
        ArgumentNullException.ThrowIfNull(constraint);
        _values.Add((_ => Task.FromResult(constraint), op, value));
        return this;
    }

    /// <summary>Returns at most <paramref name="maxResults"/> objects; the filter's own limit takes precedence.</summary>
    public FilterQuery Take(int maxResults)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxResults, 1);
        _maxResults = maxResults;
        return this;
    }

    /// <summary>Returns text values in full; by default OnBase cuts them after 255 characters.</summary>
    public FilterQuery WithFullText()
    {
        _truncate = false;
        return this;
    }

    /// <summary>The object the filter runs for: the context its constraints and macros refer to.</summary>
    public FilterQuery WithContext(WorkViewObject context)
    {
        _context = context;
        return this;
    }

    /// <summary>Runs the filter.</summary>
    /// <param name="token">Cancels the request.</param>
    /// <exception cref="FormatException">A value is not valid for its constraint.</exception>
    public async Task<ObjectQueryResult> ExecuteAsync(CancellationToken token = default)
    {
        await Filter.EnsureHydratedAsync(token).ConfigureAwait(false);
        var constraints = new List<ConstraintModelV2>();
        foreach (var (find, op, value) in _values)
        {
            var constraint = await find(token).ConfigureAwait(false);
            var effective = op ?? constraint.Operator;
            constraints.Add(new ConstraintModelV2
            {
                DataAddress = constraint.DataAddress,
                Operator = effective,
                Value = ObjectQuery.FormatConstraintValue(constraint.Attribute, effective, value),
                Connector = Connector.And,
            });
        }
        var model = new ExecuteFilterSettingsModelV2
        {
            FilterId = Filter.Id.ToString(),
            Constraints = constraints.Count == 0 ? null : constraints,
            BaseObject = _context is null ? null : new ObjectResultKeyModel { Key = _context.Key },
            TruncateTextFields = _truncate ? "true" : "false",
        };
        if (_maxResults is { } max)
            model.MaxResults = max;
        var result = await WorkView.Service.ExecuteFilter(model, token).ConfigureAwait(false);
        return await ObjectQueryResult.CreateAsync(WorkView, Filter.Class, Filter.QueryColumns, result, token).ConfigureAwait(false);
    }

    /// <inheritdoc cref="ExecuteAsync"/>
    public ObjectQueryResult Execute() => Sync(ExecuteAsync);
}
