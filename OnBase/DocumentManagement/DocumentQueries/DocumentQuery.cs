using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>
/// A document query OnBase has created and holds on the server. Read its results page by page.
/// </summary>
/// <remarks>Create one with a builder from <see cref="OnBaseCore.CreateDocumentQueryBuilder{TQuery}"/>.</remarks>
public class DocumentQuery : OnBaseRestService
{
    private OnBaseCore _core => (OnBaseCore)Module;
    private readonly string _queryId;
    private int _resultsCount;
    private List<DocumentResult> _results = [];
    /// <summary>Wraps a query OnBase has already created.</summary>
    /// <param name="core">The Document Management module.</param>
    /// <param name="guid">The query id OnBase returned.</param>
    /// <param name="resultCount">The result count OnBase returned, if it was asked for one.</param>
    public DocumentQuery(OnBaseCore core, string guid, int resultCount = 0) : base(core)
    {
        _queryId = guid;
        _resultsCount = resultCount;
    }
    /// <summary>
    /// Query Id returned when the query is created.
    /// </summary>
    public Guid QueryId { get => Guid.Parse(_queryId); }
    /// <summary>
    /// Returns when the query is created if that option was selected. 
    /// </summary>
    public int ResultsCount { get => _resultsCount; }

    /// <summary>The results from the last <see cref="GetResults"/>; empty until then.</summary>
    public IReadOnlyCollection<DocumentResult> Results => _results.AsReadOnly();
    /// <summary>
    /// Execute the query asynchronously and return a collection of results. 
    /// </summary>
    /// <returns></returns>
    public async Task<IReadOnlyCollection<DocumentResult>> GetResultsAsync(CancellationToken token = default)
    {
        var resp = await _core.Service.GetQueryResults(_queryId, token).ConfigureAwait(false);
        _results = resp?.Items.Select(r => new DocumentResult(_core, r)).ToList() ?? [];
        return Results;
    }
    /// <summary>Runs the query and returns its results.</summary>
    public IReadOnlyCollection<DocumentResult> GetResults() => Sync(GetResultsAsync);
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}

