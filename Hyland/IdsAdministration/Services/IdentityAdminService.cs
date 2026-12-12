using Microsoft.Extensions.Logging;

namespace HyRest.Hyland.IdentityAdministration;

public class IdentityAdminService : HylandService<IHylandIdentityServiceAdministrationAPI>, IIdentityAdminService
{
    private const string DefaultVersion = "1";

    public IdentityAdminService(IdentityAdminClientFactory hylandClientFactory, ILogger<IdentityAdminService> logger)
        : base(hylandClientFactory, logger)
    {

    }
    public Task<ICollection<string>?> ListAdminUsersAsync(string tenantId, string version = DefaultVersion)
        => Run(api => api.AdminsGet(tenantId, version));

    public Task AddAdminUserAsync(string tenantId, AdministrativeUserRequestModel body, string version = DefaultVersion)
        => Run(api => api.AdminsPost(tenantId, version, body));

    public Task RemoveAdminUserAsync(string tenantId, string username, string version = DefaultVersion)
        => Run(api => api.AdminsDelete(tenantId, username, version));

    public Task<ICollection<ApiResource>?> ListApiResourcesAsync(string tenantId, string version = DefaultVersion)
        => Run(api => api.ApiresourcesGet(tenantId, version));

    public Task<ApiResource?> CreateApiResourceAsync(string tenantId, CreateModifyApiResource body, string version = DefaultVersion)
        => Run(api => api.ApiresourcesPost(tenantId, version, body));

    public Task<ApiResource?> GetApiResourceAsync(string tenantId, string apiResourceId, string version = DefaultVersion)
        => Run(api => api.ApiresourcesGet2(tenantId, apiResourceId, version));

    public Task<ApiResource?> UpdateApiResourceAsync(string tenantId, string apiResourceId, CreateModifyApiResource body, string version = DefaultVersion)
        => Run(api => api.ApiresourcesPut(tenantId, apiResourceId, version, body));

    public Task DeleteApiResourceAsync(string tenantId, string apiResourceId, string version = DefaultVersion)
        => Run(api => api.ApiresourcesDelete(tenantId, apiResourceId, version));

    public Task<ICollection<IdNamePair>?> ListClientsAsync(string tenantId, string version = DefaultVersion)
        => Run(api => api.ClientsGet(tenantId, version));

    public Task<Client?> CreateClientAsync(string tenantId, CreateModifyClient body, string version = DefaultVersion)
        => Run(api => api.ClientsPost(tenantId, version, body));

    public Task<Client?> GetClientAsync(string tenantId, string clientId, string version = DefaultVersion)
        => Run(api => api.ClientsGet2(tenantId, clientId, version));

    public Task<Client?> UpdateClientAsync(string tenantId, string clientId, CreateModifyClient body, string version = DefaultVersion)
        => Run(api => api.ClientsPut(tenantId, clientId, version, body));

    public Task DeleteClientAsync(string tenantId, string clientId, string version = DefaultVersion)
        => Run(api => api.ClientsDelete(tenantId, clientId, version));

    public Task<ClientSecret?> CreateClientSecretAsync(string tenantId, ClientSecret body, string version = DefaultVersion)
        => Run(api => api.Secret(version, tenantId, body));
    public Task<ICollection<IdNamePair>?> ListProvidersAsync(string tenantId, string version = DefaultVersion)
        => Run(api => api.ProvidersGet(tenantId, version));

    public Task<object?> CreateProviderAsync(string tenantId, object body, string version = DefaultVersion)
        => Run(api => api.ProvidersPost(tenantId, version, body));

    public Task<object?> GetProviderAsync(string tenantId, string providerId, string version = DefaultVersion)
        => Run(api => api.ProvidersGet2(tenantId, providerId, version));

    public Task<object?> UpdateProviderAsync(string tenantId, string providerId, object body, string version = DefaultVersion)
        => Run(api => api.ProvidersPut(tenantId, providerId, version, body));

    public Task DeleteProviderAsync(string tenantId, string providerId, string version = DefaultVersion)
        => Run(api => api.ProvidersDelete(tenantId, providerId, version));
    public Task<ICollection<IdNamePair>?> ListTenantsAsync(string version = DefaultVersion)
        => Run(api => api.TenantsGet(version));

    public Task<TenantModel?> GetTenantAsync(string tenantId, string version = DefaultVersion)
        => Run(api => api.TenantsGet2(tenantId, version));

    public Task<TenantModel?> CreateTenantAsync(CreateModifyTenant body, string version = DefaultVersion)
        => Run(api => api.TenantsPost(version, body));

    public Task<TenantModel?> UpdateTenantAsync(string tenantId, CreateModifyTenant body, string version = DefaultVersion)
        => Run(api => api.TenantsPut(tenantId, version, body));

    public Task DeleteTenantAsync(string tenantId, string version = DefaultVersion)
        => Run(api => api.TenantsDelete(tenantId, version));
}