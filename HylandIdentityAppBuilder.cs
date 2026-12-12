using HyRest.Cache;
using HyRest.Hyland.IdentityAdministration;
using HyRest.OnBase.ApiServices;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HyRest;

public class HylandIdentityAppBuilder
{
    public IServiceCollection ServiceCollection { get; set; }
    internal IServiceProvider? Services { get; set; }
    private IAuthenticationCredentials? _authCredentials { get; set; }
    private HylandClientOptions _options { get; set; }
    public HylandIdentity Build()
    {
        RegisterAppServices(ServiceCollection, _options);
        Services = ServiceCollection.BuildServiceProvider();
        return Services.GetRequiredService<HylandIdentity>();
    }
    /// <summary>
    /// Starts building an Identity Server administration app that signs in with client credentials.
    /// </summary>
    /// <param name="options">The server URLs and client settings.</param>
    /// <param name="credentials">The client credentials; when omitted, register an <see cref="IHylandAuthClient"/> yourself.</param>
    /// <param name="serviceCollection">A container to register into; a new one when omitted.</param>
    public HylandIdentityAppBuilder(HylandClientOptions options, IdentityAdminCredentials? credentials = null, IServiceCollection? serviceCollection = null)
    {
        _authCredentials = credentials;
        ServiceCollection = serviceCollection ?? new ServiceCollection();
        _options = options;
        if (_authCredentials != null)
        {
            IdentityAdminClientFactory.RegisterCredentialAuthServices(ServiceCollection, _options, _authCredentials);
        }        
    }
    public static void RegisterAppServices(IServiceCollection sc, HylandClientOptions options)
    {
        sc.AddSingleton(options);
        sc.AddSingleton<IdentityAdminClientFactory>();
        sc.AddSingleton<IdentityAdminService>();
        sc.AddSingleton<HylandIdentity>();        
    }
}
