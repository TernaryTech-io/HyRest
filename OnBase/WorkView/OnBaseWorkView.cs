using HyRest.OnBase.ApiServices;

namespace HyRest.OnBase.WorkView;

/// <summary>The OnBase WorkView API: applications, classes, attributes, filters and objects.</summary>
/// <remarks>
/// Applications, classes, attributes and filters are fetched on first use and can be looked up by id, name or
/// system name. Objects come from a query (<see cref="Class.CreateQuery"/>), a filter
/// (<see cref="Filter.CreateQuery"/>), or by key (<see cref="GetObjectAsync(string, CancellationToken)"/>).
/// </remarks>
public sealed partial class OnBaseWorkView : OnBaseModule<OnBaseWorkViewService>, IOnBaseWorkView
{
    internal OnBaseWorkView(OnBaseApp app, OnBaseWorkViewService service) : base(app, service)
    {
        Applications = new Applications(this);
        Classes = new Classes(this);
        Attributes = new Attributes(this);
        Filters = new Filters(this);
    }

    /// <summary>The WorkView applications the user can see.</summary>
    public Applications Applications { get; }

    /// <summary>The classes of every application.</summary>
    public Classes Classes { get; }

    /// <summary>The attributes of every class. Loading it reads every class; prefer <see cref="Class.Attributes"/>.</summary>
    public Attributes Attributes { get; }

    /// <summary>The filters of every class. Loading it reads every class; prefer <see cref="Class.Filters"/>.</summary>
    public Filters Filters { get; }

    /// <summary>
    /// Gets an object by key. Its values are not typed, because OnBase does not say which class it belongs to;
    /// use <see cref="Class.GetObjectAsync"/> to type them.
    /// </summary>
    /// <param name="key">The object key.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The object, or <see langword="null"/> if it does not exist or the user cannot see it.</returns>
    public Task<WorkViewObject?> GetObjectAsync(string key, CancellationToken token = default)
        => GetObjectAsync(key, null, token);

    /// <inheritdoc cref="GetObjectAsync(string, CancellationToken)"/>
    public WorkViewObject? GetObject(string key)
        => Utilities.SyncBridge.Run(ct => GetObjectAsync(key, ct), App.RequestTimeOut);

    internal async Task<WorkViewObject?> GetObjectAsync(string key, Class? cls, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        var model = await Service.GetObject(key, token).ConfigureAwait(false);
        if (model is null)
            return null;
        model.Key ??= key;
        return await WorkViewObject.FromModelAsync(this, cls, model, null, token).ConfigureAwait(false);
    }

    /// <summary>Gets a data set by id.</summary>
    /// <param name="dataSetId">The data set id.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The data set, or <see langword="null"/> if it does not exist.</returns>
    public async Task<DataSet?> GetDataSetAsync(string dataSetId, CancellationToken token = default)
    {
        var model = await Service.GetDataSet(dataSetId, token).ConfigureAwait(false);
        return model is null ? null : new DataSet(this, model);
    }

    /// <summary>Reads a setting the user saved for an application, filter or other item.</summary>
    /// <param name="objectType">What kind of item the setting is for.</param>
    /// <param name="objectKey">The item id.</param>
    /// <param name="settingType">The setting's name, such as <c>Hyland.WVClient.MySetting</c>.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The saved value, or <see langword="null"/> when there is none.</returns>
    public async Task<string?> GetUserSettingAsync(ObjectType objectType, string objectKey, string settingType, CancellationToken token = default)
        => (await Service.GetUserSetting(objectType, objectKey, settingType, token).ConfigureAwait(false))?.Setting;

    /// <summary>Saves a setting for the user on an application, filter or other item.</summary>
    /// <param name="objectType">What kind of item the setting is for.</param>
    /// <param name="objectKey">The item id.</param>
    /// <param name="settingType">The setting's name.</param>
    /// <param name="value">The value; JSON is preferred.</param>
    /// <param name="token">Cancels the request.</param>
    public Task SetUserSettingAsync(ObjectType objectType, string objectKey, string settingType, string? value, CancellationToken token = default)
        => Service.SetUserSetting(objectType, objectKey, settingType, value, token);

    /// <summary>A class by id: from <see cref="Classes"/>, or straight from OnBase for a class outside the user's applications.</summary>
    internal async Task<Class?> GetClassAsync(long classId, CancellationToken token)
    {
        if (await Classes.FindAsync(classId.ToString(), token).ConfigureAwait(false) is { } listed)
            return listed;
        var model = await Service.GetClass(classId.ToString(), token).ConfigureAwait(false);
        return model is null ? null : new Class(this, model);
    }

    /// <summary>A filter by id: from <see cref="Filters"/>, or straight from OnBase.</summary>
    internal async Task<Filter?> GetFilterAsync(string filterId, CancellationToken token)
    {
        if (await Filters.FindAsync(filterId, token).ConfigureAwait(false) is { } listed)
            return listed;
        var model = await Service.GetFilter(filterId, token).ConfigureAwait(false);
        return model is null ? null : new Filter(this, model);
    }
}
