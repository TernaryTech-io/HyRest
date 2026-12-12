using HyRest.Utilities;
using System.Reflection;

namespace HyRest.OnBase.Core;

/// <summary>
/// Represents the information required to execute a custom query.
/// </summary>
public class CustomQueryBuilder : DocumentQueryBuilder<CustomQuery, CustomQueryBuilder>
{
    /// <summary>Starts a query that runs one or more custom queries.</summary>
    public CustomQueryBuilder(OnBaseCore core) : base(core) { }
    /// <inheritdoc />
    public override QueryType Type => QueryType.CustomQuery;
    /// <inheritdoc />
    public override CustomQueryBuilder AddItem(string name)
    {
        var dt = _core.CustomQueries.Find(name);
        if (dt == null)
            throw new Exception($"Could not locate a custom query with name {name}");
        return AddItem(dt);
    }
    /// <inheritdoc />
    public override CustomQueryBuilder AddItem(long id)
    {
        var dt = _core.CustomQueries.Find(id);
        if (dt == null)
            throw new Exception($"Could not locate a custom query with id {id}");
        return AddItem(dt);
    }
}
/// <summary>
/// Represents the information required to execute a document type group query.
/// </summary>
public class DocumentTypeGroupQueryBuilder : DocumentQueryBuilder<DocumentTypeGroup, DocumentTypeGroupQueryBuilder>
{
    /// <summary>Starts a query over the document types of one or more document type groups.</summary>
    public DocumentTypeGroupQueryBuilder(OnBaseCore core) : base(core) { }
    /// <inheritdoc />
    public override QueryType Type => QueryType.DocumentTypeGroup;
    /// <inheritdoc />
    public override DocumentTypeGroupQueryBuilder AddItem(string name)
    {
        var dt = _core.DocumentTypeGroups.Find(name);
        if (dt == null)
            throw new Exception($"Could not locate a document type group with name {name}");
        return AddItem(dt);
    }
    /// <inheritdoc />
    public override DocumentTypeGroupQueryBuilder AddItem(long id)
    {
        var dt = _core.DocumentTypeGroups.Find(id);
        if (dt == null)
            throw new Exception($"Could not locate a document type group with id {id}");
        return AddItem(dt);
    }
}
/// <summary>
/// Represents the information required to execute a document type query.
/// </summary>
public class DocumentTypeQueryBuilder : DocumentQueryBuilder<DocumentType, DocumentTypeQueryBuilder>
{
    /// <summary>Starts a query over one or more document types.</summary>
    public DocumentTypeQueryBuilder(OnBaseCore core) : base(core) { }
    /// <inheritdoc />
    public override QueryType Type => QueryType.DocumentType;
    /// <inheritdoc />
    public override DocumentTypeQueryBuilder AddItem(string name)
    {
        var dt = _core.DocumentTypes[name];
        if (dt == null)
            throw new Exception($"Could not locate a document type with name {name}");
        return AddItem(dt);
    }
    /// <inheritdoc />
    public override DocumentTypeQueryBuilder AddItem(long id)
    {
        var dt = _core.DocumentTypes[id];
        if (dt == null)
            throw new Exception($"Could not locate a document type with id {id}");
        return AddItem(dt);
    }
}

