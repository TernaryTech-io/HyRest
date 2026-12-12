using HyRest.Cache;
using HyRest.OnBase.WorkView;
using Microsoft.Extensions.Logging;
using Refit;

namespace HyRest.OnBase.ApiServices;

/// <summary>Calls the OnBase WorkView REST API.</summary>
/// <remarks>Applications, classes, attributes and filters are cached per user, like the other configuration items.</remarks>
public partial class OnBaseWorkViewService : OnBaseService<IOnBaseWorkViewAPI>, IOnBaseWorkViewService
{
    /// <summary>Created by dependency injection.</summary>
    public OnBaseWorkViewService(OnBaseAppCache cache, OnBaseClientFactory hylandClientFactory, ILogger<OnBaseWorkViewService> logger)
        : base(cache, hylandClientFactory, logger)
    {
    }

    private string Language => Options.DefaultLanguage;

    private async Task CacheAll<T>(IEnumerable<T>? items, CancellationToken token)
        where T : class, IOnBaseCacheable
    {
        foreach (var item in items ?? [])
            await Cache.SetAsync(item, token, CachePrefix).ConfigureAwait(false);
    }

    private async Task<T?> Cached<T>(string id, Func<IOnBaseWorkViewAPI, Task<ApiResponse<T>>> call, CancellationToken token)
        where T : class, IOnBaseCacheable
    {
        if (Cache.TryGetValue(id, out T? cached, CachePrefix))
            return cached;
        var item = await Run(call, token).ConfigureAwait(false);
        if (item is not null)
            await Cache.SetAsync(item, token, CachePrefix).ConfigureAwait(false);
        return item;
    }

    // WorkView queries are two calls: the POST creates the query, the GET reads its results.
    private async Task<T?> PostThenGet<T>(Func<IOnBaseWorkViewAPI, Task<ApiResponse<PostQueryResponseModel>>> post,
        Func<IOnBaseWorkViewAPI, string, Task<ApiResponse<T>>> get, CancellationToken token)
        where T : class
    {
        var created = await Run(post, token).ConfigureAwait(false);
        if (string.IsNullOrEmpty(created?.QueryId))
            return null;
        return await Run(api => get(api, created.QueryId), token).ConfigureAwait(false);
    }

