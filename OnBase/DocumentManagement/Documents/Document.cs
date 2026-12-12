using System.Text.Json.Serialization;
using Ternary.Data.Conversion.Extensions;
using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>
/// An OnBase document: its metadata, keywords, revisions, notes and content.
/// </summary>
/// <remarks>
/// Keywords and revisions are fetched the first time they are used. Members without the <c>Async</c> suffix block
/// for at most the app's request timeout, then throw <see cref="TimeoutException"/>; failures are thrown as they occur.
/// </remarks>
public sealed class Document : OnBaseItemService<OnBaseCore, DocumentModel>
{
    private DocumentType? _documentType;
    private DocumentLocks? _locks;
    private List<Revision>? _revisions;
    private KeywordCollection? _keywordCollection;

    internal Document(OnBaseCore core, DocumentModel doc) : base(core, doc) { }

    /// <summary>The document's name (its auto-name string).</summary>
    [JsonPropertyName("name")]
    public override string Name => Item.Name ?? string.Empty;

    /// <summary>The document's locks.</summary>
    public DocumentLocks Locks => _locks ??= new DocumentLocks(Module, Item);

    /// <summary>The document's type, or <see langword="null"/> if the user cannot see it.</summary>
    public DocumentType? DocumentType
    {
        get
        {
            if (_documentType == null && Item.TypeId != null)
                _documentType = Module.DocumentTypes[Item.TypeId];
            return _documentType;
        }
    }

    /// <summary>The id of the user who stored the document.</summary>
    public long CreatedByUserId => Item.CreatedByUserId.ConvertTo<long>();

    /// <summary>When the document was stored.</summary>
    public DateTime StoredDate => Item.StoredDate.ConvertTo<DateTime>();

    /// <summary>The document date.</summary>
    public DateTime DocumentDate => Item.DocumentDate.DateTime;

    /// <summary>Whether the document is active or deleted.</summary>
    public DocumentStatus Status => Item.Status;

    /// <summary>Capture details, when the document came in through capture.</summary>
    public CaptureProperties? CaptureProperties => Item.CaptureProperties;

    /// <summary>The document's keywords. Edit them here, then call <see cref="UpdateKeywords"/> to save.</summary>
    [JsonIgnore]
    public KeywordCollection KeywordCollection
    {
        get
        {
            if (_keywordCollection == null)
                Sync(GetKeywordCollection);
            return _keywordCollection ?? throw new InvalidOperationException($"OnBase returned no keywords for document {Id}.");
        }
    }

    /// <summary>The document's revisions.</summary>
    [JsonIgnore]
    public IReadOnlyList<Revision> Revisions
    {
        get
        {
            if (_revisions == null)
                Sync(GetRevisions);
            return _revisions ?? [];
        }
    }

    /// <summary>The document's history, optionally filtered by date range and user.</summary>
    public DocumentHistory GetHistory(DateTimeOffset? startDate = null, DateTimeOffset? endDate = null, string? userId = null)
        => Sync(ct => GetHistoryAsync(startDate, endDate, userId, ct)) ?? new();

    /// <inheritdoc cref="GetHistory"/>
    public Task<DocumentHistory?> GetHistoryAsync(DateTimeOffset? startDate = null, DateTimeOffset? endDate = null, string? userId = null, CancellationToken token = default)
        => Module.Service.GetDocumentHistory(Item.Id, startDate, endDate, userId, token);

    /// <summary>The notes on a revision; <c>latest</c> by default.</summary>
    public IReadOnlyList<Note> GetNotesForRevision(string revisionId = "latest", int? page = null)
        => Sync(ct => GetNotesForRevisionAsync(revisionId, page, ct));

    /// <inheritdoc cref="GetNotesForRevision"/>
    public async Task<IReadOnlyList<Note>> GetNotesForRevisionAsync(string revisionId = "latest", int? page = null, CancellationToken token = default)
    {
        var col = await Module.Service.GetNotesForDocument(Item.Id, revisionId, token).ConfigureAwait(false);
        return col?.Items.Select(n => new Note(Module, n)).ToList() ?? [];
    }

