using System.Text.Json;
using System.Text.Json.Nodes;
using HyRest.Cache;
using HyRest.OnBase.ApiServices;
using HyRest.Utilities;
using Microsoft.Extensions.Logging;
using Refit;
using static HyRest.OnBase.ApiServices.IOnBaseAdministrationService;

namespace HyRest.OnBase.Administration;

/// <summary>Calls the OnBase Administration REST API.</summary>
/// <remarks>
/// Nothing is cached: administration reads always reach the server. List methods read every page, using
/// <see cref="IOnBaseAdministrationService.PageSize"/> items per request.
/// </remarks>
public class OnBaseAdministrationService : OnBaseService<IOnBaseAdministrationAPI>, IOnBaseAdministrationService
{
    /// <summary>Created by dependency injection.</summary>
    public OnBaseAdministrationService(OnBaseAppCache cache, OnBaseClientFactory hylandClientFactory, ILogger<OnBaseAdministrationService> logger)
        : base(cache, hylandClientFactory, logger)
    {
    }

    /// <summary>
    /// Reads a paged list. Each page asks for <see cref="IOnBaseAdministrationService.PageSize"/> items after the
    /// last name of the previous page, until a page comes back short.
    /// </summary>
    private async Task<TCol?> AllPages<TCol, TItem>(Func<IOnBaseAdministrationAPI, string?, Task<ApiResponse<TCol>>> page, CancellationToken token)
        where TCol : OnBaseItemTypeCollection<TItem>
        where TItem : IOnBaseItemType
    {
        TCol? first = null;
        var items = new List<TItem>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        string? lastValue = null;
        while (true)
        {
            var current = lastValue;
            var col = await Run(api => page(api, current), token).ConfigureAwait(false);
            if (col is null)
                return first;
            first ??= col;
            var pageItems = col.Items;
            var added = 0;
            foreach (var item in pageItems)
            {
                if (item.Id is null || seen.Add(item.Id))
                {
                    items.Add(item);
                    added++;
                }
            }
            // Stop on a short page, or if the server ignored lastValue and sent nothing new.
            if (pageItems.Count < PageSize || added == 0)
                break;
            var next = pageItems.Last().Name;
            if (string.IsNullOrEmpty(next) || next == lastValue)
                break;
            lastValue = next;
        }
        first.Items = items;
        return first;
    }

    /// <summary>Reads an EVM list, which the spec leaves untyped: either a bare array or an object with <c>items</c>.</summary>
    internal static IReadOnlyList<T> ReadItems<T>(JsonNode? node)
    {
        var array = node switch
        {
            JsonArray a => a,
            JsonObject o when o.TryGetPropertyValue("items", out var items) && items is JsonArray a => a,
            JsonObject o when o.FirstOrDefault(p => string.Equals(p.Key, "items", StringComparison.OrdinalIgnoreCase)).Value is JsonArray a => a,
            _ => null
        };
        if (array is null)
            return [];
        return array.Deserialize<List<T>>(JsonUtility.ApiOptions) ?? [];
    }

    // ---- Health ----

    /// <inheritdoc />
    public Task<bool> HealthCheck(CancellationToken token = default)
        => Run(api => api.Healthcheck(), token);

    // ---- Users ----

    /// <inheritdoc />
    public Task<UserCollectionModel?> GetUsers(bool? serviceAccount = null, CancellationToken token = default)
        => AllPages<UserCollectionModel, UserModel>((api, last) => api.UsersGet(null, serviceAccount, PageSize, last), token);

    /// <inheritdoc />
    public Task<UserCollectionModel?> GetUsersByIds(IEnumerable<string> ids, CancellationToken token = default)
        => Run(api => api.UsersGet(ids.ToList()), token);

