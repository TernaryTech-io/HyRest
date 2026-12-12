using Ternary.Data.Conversion.Extensions;
using HyRest.Utilities;

namespace HyRest.OnBase.Core;


/// <summary>One document in a query's results, with its display column values.</summary>
public class DocumentResult
{
    private readonly OnBaseCore _core;
    private readonly long _id;
    private List<QueryDisplayColumn> _displayColumns { get; set; } = [];
    private Document? _document { get; set; }
    /// <summary>Wraps a result OnBase returned.</summary>
    public DocumentResult(OnBaseCore core, DocumentResultModel docresultModel)
    {
        _core = core;
        _id = docresultModel.Id.ConvertTo<long>();
        _displayColumns = docresultModel.DisplayColumns
            .Select(c => new QueryDisplayColumn(c))
            .ToList();
    }    
    /// <summary>The document's id.</summary>
    public long DocumentId { get => _id; } 
    /// <summary>The document, fetched on first use.</summary>
    public Document? Document
    {
        get
        {
            if (_document == null)
                GetDocument();
            return _document;
        }
    }
    private void GetDocument()
    {
        _document = _core.GetDocumentById(_id);
    }
    /// <summary>The display column values returned with the result.</summary>
    public IReadOnlyCollection<QueryDisplayColumn> DisplayColumns { get => _displayColumns.AsReadOnly(); }
    /// <summary>This object as JSON.</summary>
    public string? ToJson()
        => JsonUtility.Serialize(this);
}

/// <summary>One display column of a query result.</summary>
public class QueryDisplayColumn
{
    private readonly int _index;
    private List<string> _values { get; set; } = [];
    /// <summary>Wraps a display column OnBase returned.</summary>
    public QueryDisplayColumn(DisplayColumnModel columnModel)
    {
        _index = columnModel.Index.ConvertTo<int>();
        _values = columnModel.Values.ToList();
    }
    /// <summary>The column's position.</summary>
    public int Index { get => _index; }
    /// <summary>The column's values; a multi-value keyword has more than one.</summary>
    public IReadOnlyCollection<string> Values { get => _values.AsReadOnly(); }
    /// <summary>This object as JSON.</summary>
    public string? ToJson()
        => JsonUtility.Serialize(this);
}