    /// <summary>Downloads the document's content.</summary>
    /// <param name="revisionId">The revision; <c>latest</c> by default.</param>
    /// <param name="fileTypeId">The rendition's file type; <c>default</c> for the revision's default rendition.</param>
    /// <param name="pages">A page range such as <c>1-3</c>; all pages when omitted.</param>
    /// <param name="context">What the content is for, which determines the privilege checked.</param>
    /// <param name="height">The height to scale images to.</param>
    /// <param name="width">The width to scale images to.</param>
    /// <param name="fit">How to fit images to <paramref name="height"/> and <paramref name="width"/>.</param>
    /// <param name="accept">The media types to accept.</param>
    /// <param name="if_Match">Only return content if its ETag matches.</param>
    /// <param name="range">An HTTP byte range.</param>
    public FileResponse GetContent(string revisionId = "latest", string fileTypeId = "default", string? pages = null, Context? context = Context.View,
        int? height = null, int? width = null, Fit? fit = null, string? accept = "*/*", string? if_Match = null, string? range = null)
        => Sync(ct => GetContentAsync(revisionId, fileTypeId, pages, context, height, width, fit, accept, if_Match, range, ct));

    /// <inheritdoc cref="GetContent"/>
    public async Task<FileResponse> GetContentAsync(string revisionId = "latest", string fileTypeId = "default", string? pages = null, Context? context = Context.View,
        int? height = null, int? width = null, Fit? fit = null, string? accept = "*/*", string? if_Match = null, string? range = null, CancellationToken token = default)
    {
        var response = await Module.Service.GetDocumentContent(Item.Id, revisionId, fileTypeId, pages, context, height, width, fit, accept, if_Match, range, token).ConfigureAwait(false);
        return new FileResponse(response);
    }

    /// <summary>Deletes the document.</summary>
    public void Delete() => Sync(DeleteAsync);

    /// <inheritdoc cref="Delete"/>
    public Task DeleteAsync(CancellationToken token = default) => Module.Service.DeleteDocument(Item.Id, token);

    /// <summary>Adds a note to a revision; <c>latest</c> by default.</summary>
    public void AddNote(AddNoteProperties addNoteProperties, string revisionId = "latest")
        => Sync(ct => AddNoteAsync(addNoteProperties, revisionId, ct));

    /// <inheritdoc cref="AddNote"/>
    public Task AddNoteAsync(AddNoteProperties addNoteProperties, string revisionId = "latest", CancellationToken token = default)
        => Module.Service.PostNoteOnDocument(Item.Id, addNoteProperties, revisionId, token);

    /// <summary>Saves the changes made to <see cref="KeywordCollection"/>, then reloads the keywords from OnBase.</summary>
    public void UpdateKeywords() => Sync(UpdateKeywordsAsync);

    /// <inheritdoc cref="UpdateKeywords"/>
    public async Task UpdateKeywordsAsync(CancellationToken token = default)
    {
        await Module.Service.PutKeywordsForDocument(Item.Id, KeywordCollection.GetModel(), token).ConfigureAwait(false);
        await GetKeywordCollection(token).ConfigureAwait(false);
    }

    /// <summary>Starts a reindex of this document: a new document type, keywords or both.</summary>
    public DocumentReindexProperties CreateDocumentReindexProperties()
        => new DocumentReindexProperties(Module, this);

    /// <summary>Changes the document date.</summary>
    public void UpdateDocumentDate(DateTime documentDate) => Sync(ct => UpdateDocumentDateAsync(documentDate, ct));

    /// <inheritdoc cref="UpdateDocumentDate"/>
    public Task UpdateDocumentDateAsync(DateTime documentDate, CancellationToken token = default)
        => Module.Service.PatchDocumentDate(Item.Id, new DocumentPatchRequestModel { DocumentDate = documentDate }, token);

    /// <summary>One revision of the document, or <see langword="null"/> if there is no such revision.</summary>
    public async Task<Revision?> GetRevisionAsync(string revisionId, CancellationToken token = default)
    {
        var model = await Module.Service.GetDocumentRevision(Item.Id, revisionId, token).ConfigureAwait(false);
        return model != null ? new Revision(Module, Item, model) : null;
    }

    private async Task GetRevisions(CancellationToken token = default)
    {
        var revCol = await Module.Service.GetDocumentRevisions(Item.Id, token).ConfigureAwait(false);
        _revisions = revCol?.Items.Select(i => new Revision(Module, Item, i)).ToList() ?? [];
    }

    private async Task GetKeywordCollection(CancellationToken token = default)
    {
        var keycol = await Module.Service.GetKeywordsForDocument(Item.Id, false, token).ConfigureAwait(false);
        if (keycol != null)
            _keywordCollection = new KeywordCollection(Module, keycol);
    }

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