    /// <inheritdoc />
    public async Task<UserModel?> GetUser(string identifier, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(identifier);
        if (long.TryParse(identifier, out _))
            return await Run(api => api.UsersGet2(identifier), token).ConfigureAwait(false);
        var users = await GetUsers(token: token).ConfigureAwait(false);
        var match = users?.Items.FirstOrDefault(u => string.Equals(u.Name, identifier, StringComparison.OrdinalIgnoreCase));
        return match is null ? null : await Run(api => api.UsersGet2(match.Id), token).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<UserModel?> CreateUser(UserPOSTModel user, CancellationToken token = default)
        => Run(api => api.UsersPost(user), token);

    /// <inheritdoc />
    public Task<UserModel?> UpdateUser(string userId, UserModel user, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.UsersPut(userId, user, contentHash), token);

    /// <inheritdoc />
    public Task<bool> ChangePassword(string userId, UserPasswordModel password, CancellationToken token = default)
        => Run(api => api.ChangePassword(userId, password), token);

    /// <inheritdoc />
    public Task<UserPermissions?> GetMyPermissions(CancellationToken token = default)
        => Run(api => api.Permissions(), token);

    /// <inheritdoc />
    public Task<UserSecurityKeywordCollection?> GetUserSecurityKeywords(string userId, CancellationToken token = default)
        => Run(api => api.SecurityKeywords(userId), token);

    /// <inheritdoc />
    public Task<UserGroupUserAssignmentCollectionModel?> GetUserGroupMemberships(string? userGroupId = null, string? userId = null, CancellationToken token = default)
        => Run(api => api.UserGroupsGet4(userGroupId, userId), token);

    /// <inheritdoc />
    public Task<UserGroupUserAssignmentCollectionModel?> SetUserGroupMemberships(IEnumerable<UserGroupUserAssignmentModel> assignments, string? userGroupId = null, string? userId = null, CancellationToken token = default)
        => Run(api => api.UserGroupsPut2(assignments.ToList(), userGroupId, userId), token);

    // ---- User groups ----

    /// <inheritdoc />
    public Task<UserGroupCollectionModel?> GetUserGroups(CancellationToken token = default)
        => AllPages<UserGroupCollectionModel, UserGroupModel>((api, last) => api.UserGroupsGet2(null, PageSize, last), token);

    /// <inheritdoc />
    public async Task<UserGroupModel?> GetUserGroup(string identifier, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(identifier);
        if (long.TryParse(identifier, out _))
            return await Run(api => api.UserGroupsGet3(identifier), token).ConfigureAwait(false);
        var groups = await GetUserGroups(token).ConfigureAwait(false);
        var match = groups?.Items.FirstOrDefault(g => string.Equals(g.Name, identifier, StringComparison.OrdinalIgnoreCase));
        return match is null ? null : await Run(api => api.UserGroupsGet3(match.Id), token).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<UserGroupModel?> CreateUserGroup(UserGroupPOST userGroup, CancellationToken token = default)
        => Run(api => api.UserGroupsPost(userGroup), token);

    /// <inheritdoc />
    public Task<UserGroupModel?> UpdateUserGroup(string userGroupId, UserGroupModel userGroup, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.UserGroupsPut(userGroupId, userGroup, contentHash), token);

    /// <inheritdoc />
    public Task<UserGroupPrivilegesModel?> GetPrivileges(string userGroupId, CancellationToken token = default)
        => Run(api => api.PrivilegesGet(userGroupId), token);

    /// <inheritdoc />
    public Task<UserGroupPrivilegesModel?> UpdatePrivileges(string userGroupId, UserGroupPrivilegesModel privileges, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.PrivilegesPut(userGroupId, privileges, contentHash), token);

    /// <inheritdoc />
    public Task<UserGroupConfigurationRightsModel?> GetConfigurationRights(string userGroupId, CancellationToken token = default)
        => Run(api => api.ConfigurationRightsGet(userGroupId), token);

    /// <inheritdoc />
    public Task<UserGroupConfigurationRightsModel?> UpdateConfigurationRights(string userGroupId, UserGroupConfigurationRightsModel rights, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.ConfigurationRightsPut(userGroupId, rights, contentHash), token);

    /// <inheritdoc />
    public Task<UserGroupProductRightsModel?> GetProductRights(string userGroupId, CancellationToken token = default)
        => Run(api => api.ProductRightsGet(userGroupId), token);

    /// <inheritdoc />
    public Task<UserGroupProductRightsModel?> UpdateProductRights(string userGroupId, UserGroupProductRightsModel rights, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.ProductRightsPut(userGroupId, rights, contentHash), token);

    /// <inheritdoc />
    public Task<UserGroupSecurityKeywordCollection?> GetUserGroupSecurityKeywords(string userGroupId, CancellationToken token = default)
        => Run(api => api.SecurityKeywords2(userGroupId), token);

    /// <inheritdoc />
    public Task<UserGroupDocumentTypeAssignmentCollection?> GetDocumentTypeRights(string? userGroupId = null, string? documentTypeId = null, CancellationToken token = default)
        => Run(api => api.UserGroupsGet5(userGroupId, documentTypeId), token);

    /// <inheritdoc />
    public Task<UserGroupDocumentTypeAssignmentCollection?> SetDocumentTypeRights(IEnumerable<UserGroupDocumentTypeAssignment> assignments, string? userGroupId = null, string? documentTypeId = null, CancellationToken token = default)
        => Run(api => api.UserGroupsPut3(assignments.ToList(), userGroupId, documentTypeId), token);

    /// <inheritdoc />
    public Task<UserGroupDocumentTypeGroupAssignmentCollection?> GetDocumentTypeGroupRights(string? userGroupId = null, string? documentTypeGroupId = null, CancellationToken token = default)
        => Run(api => api.UserGroupsGet(userGroupId, documentTypeGroupId), token);

    /// <inheritdoc />
    public Task<UserGroupDocumentTypeGroupAssignmentCollection?> SetDocumentTypeGroupRights(string documentTypeGroupId, IEnumerable<UserGroupDocumentTypeGroupAssignment> assignments, CancellationToken token = default)
    {
        var body = new UserGroupDocumentTypeGroupAssignmentCollection { Items = assignments.ToList() };
        return Run(api => api.UserGroups(documentTypeGroupId, body), token);
    }

    // ---- Password policies ----

    /// <inheritdoc />
    public Task<PasswordPolicyCollectionModel?> GetPasswordPolicies(CancellationToken token = default)
        => AllPages<PasswordPolicyCollectionModel, PasswordPolicyModel>((api, last) => api.PasswordPoliciesGet(null, PageSize, last), token);

    /// <inheritdoc />
    public Task<PasswordPolicyModel?> GetPasswordPolicy(string passwordPolicyId, CancellationToken token = default)
        => Run(api => api.PasswordPoliciesGet2(passwordPolicyId), token);

    /// <inheritdoc />
    public Task<PasswordPolicyModel?> CreatePasswordPolicy(PasswordPolicyModel policy, CancellationToken token = default)
        => Run(api => api.PasswordPoliciesPost(policy), token);

    /// <inheritdoc />
    public Task<PasswordPolicyModel?> UpdatePasswordPolicy(string passwordPolicyId, PasswordPolicyModel policy, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.PasswordPoliciesPut2(passwordPolicyId, policy, contentHash), token);

    /// <inheritdoc />
    public Task<PasswordPolicyCollectionModel?> UpdatePasswordPolicies(PasswordPolicyCollectionModel policies, CancellationToken token = default)
        => Run(api => api.PasswordPoliciesPut(policies), token);

    /// <inheritdoc />
    public Task<bool> SetDefaultPasswordPolicy(int passwordPolicyId, CancellationToken token = default)
        => Run(api => api.DefaultPasswordPolicy(passwordPolicyId), token);

    // ---- Document types ----

    /// <inheritdoc />
    public Task<DocumentTypeCollectionModel?> GetDocumentTypes(CancellationToken token = default)
        => AllPages<DocumentTypeCollectionModel, DocumentTypeModel>((api, last) => api.DocumentTypesGet(null, PageSize, last), token);

    /// <inheritdoc />
    public Task<DocumentTypeModel?> GetDocumentType(string documentTypeId, CancellationToken token = default)
        => Run(api => api.DocumentTypesGet2(documentTypeId), token);

    /// <inheritdoc />
    public Task<DocumentTypeModel?> CreateDocumentType(DocumentTypePOST documentType, CancellationToken token = default)
        => Run(api => api.DocumentTypesPost(documentType), token);

    /// <inheritdoc />
    public Task<DocumentTypeModel?> UpdateDocumentType(string documentTypeId, DocumentTypeModel documentType, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.DocumentTypesPut(documentTypeId, documentType, contentHash), token);

    /// <inheritdoc />
    public Task<DocumentTypeModel?> PatchDocumentType(string documentTypeId, IEnumerable<PatchCommand> commands, CancellationToken token = default)
        => Run(api => api.DocumentTypesPatch(documentTypeId, commands.ToList()), token);

    /// <inheritdoc />
    public Task<DocumentTypeKeywordTypeAssignmentCollection?> GetDocumentTypeKeywordTypes(string documentTypeId, CancellationToken token = default)
        => Run(api => api.DocumentTypeKeywordTypesGet(documentTypeId), token);

    /// <inheritdoc />
    public Task<DocumentTypeKeywordTypeAssignmentCollection?> SetDocumentTypeKeywordTypes(string documentTypeId, IEnumerable<DocumentTypeKeywordTypeAssignment> assignments, CancellationToken token = default)
        => Run(api => api.KeywordTypesPut2(documentTypeId, assignments.ToList()), token);

    /// <inheritdoc />
    public Task<DocumentTypeKeywordTypeAssignmentCollection?> GetKeywordTypeAssignments(string? keywordTypeId = null, string? documentTypeId = null, CancellationToken token = default)
        => Run(api => api.KeywordTypesGet4(keywordTypeId, documentTypeId), token);

    /// <inheritdoc />
    public Task<DocumentTypeKeywordTypeGroupAssignmentCollection?> GetKeywordTypeGroupAssignments(string? keywordTypeGroupId = null, string? documentTypeId = null, CancellationToken token = default)
        => Run(api => api.KeywordTypeGroupsGet4(keywordTypeGroupId, documentTypeId), token);

    // ---- Document type groups ----

    /// <inheritdoc />
    public Task<DocumentTypeGroupCollectionModel?> GetDocumentTypeGroups(CancellationToken token = default)
        => AllPages<DocumentTypeGroupCollectionModel, DocumentTypeGroupModel>((api, last) => api.DocumentTypeGroupsGet(null, PageSize, last), token);

    /// <inheritdoc />
    public Task<DocumentTypeGroupModel?> GetDocumentTypeGroup(string documentTypeGroupId, CancellationToken token = default)
        => Run(api => api.DocumentTypeGroupsGet2(documentTypeGroupId), token);

    /// <inheritdoc />
    public Task<DocumentTypeGroupModel?> CreateDocumentTypeGroup(DocumentTypeGroupPOST documentTypeGroup, CancellationToken token = default)
        => Run(api => api.DocumentTypeGroupsPost(documentTypeGroup), token);

    /// <inheritdoc />
    public Task<DocumentTypeGroupModel?> UpdateDocumentTypeGroup(string documentTypeGroupId, DocumentTypeGroupModel documentTypeGroup, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.DocumentTypeGroupsPut(documentTypeGroupId, documentTypeGroup, contentHash), token);

    /// <inheritdoc />
    public Task<DocumentTypeGroupModel?> PatchDocumentTypeGroup(string documentTypeGroupId, IEnumerable<PatchCommand> commands, CancellationToken token = default)
        => Run(api => api.DocumentTypeGroupsPatch(documentTypeGroupId, commands.ToList()), token);

    // ---- Keyword types ----

    /// <inheritdoc />
    public Task<KeywordTypeCollectionModel?> GetKeywordTypes(CancellationToken token = default)
        => AllPages<KeywordTypeCollectionModel, KeywordTypeModel>((api, last) => api.KeywordTypesGet(null, PageSize, last), token);

    /// <inheritdoc />
    public Task<KeywordTypeModel?> GetKeywordType(string keywordTypeId, CancellationToken token = default)
        => Run(api => api.KeywordTypesGet2(keywordTypeId), token);

    /// <inheritdoc />
    public Task<KeywordTypeModel?> CreateKeywordType(KeywordTypeModel keywordType, CancellationToken token = default)
        => Run(api => api.KeywordTypesPost(keywordType), token);

    /// <inheritdoc />
    public Task<KeywordTypeModel?> UpdateKeywordType(string keywordTypeId, KeywordTypeModel keywordType, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.KeywordTypesPut(keywordTypeId, keywordType, contentHash), token);

    /// <inheritdoc />
    public Task<KeywordTypeModel?> PatchKeywordType(string keywordTypeId, IEnumerable<PatchCommand> commands, CancellationToken token = default)
        => Run(api => api.KeywordTypesPatch(keywordTypeId, commands.ToList()), token);

    /// <inheritdoc />
    public Task<KeywordDatasetCollectionModel?> GetDataset(string keywordTypeId, CancellationToken token = default)
        => Run(api => api.DatasetGet(keywordTypeId), token);

    /// <inheritdoc />
    public Task<KeywordDatasetCollectionModel?> SetDataset(string keywordTypeId, IEnumerable<KeywordDatasetValueModel> values, CancellationToken token = default)
        => Run(api => api.DatasetPut(keywordTypeId, values.ToList()), token);

    // ---- Keyword type groups ----

    /// <inheritdoc />
    public Task<KeywordTypeGroupCollectionModel?> GetKeywordTypeGroups(CancellationToken token = default)
        => AllPages<KeywordTypeGroupCollectionModel, KeywordTypeGroupModel>((api, last) => api.KeywordTypeGroupsGet(null, PageSize, last), token);

    /// <inheritdoc />
    public Task<KeywordTypeGroupModel?> GetKeywordTypeGroup(string keywordTypeGroupId, CancellationToken token = default)
        => Run(api => api.KeywordTypeGroupsGet2(keywordTypeGroupId), token);

    /// <inheritdoc />
    public Task<KeywordTypeGroupModel?> CreateKeywordTypeGroup(KeywordTypeGroupPOST keywordTypeGroup, CancellationToken token = default)
        => Run(api => api.KeywordTypeGroupsPost(keywordTypeGroup), token);

    /// <inheritdoc />
    public Task<KeywordTypeGroupModel?> UpdateKeywordTypeGroup(string keywordTypeGroupId, KeywordTypeGroupModel keywordTypeGroup, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.KeywordTypeGroupsPut(keywordTypeGroupId, keywordTypeGroup, contentHash), token);

    /// <inheritdoc />
    public Task<KeywordTypeKeywordTypeGroupsCollectionRetrieval?> GetKeywordTypeGroupMembers(string? keywordTypeGroupId = null, string? keywordTypeId = null, CancellationToken token = default)
        => Run(api => api.KeywordTypeGroupsGet3(keywordTypeGroupId, keywordTypeId), token);

    /// <inheritdoc />
    public Task<KeywordTypeKeywordTypeGroupCollectionAssignment?> SetKeywordTypeGroupMembers(string keywordTypeGroupId, IEnumerable<KeywordTypeKeywordTypeGroupAssignment> members, CancellationToken token = default)
        => Run(api => api.KeywordTypes(keywordTypeGroupId, members.ToList()), token);

    // ---- File types ----

    /// <inheritdoc />
    public Task<FileTypeCollectionModel?> GetFileTypes(CancellationToken token = default)
        => AllPages<FileTypeCollectionModel, FileTypeModel>((api, last) => api.FileTypesGet(null, PageSize, last), token);

    /// <inheritdoc />
    public Task<FileTypeModel?> GetFileType(string fileTypeId, CancellationToken token = default)
        => Run(api => api.FileTypesGet2(fileTypeId), token);

    /// <inheritdoc />
    public Task<FileTypeModel?> CreateFileType(FileTypeModel fileType, CancellationToken token = default)
        => Run(api => api.FileTypesPost(fileType), token);

    /// <inheritdoc />
    public Task<FileTypeModel?> UpdateFileType(string fileTypeId, FileTypeModel fileType, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.FileTypesPut(fileTypeId, fileType, contentHash), token);

    /// <inheritdoc />
    public Task<FileTypeModel?> PatchFileType(string fileTypeId, IEnumerable<PatchCommand> commands, CancellationToken token = default)
        => Run(api => api.FileTypesPatch(fileTypeId, commands.ToList()), token);

    /// <inheritdoc />
    public Task<bool> DeleteFileType(string fileTypeId, CancellationToken token = default)
        => Run(api => api.FileTypesDelete(fileTypeId), token);

    /// <inheritdoc />
    public Task<DisplayTypeWithValuesCollectionModel?> GetDisplayTypes(CancellationToken token = default)
        => Run(api => api.DisplayTypes(), token);

    // ---- Disk groups ----

    /// <inheritdoc />
    public Task<DiskGroupCollectionModel?> GetDiskGroups(IEnumerable<string>? types = null, IEnumerable<string>? ids = null, CancellationToken token = default)
        => Run(api => api.DiskGroups(types?.ToList(), ids?.ToList()), token);

    // ---- Change events ----

    /// <inheritdoc />
    public Task<ChangeEventCollection?> GetChangeEvents(string? before = null, string? after = null, string? authorId = null, string? itemType = null,
        string? itemName = null, string? itemId = null, ChangeType? changeType = null, CancellationToken token = default)
        => Run(api => api.ChangeEvents(before, after, authorId, itemType, itemName, itemId, changeType), token);

    /// <inheritdoc />
    public Task<PropertyDescription?> GetChangeTypes(CancellationToken token = default)
        => Run(api => api.ChangeType(), token);

    /// <inheritdoc />
    public Task<PropertyDescription?> GetChangeSources(CancellationToken token = default)
        => Run(api => api.ChangeSource(), token);

    /// <inheritdoc />
    public Task<PropertyDescription?> GetChangeItemTypes(CancellationToken token = default)
        => Run(api => api.ItemType(), token);

    // ---- System ----

    /// <inheritdoc />
    public Task<SystemSettingCollectionModel?> GetSystemSettings(CancellationToken token = default)
        => Run(api => api.SystemSettingsGet(), token);

    /// <inheritdoc />
    public Task<SystemSettingModel?> PatchSystemSettings(IEnumerable<PatchCommand> commands, CancellationToken token = default)
        => Run(api => api.SystemSettingsPatch(commands.ToList()), token);

    /// <inheritdoc />
    public Task<SystemInformationModel?> GetSystemInformation(CancellationToken token = default)
        => Run(api => api.SystemInformation(), token);

    // ---- Environment Value Management (EVM) ----

    /// <inheritdoc />
    public async Task<IReadOnlyList<EvConfigType>?> GetEvConfigTypes(CancellationToken token = default)
    {
        var node = await Run(api => api.EvConfigTypes(), token).ConfigureAwait(false);
        return node is null ? null : ReadItems<EvConfigType>(node);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SourceValue>?> GetSourceValues(string configurationTypeId, CancellationToken token = default)
    {
        var node = await Run(api => api.SourceValues(configurationTypeId), token).ConfigureAwait(false);
        return node is null ? null : ReadItems<SourceValue>(node);
    }

    /// <inheritdoc />
    public Task<ValueSetCollectionModel?> GetValueSets(CancellationToken token = default)
        => Run(api => api.ValueSetsGet(), token);

    /// <inheritdoc />
    public Task<ValueSetModel?> CreateValueSet(ValueSetModel valueSet, CancellationToken token = default)
        => Run(api => api.ValueSetsPost(valueSet), token);

    /// <inheritdoc />
    public Task<ValueSetModel?> UpdateValueSet(string valueSetId, ValueSetModel valueSet, CancellationToken token = default)
        => Run(api => api.ValueSetsPut(valueSetId, valueSet), token);

    /// <inheritdoc />
    public Task<bool> DeleteValueSet(string valueSetId, CancellationToken token = default)
        => Run(api => api.ValueSetsDelete(valueSetId), token);

    /// <inheritdoc />
    public Task<DestinationValueCollectionModel?> GetDestinationValues(string valueSetId, CancellationToken token = default)
        => Run(api => api.DestinationValuesGet(valueSetId), token);

    /// <inheritdoc />
    public Task<DestinationValueModel?> CreateDestinationValue(DestinationValueModel value, CancellationToken token = default)
        => Run(api => api.DestinationValuesPost(value), token);

    /// <inheritdoc />
    public Task<DestinationValueModel?> UpdateDestinationValue(string destinationValueId, DestinationValueModel value, CancellationToken token = default)
        => Run(api => api.DestinationValuesPut(destinationValueId, value), token);

    /// <inheritdoc />
    public Task<bool> DeleteDestinationValue(string destinationValueId, CancellationToken token = default)
        => Run(api => api.DestinationValuesDelete(destinationValueId), token);

    // ---- Insight Discovery ----

    /// <inheritdoc />
    public Task<InsightDiscoverySysteminformationModel?> GetInsightSystemInfo(CancellationToken token = default)
        => Run(api => api.SystemInfoGet(), token);

    /// <inheritdoc />
    public Task<InsightDiscoverySysteminformationModel?> CreateInsightSystemInfo(InsightDiscoverySysteminformationModel info, CancellationToken token = default)
        => Run(api => api.SystemInfoPost(info), token);

    /// <inheritdoc />
    public Task<InsightDiscoverySysteminformationModel?> UpdateInsightSystemInfo(InsightDiscoverySysteminformationModel info, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.SystemInfoPut(info, contentHash), token);

    /// <inheritdoc />
    public Task<InsightDiscoveryCollectionCollection?> GetInsightCollections(CancellationToken token = default)
        => Run(api => api.CollectionsGet2(), token);

    /// <inheritdoc />
    public Task<InsightDiscoveryCollection?> GetInsightCollection(string insightCollectionId, CancellationToken token = default)
        => Run(api => api.CollectionsGet(insightCollectionId), token);

    /// <inheritdoc />
    public Task<InsightDiscoveryCollection?> CreateInsightCollection(InsightDiscoveryCollection collection, CancellationToken token = default)
        => Run(api => api.CollectionsPost(collection), token);

    /// <inheritdoc />
    public Task<InsightDiscoveryCollection?> UpdateInsightCollection(string insightCollectionId, InsightDiscoveryCollection collection, string? contentHash = null, CancellationToken token = default)
        => Run(api => api.CollectionsPut(insightCollectionId, collection, contentHash), token);

    /// <inheritdoc />
    public Task<InsightCollectionDocumentTypeAssignmentCollection?> GetInsightDocumentTypes(string? insightCollectionId = null, string? documentTypeId = null, CancellationToken token = default)
        => Run(api => api.DocumentTypesGet3(insightCollectionId, documentTypeId), token);

    /// <inheritdoc />
    public Task<InsightCollectionDocumentTypeAssignmentCollection?> SetInsightDocumentTypes(IEnumerable<InsightCollectionDocumentTypeAssignment> assignments, string? insightCollectionId = null, string? documentTypeId = null, CancellationToken token = default)
        => Run(api => api.DocumentTypesPut2(assignments.ToList(), insightCollectionId, documentTypeId), token);

    /// <inheritdoc />
    public Task<InsightCollectionKeywordTypeAssignmentCollection?> GetInsightKeywordTypes(string? insightCollectionId = null, string? documentTypeId = null, string? keywordTypeId = null, CancellationToken token = default)
        => Run(api => api.KeywordTypesGet5(insightCollectionId, documentTypeId, keywordTypeId), token);

    /// <inheritdoc />
    public Task<InsightCollectionKeywordTypeAssignmentCollection?> SetInsightKeywordTypes(IEnumerable<InsightCollectionKeywordTypeAssignment> assignments, string? insightCollectionId = null, string? documentTypeId = null, string? keywordTypeId = null, CancellationToken token = default)
        => Run(api => api.KeywordTypesPut3(assignments.ToList(), insightCollectionId, documentTypeId, keywordTypeId), token);

    /// <inheritdoc />
    public Task<InsightCollectionFileTypesAssignmentCollection?> GetInsightFileTypes(string? insightCollectionId = null, string? documentTypeId = null, string? fileTypeId = null, CancellationToken token = default)
        => Run(api => api.FileTypesGet3(insightCollectionId, documentTypeId, fileTypeId), token);

    /// <inheritdoc />
    public Task<InsightCollectionFileTypesAssignmentCollection?> SetInsightFileTypes(IEnumerable<InsightCollectionFileTypesAssignment> assignments, string? insightCollectionId = null, string? documentTypeId = null, string? fileTypeId = null, CancellationToken token = default)
        => Run(api => api.FileTypesPut2(assignments.ToList(), insightCollectionId, documentTypeId, fileTypeId), token);
}
