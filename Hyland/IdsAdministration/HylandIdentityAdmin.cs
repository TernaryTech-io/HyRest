using HyRest.Utilities;

namespace HyRest.Hyland.IdentityAdministration;

public class IdentityAdmin : IdentityAdminBase<IdentityAdminService>, IIdentityAdminModule
{
    private Tenant? _tenant { get; set; }
    public IdentityAdmin(HylandIdentity app, IdentityAdminService service) : base(app, service)
    {
        SyncBridge.Run(_ => GetFirstTenant(), TimeSpan.FromSeconds(App.ClientOptions.RequestTimeOut));
    }
    /// <summary>The Identity app this module belongs to.</summary>
    public new HylandIdentity App => (HylandIdentity)base.App;
    internal Tenant? Tenant
    {
        get
        {
            if (_tenant == null)
                SyncBridge.Run(_ => GetFirstTenant(), TimeSpan.FromSeconds(App.ClientOptions.RequestTimeOut));
            return _tenant;
        }
    }
    public IReadOnlyList<Client> Clients => _tenant?.Clients ?? [];
    public IReadOnlyList<IAuthProvider> Providers => _tenant?.Providers ?? [];
    public IReadOnlyList<string> AdministrativeUsers => _tenant?.AdministrativeUsers ?? []; 
    public IReadOnlyList<string> AdministrativeGroups  => _tenant?.AdministrativeGroups ?? []; 
    public IReadOnlyList<ApiResource> ApiResources => _tenant?.ApiResources ?? []; 
    public IReadOnlyList<string> ManuallyManagedGroups => _tenant?.ManuallyManagedGroups ?? []; 
    public ModifyClientProperties CreateModifyClientProperties(Client client)
        => new ModifyClientProperties(this, client);
    public NewClientProperties CreateNewClientProperties(CreateModifyClient? model = null)
        => new NewClientProperties(this, model);
    public async Task<Client> AddNewClient(NewClientProperties props)
    {
        var tenant = Tenant ?? throw new InvalidOperationException("No tenant is loaded.");
        return await Service.CreateClientAsync(tenant.Id, props.ToModel())
            ?? throw new InvalidOperationException("Identity Server did not return the new client.");
    }
    public async Task<Tenant> AddOrModifyTenant(CreateModifyTenant tenant)
    {
        string? id = Tenant?.Id;
        TenantModel? tenantModel = null;
        if (id == null)
            tenantModel = await Service.CreateTenantAsync(tenant);
        else
            tenantModel = await Service.UpdateTenantAsync(id, tenant);
        if (tenantModel == null)
            throw new InvalidOperationException("Failed to update or create the tenant.");
        return new Tenant(tenantModel);
    }

    private async Task GetFirstTenant()
    {
        var list = await Service.ListTenantsAsync();
        var first = list?.FirstOrDefault();
        if (first?.Id is not { } id)
            return;
        var tenant = await Service.GetTenantAsync(id);
        if (tenant is not null)
            _tenant = new Tenant(tenant);
    }
}
