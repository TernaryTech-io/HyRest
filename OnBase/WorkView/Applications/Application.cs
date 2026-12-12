using HyRest.Utilities;
using System.Text.Json.Serialization;

namespace HyRest.OnBase.WorkView;

/// <summary>A WorkView application: a set of classes, filters and filter bars.</summary>
public class Application : OnBaseItemTypeService<OnBaseWorkView, ApplicationModel>
{
    private readonly AsyncLazyList<FilterBar> _filterBars;

    internal Application(OnBaseWorkView module, ApplicationModel item) : base(module, item)
    {
        _filterBars = new(async token =>
        {
            var col = await Module.Service.GetFilterBars(Item.Id, token).ConfigureAwait(false);
            return col?.Items.Select(b => new FilterBar(Module, this, b)).ToList() ?? [];
        });
    }

    /// <summary>The application's description.</summary>
    public string? Description => Item.Description;

    /// <summary>The id of the full text catalog used to search the application, or 0.</summary>
    public long FullTextCatalogId => Attribute.ToId(Item.FullTextCatalogId);

    /// <summary>The id of the application's default filter, or 0.</summary>
    public long DefaultFilterId => Attribute.ToId(Item.DefaultFilterId);

    /// <summary>The id of the application's default calendar, or 0.</summary>
    public long DefaultCalendarId => Attribute.ToId(Item.DefaultCalendarId);

    /// <summary>The application's classes.</summary>
    [JsonIgnore]
    public IReadOnlyList<Class> Classes => Sync(GetClassesAsync);

    /// <inheritdoc cref="Classes"/>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<Class>> GetClassesAsync(CancellationToken token = default)
    {
        var all = await Module.Classes.ToListAsync(token).ConfigureAwait(false);
        return all.Where(c => c.ApplicationIds.Contains(Id)).ToList();
    }

    /// <summary>The application's classes that users can create objects in directly.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<Class>> GetDirectCreationClassesAsync(CancellationToken token = default)
    {
        var col = await Module.Service.GetDirectCreationClasses(Item.Id, token).ConfigureAwait(false);
        var ids = col?.Items.Select(c => Attribute.ToId(c.Id)).ToHashSet() ?? [];
        return (await GetClassesAsync(token).ConfigureAwait(false)).Where(c => ids.Contains(c.Id)).ToList();
    }

    /// <inheritdoc cref="GetDirectCreationClassesAsync"/>
    public IReadOnlyList<Class> GetDirectCreationClasses() => Sync(GetDirectCreationClassesAsync);

    /// <summary>The application's filter bars.</summary>
    [JsonIgnore]
    public IReadOnlyList<FilterBar> FilterBars => Sync(GetFilterBarsAsync);

    /// <inheritdoc cref="FilterBars"/>
    /// <param name="token">Cancels the request.</param>
    public Task<IReadOnlyList<FilterBar>> GetFilterBarsAsync(CancellationToken token = default) => _filterBars.GetAsync(token);

    /// <summary>The application's default filter, or <see langword="null"/> when it has none.</summary>
    /// <param name="token">Cancels the request.</param>
    public Task<Filter?> GetDefaultFilterAsync(CancellationToken token = default)
        => DefaultFilterId == 0 ? Task.FromResult<Filter?>(null) : Module.GetFilterAsync(DefaultFilterId.ToString(), token);

    /// <summary>Reads a setting the user saved for the application, such as <c>Hyland.WVClient.MySetting</c>.</summary>
    /// <param name="settingType">The setting's name.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The saved value, or <see langword="null"/> when there is none.</returns>
    public Task<string?> GetUserSettingAsync(string settingType, CancellationToken token = default)
        => Module.GetUserSettingAsync(ObjectType.Application, Item.Id, settingType, token);

    /// <summary>Saves a setting for the user on the application.</summary>
    /// <param name="settingType">The setting's name.</param>
    /// <param name="value">The value; JSON is preferred.</param>
    /// <param name="token">Cancels the request.</param>
    public Task SetUserSettingAsync(string settingType, string? value, CancellationToken token = default)
        => Module.SetUserSettingAsync(ObjectType.Application, Item.Id, settingType, value, token);

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
