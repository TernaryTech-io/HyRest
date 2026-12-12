using HyRest.OnBase.ApiServices;

namespace HyRest.OnBase.Administration;

/// <summary>
/// The connection to Hyland Insight Discovery, and which document types, keyword types and file types each Insight
/// collection receives.
/// </summary>
public sealed class InsightDiscovery : OnBaseRestService
{
    private readonly OnBaseAdministration _module;

    internal InsightDiscovery(OnBaseAdministration module) : base(module)
    {
        _module = module;
    }

    private OnBaseAdministrationService Service => _module.Service;

    /// <summary>The connection settings, or <see langword="null"/> if none are configured.</summary>
    /// <param name="token">Cancels the request.</param>
    public Task<InsightDiscoverySysteminformationModel?> GetSystemInfoAsync(CancellationToken token = default)
        => Service.GetInsightSystemInfo(token);

    /// <summary>
    /// Saves the connection settings: creates them when <paramref name="contentHash"/> is <see langword="null"/>
    /// and none exist, otherwise replaces them.
    /// </summary>
    /// <param name="info">The settings.</param>
    /// <param name="contentHash">The content hash of the settings as last read, from <see cref="IOnBaseAdministrationService.ContentHash"/>.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The settings as OnBase saved them.</returns>
    public async Task<InsightDiscoverySysteminformationModel> SaveSystemInfoAsync(InsightDiscoverySysteminformationModel info, string? contentHash = null, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(info);
        var exists = contentHash is not null || await Service.GetInsightSystemInfo(token).ConfigureAwait(false) is not null;
        var saved = exists
            ? await Service.UpdateInsightSystemInfo(info, contentHash, token).ConfigureAwait(false)
            : await Service.CreateInsightSystemInfo(info, token).ConfigureAwait(false);
        return saved ?? throw new InvalidOperationException("OnBase did not return the Insight Discovery settings.");
    }

    /// <summary>The Insight collections.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<InsightDiscoveryCollection>> GetCollectionsAsync(CancellationToken token = default)
        => (await Service.GetInsightCollections(token).ConfigureAwait(false))?.Items.ToList() ?? [];

    /// <summary>One Insight collection, or <see langword="null"/> if OnBase has none with that id.</summary>
    /// <param name="insightCollectionId">The collection id.</param>
    /// <param name="token">Cancels the request.</param>
    public Task<InsightDiscoveryCollection?> GetCollectionAsync(string insightCollectionId, CancellationToken token = default)
        => Service.GetInsightCollection(insightCollectionId, token);

    /// <summary>Relates an Insight collection to OnBase.</summary>
    /// <param name="id">The collection's id in Insight Discovery.</param>
    /// <param name="name">The collection's name.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<InsightDiscoveryCollection> CreateCollectionAsync(string id, string name, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(name);
        return await Service.CreateInsightCollection(new InsightDiscoveryCollection { Id = id, Name = name }, token).ConfigureAwait(false)
            ?? throw new InvalidOperationException("OnBase did not return the new Insight collection.");
    }

    /// <summary>The document types sent to one collection, or to all of them.</summary>
    /// <param name="insightCollectionId">The collection id, or <see langword="null"/> for every collection.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<InsightCollectionDocumentTypeAssignment>> GetDocumentTypesAsync(string? insightCollectionId = null, CancellationToken token = default)
        => (await Service.GetInsightDocumentTypes(insightCollectionId, token: token).ConfigureAwait(false))?.Items.ToList() ?? [];

    /// <summary>Replaces the document types sent to a collection.</summary>
    /// <param name="insightCollectionId">The collection id.</param>
    /// <param name="assignments">The document types and the date documents are sent from.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<InsightCollectionDocumentTypeAssignment>> SetDocumentTypesAsync(string insightCollectionId,
        IEnumerable<InsightCollectionDocumentTypeAssignment> assignments, CancellationToken token = default)
        => (await Service.SetInsightDocumentTypes(assignments, insightCollectionId, token: token).ConfigureAwait(false))?.Items.ToList() ?? [];

    /// <summary>The keyword types sent to one collection, or to all of them.</summary>
    /// <param name="insightCollectionId">The collection id, or <see langword="null"/> for every collection.</param>
    /// <param name="documentTypeId">Narrows the list to one document type.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<InsightCollectionKeywordTypeAssignment>> GetKeywordTypesAsync(string? insightCollectionId = null, string? documentTypeId = null, CancellationToken token = default)
        => (await Service.GetInsightKeywordTypes(insightCollectionId, documentTypeId, token: token).ConfigureAwait(false))?.Items.ToList() ?? [];

    /// <summary>Replaces the keyword types sent to a collection for a document type.</summary>
    /// <param name="insightCollectionId">The collection id.</param>
    /// <param name="documentTypeId">The document type id.</param>
    /// <param name="assignments">The keyword types.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<InsightCollectionKeywordTypeAssignment>> SetKeywordTypesAsync(string insightCollectionId, string documentTypeId,
        IEnumerable<InsightCollectionKeywordTypeAssignment> assignments, CancellationToken token = default)
        => (await Service.SetInsightKeywordTypes(assignments, insightCollectionId, documentTypeId, token: token).ConfigureAwait(false))?.Items.ToList() ?? [];

    /// <summary>The file types sent to one collection, or to all of them.</summary>
    /// <param name="insightCollectionId">The collection id, or <see langword="null"/> for every collection.</param>
    /// <param name="documentTypeId">Narrows the list to one document type.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<InsightCollectionFileTypesAssignment>> GetFileTypesAsync(string? insightCollectionId = null, string? documentTypeId = null, CancellationToken token = default)
        => (await Service.GetInsightFileTypes(insightCollectionId, documentTypeId, token: token).ConfigureAwait(false))?.Items.ToList() ?? [];

    /// <summary>Replaces the file types sent to a collection for a document type.</summary>
    /// <param name="insightCollectionId">The collection id.</param>
    /// <param name="documentTypeId">The document type id.</param>
    /// <param name="assignments">The file types.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<InsightCollectionFileTypesAssignment>> SetFileTypesAsync(string insightCollectionId, string documentTypeId,
        IEnumerable<InsightCollectionFileTypesAssignment> assignments, CancellationToken token = default)
        => (await Service.SetInsightFileTypes(assignments, insightCollectionId, documentTypeId, token: token).ConfigureAwait(false))?.Items.ToList() ?? [];
}
