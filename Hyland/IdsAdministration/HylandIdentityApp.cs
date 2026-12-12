using Microsoft.Extensions.Logging;

namespace HyRest.Hyland.IdentityAdministration;

public class HylandIdentity : HylandIdentityBase
{
    public HylandIdentity(ILogger<HylandIdentity> logger, IdentityAdminClientFactory clientFactory, IdentityAdminService identityService) 
        : base(logger, clientFactory)
    {
        Utilities.SyncBridge.Run(_ => ClientFactory.AuthClient.AuthenticateAsync(), TimeSpan.FromSeconds(ClientOptions.RequestTimeOut));
        Administration = new IdentityAdmin(this, identityService);
    }
    public IdentityAdmin Administration { get; protected set; }
    /// <inheritdoc />
    public override IdentityAdminClientFactory ClientFactory => (IdentityAdminClientFactory)base.ClientFactory;
    /// <inheritdoc />
    public override HylandClientOptions ClientOptions => (HylandClientOptions)base.ClientOptions;
    /// <inheritdoc />
    public override bool IsConnected => ClientFactory.AuthClient.IsAuthenticated;
}