/// <summary>Base class for the typed query builders; each method returns the builder so calls can be chained.</summary>
/// <typeparam name="TItem">What the query runs over: document types, document type groups or custom queries.</typeparam>
/// <typeparam name="TQuery">The builder type itself.</typeparam>
public abstract class DocumentQueryBuilder<TItem, TQuery> : DocumentQueryBuilder, IDocumentQueryBuilder
    where TItem : class, IOnBaseItemTypeService
    where TQuery : class, IDocumentQueryBuilder
{
    private TQuery Self => (TQuery)(object)this;

    /// <summary>The document management module.</summary>
    protected readonly OnBaseCore _core;
    private List<QueryKeyword> _queryKeywords { get; set; } = [];
    private List<DateRange> _documentDateRanges { get; set; } = [];
    private List<UserDefinedDisplayColumn> _userDisplayColumns { get; set; } = [];
    internal DocumentQueryBuilder(OnBaseCore core)
    {
        _core = core;
    }
    /// <inheritdoc />
    public override IReadOnlyCollection<TItem> Items => _items.Select(i => (TItem)i).ToList().AsReadOnly();
    IReadOnlyCollection<IOnBaseItemTypeService> IDocumentQueryBuilder.Items => Items;
    /// <inheritdoc />
    public override IReadOnlyCollection<QueryKeyword> QueryKeywords { get => _queryKeywords; }
    /// <inheritdoc />
    public override IReadOnlyCollection<DateRange> DocumentDateRanges { get => _documentDateRanges; }
    /// <inheritdoc />
    public override IReadOnlyCollection<UserDefinedDisplayColumn> UserDisplayColumns { get => _userDisplayColumns; }
    IDocumentQueryBuilder IDocumentQueryBuilder.AddItem(IOnBaseItemTypeService item)
        => AddItem(item);
    /// <summary>Adds a document type, group or custom query to run the query over.</summary>
    public TQuery AddItem(TItem item)
    {
        base.AddItem(item);
        return Self;
    }
    /// <summary>Adds a document type, group or custom query by id.</summary>
    public abstract TQuery AddItem(long id);
    /// <summary>Adds a document type, group or custom query by name or system name.</summary>
    public abstract TQuery AddItem(string name);
    /// <summary>Adds a keyword constraint, configured by <paramref name="keywordBuilder"/>.</summary>
    public TQuery AddQueryKeyword(Action<QueryKeyword> keywordBuilder)
    {
        var queryKeyword = new QueryKeyword(_core);
        keywordBuilder.Invoke(queryKeyword);
        _queryKeywords.Add(queryKeyword);
        return Self;
    }
    /// <inheritdoc />
    public override TQuery AddQueryKeyword(string keywordTypeName, object value, QueryKeywordOperator queryOperator, QueryKeywordRelation queryRelation)
    {
        var queryKeyword = new QueryKeyword(_core)
        {
            Id = keywordTypeName,
            Value = value,
            Operator = queryOperator,
            Relation = queryRelation,
        };
        _queryKeywords.Add(queryKeyword);
        return Self;
    }
    /// <inheritdoc />
    public override TQuery AddQueryKeyword(long keywordTypeId, object value, QueryKeywordOperator queryOperator, QueryKeywordRelation queryRelation)
    {
        var queryKeyword = new QueryKeyword(_core)
        {
            Id = keywordTypeId.ToString(),
            Value = value,
            Operator = queryOperator,
            Relation = queryRelation,
        };
        _queryKeywords.Add(queryKeyword);
        return Self;
    }
    
    internal QueryInformationModel GetModel()
    {
        return new QueryInformationModel()
        {
            QueryType = [new QueryTypeModel
                {
                    Type = this.Type,
                    Ids = _items.Select(i => i.Id.ToString()).ToList()
                }],
            MaxResults = MaxResults,
            DocumentDateRangeCollection = _documentDateRanges,
            QueryKeywordCollection = _queryKeywords.Select(k => k.GetModel()).ToList(),
            UserDisplayColumns = _userDisplayColumns
        };
    }
    /// <summary>Limits how many documents the query returns.</summary>
    public TQuery WithMaxResults(int maxResults)
    {
        MaxResults = maxResults;
        return Self;
    }
    /// <summary>The query as JSON, for logging and debugging.</summary>
    public string? ToJson()
        => JsonUtility.Serialize(this);
    /// <inheritdoc />
    public override async Task<DocumentQuery> CreateQueryAsync(bool includeItemCount = false, CancellationToken token = default)
    {
        var resp = await _core.Service.PostDocumentQuery(GetModel(), includeItemCount, token);
        if (resp != null)
        {
            return new DocumentQuery(_core, resp.Id, ReadItemCount(resp.AdditionalProperties));
        }
        throw new InvalidOperationException("OnBase did not return a document query.");
    }
    /// <inheritdoc />
    public override DocumentQuery CreateQuery(bool includeItemCount = false)
        => SyncBridge.Run(ct => CreateQueryAsync(includeItemCount, ct), _core.App.RequestTimeOut);

    /// <summary>Reads the <c>Hyland-Item-Count</c> response header, whatever its casing; 0 when absent.</summary>
    internal static int ReadItemCount(IDictionary<string, object> headers)
    {
        var header = headers.FirstOrDefault(h => string.Equals(h.Key, "hyland-item-count", StringComparison.OrdinalIgnoreCase)).Value;
        var value = header switch
        {
            IEnumerable<string> values => values.FirstOrDefault(),
            string text => text,
            _ => null
        };
        return int.TryParse(value, out int count) ? count : 0;
    }
    /// <inheritdoc />
    public override TQuery AddDateRange(DateRange dateRange)
    {
        _documentDateRanges.Add(dateRange);
        return Self;
    }
    /// <inheritdoc />
    public override TQuery AddDateRange(DateTime start, DateTime end)
    {
        _documentDateRanges.Add(new DateRange { Start = start, End = end });
        return Self;
    }
}
/// <summary>Base class for document query builders.</summary>
public abstract class DocumentQueryBuilder : IDocumentQueryBuilder
{
    /// <summary>The document types, groups or custom queries added so far.</summary>
    protected List<IOnBaseItemTypeService> _items { get; set; } = [];
    /// <inheritdoc />
    public abstract QueryType Type { get; }
    /// <inheritdoc />
    public int MaxResults { get; set; } = 1000;
    /// <inheritdoc />
    public abstract IReadOnlyCollection<IOnBaseItemTypeService> Items { get; }
    /// <inheritdoc />
    public abstract IReadOnlyCollection<QueryKeyword> QueryKeywords { get; }
    /// <inheritdoc />
    public abstract IReadOnlyCollection<DateRange> DocumentDateRanges { get; }
    /// <inheritdoc />
    public abstract IReadOnlyCollection<UserDefinedDisplayColumn> UserDisplayColumns { get; }
    /// <inheritdoc />
    public virtual IDocumentQueryBuilder AddItem(IOnBaseItemTypeService item)
    {
        _items.Add(item);
        return this;
    }
    /// <inheritdoc />
    public abstract IDocumentQueryBuilder AddQueryKeyword(string keywordTypeName, object value, QueryKeywordOperator queryOperator, QueryKeywordRelation queryRelation);
    /// <inheritdoc />
    public abstract IDocumentQueryBuilder AddQueryKeyword(long keywordTypeId, object value, QueryKeywordOperator queryOperator, QueryKeywordRelation queryRelation);
    /// <inheritdoc />
    public abstract IDocumentQueryBuilder AddDateRange(DateRange dateRange);
    /// <inheritdoc />
    public abstract IDocumentQueryBuilder AddDateRange(DateTime start, DateTime end);
    /// <inheritdoc />
    public abstract DocumentQuery CreateQuery(bool includeItemCount = false);
    /// <inheritdoc />
    public abstract Task<DocumentQuery> CreateQueryAsync(bool includeItemCount = false, CancellationToken token = default);

}
/// <summary>Builds a document query: what to search, keyword and date constraints, and how many results.</summary>
public interface IDocumentQueryBuilder
{
    /// <summary>The kind of query: document type, document type group or custom query.</summary>
    QueryType Type { get; }
    /// <summary>The most documents the query returns; 1000 by default.</summary>
    int MaxResults { get; set; }
    /// <summary>The document types, groups or custom queries the query runs over.</summary>
    IReadOnlyCollection<IOnBaseItemTypeService> Items { get; }
    /// <summary>The keyword constraints.</summary>
    IReadOnlyCollection<QueryKeyword> QueryKeywords { get; }
    /// <summary>The document date ranges; a document matches if its date falls in any of them.</summary>
    IReadOnlyCollection<DateRange> DocumentDateRanges { get; }
    /// <summary>Extra columns to return with each result.</summary>
    IReadOnlyCollection<UserDefinedDisplayColumn> UserDisplayColumns { get; }
    /// <summary>Adds a document type, group or custom query to run the query over.</summary>
    IDocumentQueryBuilder AddItem(IOnBaseItemTypeService item);
    /// <summary>Adds a keyword constraint.</summary>
    /// <param name="keywordTypeName">The keyword type's name or system name.</param>
    /// <param name="value">The value to compare with.</param>
    /// <param name="queryOperator">How to compare, such as equal or greater than.</param>
    /// <param name="queryRelation">How the constraint combines with the previous one.</param>
    IDocumentQueryBuilder AddQueryKeyword(string keywordTypeName, object value, QueryKeywordOperator queryOperator, QueryKeywordRelation queryRelation);
    /// <summary>Adds a keyword constraint.</summary>
    /// <param name="keywordTypeId">The keyword type's id.</param>
    /// <param name="value">The value to compare with.</param>
    /// <param name="queryOperator">How to compare, such as equal or greater than.</param>
    /// <param name="queryRelation">How the constraint combines with the previous one.</param>
    IDocumentQueryBuilder AddQueryKeyword(long keywordTypeId, object value, QueryKeywordOperator queryOperator, QueryKeywordRelation queryRelation);
    /// <summary>Adds a document date range.</summary>
    IDocumentQueryBuilder AddDateRange(DateRange dateRange);
    /// <summary>Adds a document date range from <paramref name="start"/> to <paramref name="end"/>.</summary>
    IDocumentQueryBuilder AddDateRange(DateTime start, DateTime end);
    /// <inheritdoc cref="CreateQueryAsync"/>
    DocumentQuery CreateQuery(bool includeItemCount = false);
    /// <summary>Sends the query to OnBase, which creates it and holds the results.</summary>
    /// <param name="includeItemCount">Ask OnBase to count the results; this costs the server a little more.</param>
    /// <param name="token">Cancels the request.</param>
    Task<DocumentQuery> CreateQueryAsync(bool includeItemCount = false, CancellationToken token = default);
}