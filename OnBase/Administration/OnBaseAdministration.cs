using HyRest.Utilities;

namespace HyRest.OnBase.Administration;

/// <summary>
/// The OnBase Administration API: users, user groups and their rights, password policies, and the configuration of
/// document types, keyword types and file types.
/// </summary>
/// <remarks>
/// <para>Each collection is fetched on first use and holds ids and names; <c>FindAsync</c> also fetches an item's full
/// configuration. Call a collection's <c>Reset</c> to see items created elsewhere.</para>
/// <para>Changes go to OnBase straight away. Items send back the content hash OnBase gave them, so OnBase can refuse a
/// change to an item that was changed elsewhere since it was read.</para>
/// </remarks>
public sealed class OnBaseAdministration : OnBaseModule<OnBaseAdministrationService>, IOnBaseAdministration
{
    internal OnBaseAdministration(OnBaseApp app, OnBaseAdministrationService service) : base(app, service)
    {
        Users = new Users(this);
        UserGroups = new UserGroups(this);
        PasswordPolicies = new PasswordPolicies(this);
        DocumentTypes = new DocumentTypeConfigurations(this);
        DocumentTypeGroups = new DocumentTypeGroupConfigurations(this);
        KeywordTypes = new KeywordTypeConfigurations(this);
        KeywordTypeGroups = new KeywordTypeGroupConfigurations(this);
        FileTypes = new FileTypeConfigurations(this);
        DiskGroups = new DiskGroups(this);
        EnvironmentValues = new EnvironmentValues(this);
        InsightDiscovery = new InsightDiscovery(this);
    }

    /// <summary>The users the current user can administer.</summary>
    public Users Users { get; }

    /// <summary>The user groups the current user can administer.</summary>
    public UserGroups UserGroups { get; }

    /// <summary>The password policies.</summary>
    public PasswordPolicies PasswordPolicies { get; }

    /// <summary>The document types' configuration.</summary>
    public DocumentTypeConfigurations DocumentTypes { get; }

    /// <summary>The document type groups' configuration.</summary>
    public DocumentTypeGroupConfigurations DocumentTypeGroups { get; }

    /// <summary>The keyword types' configuration.</summary>
    public KeywordTypeConfigurations KeywordTypes { get; }

    /// <summary>The keyword type groups' configuration.</summary>
    public KeywordTypeGroupConfigurations KeywordTypeGroups { get; }

    /// <summary>The file types' configuration.</summary>
    public FileTypeConfigurations FileTypes { get; }

    /// <summary>The disk groups documents are stored in.</summary>
    public DiskGroups DiskGroups { get; }

    /// <summary>Environment Value Management: values that change between OnBase environments.</summary>
    public EnvironmentValues EnvironmentValues { get; }

    /// <summary>The Hyland Insight Discovery connection and collections.</summary>
    public InsightDiscovery InsightDiscovery { get; }

    /// <summary>Checks that the Administration API is reachable and healthy.</summary>
    /// <param name="token">Cancels the request.</param>
    /// <returns><see langword="true"/> when it answered successfully.</returns>
    public Task<bool> HealthCheckAsync(CancellationToken token = default) => Service.HealthCheck(token);

    /// <inheritdoc cref="HealthCheckAsync"/>
    public bool HealthCheck() => SyncBridge.Run(HealthCheckAsync, App.RequestTimeOut);

    /// <summary>What the current user is allowed to administer.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<UserPermissions> GetMyPermissionsAsync(CancellationToken token = default)
        => await Service.GetMyPermissions(token).ConfigureAwait(false) ?? new UserPermissions();

    /// <summary>Information about the OnBase installation, such as its customer id.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<SystemInformationModel> GetSystemInformationAsync(CancellationToken token = default)
        => await Service.GetSystemInformation(token).ConfigureAwait(false) ?? new SystemInformationModel();

    /// <summary>The system settings the API exposes, by name.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyDictionary<string, string?>> GetSystemSettingsAsync(CancellationToken token = default)
    {
        var settings = await Service.GetSystemSettings(token).ConfigureAwait(false);
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var setting in settings?.Items ?? [])
        {
            if (setting.Name is { } name)
                result[name] = setting.Value;
        }
        return result;
    }

    /// <summary>Changes system settings with JSON Patch commands.</summary>
    /// <param name="commands">The changes.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The setting OnBase reports as changed, if any.</returns>
    public Task<SystemSettingModel?> PatchSystemSettingsAsync(IEnumerable<PatchCommand> commands, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(commands);
        return Service.PatchSystemSettings(commands, token);
    }

    /// <summary>Searches the configuration change log.</summary>
    /// <param name="filter">Narrows the search; <see langword="null"/> returns every change OnBase reports.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<ChangeEventModel>> GetChangeEventsAsync(ChangeEventFilter? filter = null, CancellationToken token = default)
    {
        filter ??= new ChangeEventFilter();
        var events = await Service.GetChangeEvents(ChangeEventFilter.Format(filter.Before), ChangeEventFilter.Format(filter.After),
            filter.AuthorId, filter.ItemType, filter.ItemName, filter.ItemId, filter.ChangeType, token).ConfigureAwait(false);
        return events?.Items.ToList() ?? [];
    }

    /// <inheritdoc cref="GetChangeEventsAsync"/>
    public IReadOnlyList<ChangeEventModel> GetChangeEvents(ChangeEventFilter? filter = null)
        => SyncBridge.Run(ct => GetChangeEventsAsync(filter, ct), App.RequestTimeOut);

    /// <summary>The item type numbers the change log uses, with their names.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<DescriptionOption>> GetChangeItemTypesAsync(CancellationToken token = default)
        => (await Service.GetChangeItemTypes(token).ConfigureAwait(false))?.DescriptionOptions.ToList() ?? [];

    /// <summary>The change source numbers the change log uses, with their names.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<DescriptionOption>> GetChangeSourcesAsync(CancellationToken token = default)
        => (await Service.GetChangeSources(token).ConfigureAwait(false))?.DescriptionOptions.ToList() ?? [];

    /// <summary>The change type numbers the change log uses, with their names.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<DescriptionOption>> GetChangeTypesAsync(CancellationToken token = default)
        => (await Service.GetChangeTypes(token).ConfigureAwait(false))?.DescriptionOptions.ToList() ?? [];
}
