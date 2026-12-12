using HyRest.OnBase.ApiServices;

namespace HyRest.OnBase.Core;

/// <summary>
/// The Document Management API
/// </summary>
public sealed partial class OnBaseCore : OnBaseModule<OnBaseCoreService>, IOnBaseCore
{
    /// <summary>The autofill keyword sets.</summary>
    public AutoFillKeywordSets AutoFillKeywordSets { get; }
    /// <summary>The custom queries the user can run.</summary>
    public CustomQueries CustomQueries { get; set; }
    /// <summary>The currency formats used by currency keywords.</summary>
    public CurrencyFormats CurrencyFormats { get; set; }
    /// <summary>The document type groups.</summary>
    public DocumentTypeGroups DocumentTypeGroups { get; }
    /// <summary>The document types the user can see.</summary>
    public DocumentTypes DocumentTypes { get; }
    /// <summary>The file types.</summary>
    public FileTypes FileTypes { get; }
    /// <summary>The keyword type groups.</summary>
    public KeywordTypeGroups KeywordTypeGroups { get; }
    /// <summary>The keyword types.</summary>
    public KeywordTypes KeywordTypes { get; }
    /// <summary>The note types.</summary>
    public NoteTypes NoteTypes { get; }
    internal OnBaseCore(OnBaseApp app, OnBaseCoreService service) 
        : base(app, service)
    {       
        AutoFillKeywordSets = new AutoFillKeywordSets(this);
        CustomQueries = new CustomQueries(this);
        CurrencyFormats = new CurrencyFormats(this);
        DocumentTypeGroups = new DocumentTypeGroups(this);
        DocumentTypes = new DocumentTypes(this);
        FileTypes = new FileTypes(this);
        KeywordTypeGroups = new KeywordTypeGroups(this);
        KeywordTypes = new KeywordTypes(this);
        NoteTypes = new NoteTypes(this);  
    }
    /// <summary>Gets a document by id, or <see langword="null"/> if it does not exist or the user cannot see it.</summary>
    public Task<Document?> GetDocumentByIdAsync(long id, CancellationToken token = default)
        => GetDocumentByIdAsync(id.ToString(), token);
    /// <inheritdoc cref="GetDocumentByIdAsync(long, CancellationToken)"/>
    public Document? GetDocumentById(long id)
        => GetDocumentById(id.ToString());
    /// <inheritdoc cref="GetDocumentByIdAsync(string, CancellationToken)"/>
    public Document? GetDocumentById(string id)
        => Utilities.SyncBridge.Run(ct => GetDocumentByIdAsync(id, ct), App.RequestTimeOut);
    /// <summary>Gets a document by id, or <see langword="null"/> if it does not exist or the user cannot see it.</summary>
    public async Task<Document?> GetDocumentByIdAsync(string id, CancellationToken token = default)
    {
        var doc = await Service.GetDocumentById(id,token);
        if (doc != null)
            return new Document(this, doc);
        else
            return null;
    }
    /// <summary>Starts a document query.</summary>
    /// <typeparam name="TQuery">The kind of query: <see cref="DocumentTypeQueryBuilder"/>, <see cref="DocumentTypeGroupQueryBuilder"/> or <see cref="CustomQueryBuilder"/>.</typeparam>
    public TQuery CreateDocumentQueryBuilder<TQuery>() where TQuery : class, IDocumentQueryBuilder
    {
        var builder = (TQuery?)Activator.CreateInstance(typeof(TQuery), [this]);
        if (builder != null)
            return builder;
        else throw new Exception($"Could not create a Document Query from type {typeof(TQuery).Name}");
    }  
}