    // Object changes OnBase rejects come back as 400 with a validation problem.
    private static async Task<T> Validated<T>(Func<Task<T>> call)
    {
        try
        {
            return await call().ConfigureAwait(false);
        }
        catch (ApiException ex)
        {
            if (await WorkViewValidationException.FromAsync(ex).ConfigureAwait(false) is { } validation)
                throw validation;
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ApplicationCollectionModel?> GetApplications(CancellationToken token = default)
    {
        var col = await Run(api => api.Applications(Language), token).ConfigureAwait(false);
        await CacheAll(col?.Items, token).ConfigureAwait(false);
        return col;
    }

    /// <inheritdoc />
    public async Task<ApplicationModel?> GetApplication(string applicationId, CancellationToken token = default)
    {
        // There is no get-by-id endpoint for applications.
        if (Cache.TryGetValue(applicationId, out ApplicationModel? cached, CachePrefix))
            return cached;
        var col = await GetApplications(token).ConfigureAwait(false);
        return col?.Items.FirstOrDefault(a => a.Id == applicationId);
    }

    /// <inheritdoc />
    public async Task<ClassCollectionModel?> GetClasses(string applicationId, CancellationToken token = default)
    {
        var col = await Run(api => api.ClassesGet(applicationId, Language), token).ConfigureAwait(false);
        await CacheAll(col?.Items, token).ConfigureAwait(false);
        return col;
    }

    /// <inheritdoc />
    public Task<ClassCollectionModel?> GetDirectCreationClasses(string applicationId, CancellationToken token = default)
        => Run(api => api.DirectCreationClasses(applicationId, Language), token);

    /// <inheritdoc />
    public Task<ClassModel?> GetClass(string classId, CancellationToken token = default)
        => Cached(classId, api => api.ClassesGet2(classId, Language), token);

    /// <inheritdoc />
    public Task<ClassAccessRights?> GetAccessRights(string classId, CancellationToken token = default)
        => Run(api => api.AccessRights(classId), token);

    /// <inheritdoc />
    public async Task<AttributeCollectionModel?> GetAttributes(string classId, CancellationToken token = default)
    {
        var col = await Run(api => api.Attributes(classId, Language), token).ConfigureAwait(false);
        await CacheAll(col?.Items, token).ConfigureAwait(false);
        return col;
    }

    /// <inheritdoc />
    public async Task<AttributeModel?> GetAttribute(string attributeId, string classId, CancellationToken token = default)
    {
        // There is no get-by-id endpoint for attributes.
        if (Cache.TryGetValue(attributeId, out AttributeModel? cached, CachePrefix))
            return cached;
        var col = await GetAttributes(classId, token).ConfigureAwait(false);
        return col?.Items.FirstOrDefault(a => a.Id == attributeId);
    }

    /// <inheritdoc />
    public async Task<FilterCollectionModel?> GetFilters(string classId, CancellationToken token = default)
    {
        var col = await Run(api => api.FiltersGet(classId, Language), token).ConfigureAwait(false);
        // The list does not say which class the filters belong to.
        foreach (var filter in col?.Items ?? [])
            filter.ClassId ??= classId;
        return col;
    }

    /// <inheritdoc />
    public async Task<FilterModel?> GetFilter(string filterId, CancellationToken token = default)
    {
        var filter = await Run(api => api.FiltersGet2(filterId, Language), token).ConfigureAwait(false);
        // The details carry no id; keep the one asked for.
        if (filter is not null && string.IsNullOrEmpty(filter.Id))
            filter.Id = filterId;
        return filter;
    }

    /// <inheritdoc />
    public Task<FilterBarCollectionModel?> GetFilterBars(string applicationId, CancellationToken token = default)
        => Run(api => api.FilterBars(applicationId, Language), token);

    /// <inheritdoc />
    public Task<FilterBarItemCollectionModel?> GetFilterBarItems(string filterBarId, CancellationToken token = default)
        => Run(api => api.FilterBarItems(filterBarId, Language), token);

    /// <inheritdoc />
    public Task<DataSetModel?> GetDataSet(string dataSetId, CancellationToken token = default)
        => Run(api => api.DatasetsGet(dataSetId), token);

    /// <inheritdoc />
    public Task<DataSetValueCollectionModel?> GetDataSetValues(string dataSetId, string? parentValue = null, CancellationToken token = default)
        => Run(api => api.Values(dataSetId, parentValue, Language), token);

    /// <inheritdoc />
    public Task<DataSetValueCollectionModel?> QueryDataSet(string dataSetId, FilterDataSetModelV2 query, CancellationToken token = default)
        => PostThenGet(api => api.FilterQueriesPost(dataSetId, query, Language, null),
            (api, queryId) => api.FilterQueriesGet(dataSetId, queryId, Language, null), token);

    /// <inheritdoc />
    public Task<DataSetValueCollectionModel?> QueryFilterDataSet(string filterId, string dataSetId, FilterDataSetModel query, CancellationToken token = default)
        => PostThenGet(api => api.FilterDataSetQueriesPost(filterId, dataSetId, query, Language, null),
            (api, queryId) => api.FilterDataSetQueriesGet(queryId, Language, null), token);

    /// <inheritdoc />
    public Task<ObjectResultModel?> GetObject(string key, CancellationToken token = default)
        => Run(api => api.ObjectsGet(key, Language), token);

    /// <inheritdoc />
    public Task<ObjectResultKeyModel?> CreateObject(string classId, ObjectCreateModel model, CancellationToken token = default)
        => Validated(() => Run(api => api.ObjectsPost(classId, model, Language), token));

    /// <inheritdoc />
    public Task<bool> UpdateObject(string key, ObjectUpdateModel model, CancellationToken token = default)
        => Validated(() => Run(api => api.ObjectsPatch(key, model), token));

    /// <inheritdoc />
    public Task<bool> DeleteObject(string key, CancellationToken token = default)
        => Validated(() => Run(api => api.ObjectsDelete(key), token));

    /// <inheritdoc />
    public Task<ObjectResultModel?> GetViewData(string key, ObjectQueryModel query, CancellationToken token = default)
        => PostThenGet(api => api.ViewDataPost(key, query, Language),
            (api, queryId) => api.ViewDataGet(key, queryId, Language), token);

    /// <inheritdoc />
    public Task<FilterResultCollectionModel?> QueryObjects(DynamicFilterModelV2 query, CancellationToken token = default)
        => PostThenGet(api => api.ObjectQueriesPost2(query, Language, null),
            (api, queryId) => api.ObjectQueriesGet2(queryId, Language, null), token);

    /// <inheritdoc />
    public Task<FilterResultCollectionModel?> ExecuteFilter(ExecuteFilterSettingsModelV2 query, CancellationToken token = default)
        => PostThenGet(api => api.FilterQueriesPost2(query, Language, null),
            (api, queryId) => api.ObjectQueriesGet2(queryId, Language, null), token);

    /// <inheritdoc />
    public Task<SettingModel?> GetUserSetting(ObjectType objectType, string objectKey, string settingType, CancellationToken token = default)
        => Run(api => api.UserSettingsGet(objectType, objectKey, settingType), token);

    /// <inheritdoc />
    public Task<bool> SetUserSetting(ObjectType objectType, string objectKey, string settingType, string? value, CancellationToken token = default)
        => Run(api => api.UserSettingsPut(objectType, objectKey, settingType, new SettingModel { Setting = value }), token);
}
