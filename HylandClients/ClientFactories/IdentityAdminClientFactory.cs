using HyRest.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Refit;

namespace HyRest;

/// <summary>Creates the Refit clients for the Hyland Identity Server administration API.</summary>
public sealed class IdentityAdminClientFactory : IHylandClientFactory
{
    private readonly IHttpClientFactory _factory;
    private readonly IHylandAuthClient _authClient;
    private readonly IHylandApiClient _apiClient;
    private readonly HylandClientOptions _options;

    /// <summary>Created by dependency injection; see <see cref="RegisterCredentialAuthServices"/>.</summary>
    public IdentityAdminClientFactory(IHttpClientFactory factory, IHylandAuthClient authClient, IdentityAdminApiClient apiClient, HylandClientOptions options)
    {
        _factory = factory;
        _authClient = authClient;
        _apiClient = apiClient;
        _options = options;
    }

    /// <summary>
    /// Registers everything needed to call the Identity Server administration API with client credentials.
    /// </summary>
    public static IServiceCollection RegisterCredentialAuthServices(IServiceCollection services, HylandClientOptions options, IAuthenticationCredentials credentials)
    {
        services.AddSingleton(credentials);
        services.TryAddSingleton(options);
        services.AddHttpClient(nameof(HylandCredentialAuthClient), client => client.BaseAddress = new Uri(options.IdsBaseUrl));
        services.TryAddSingleton(sp => (HylandCredentialAuthClient)new HylandCredentialAuthClient(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(HylandCredentialAuthClient))).WithCredentials(credentials));
        services.TryAddSingleton<IHylandAuthClient>(sp => sp.GetRequiredService<HylandCredentialAuthClient>());
        services.TryAddTransient<BearerTokenHandler>();
        services.AddHttpClient<IdentityAdminApiClient>(client => client.BaseAddress = new Uri(options.IdsBaseUrl))
            .AddHttpMessageHandler<BearerTokenHandler>();
        return services;
    }

    /// <inheritdoc />
    public IHylandApiClient ApiClient => _apiClient;

    /// <inheritdoc />
    public IHylandAuthClient AuthClient => _authClient;

    /// <inheritdoc />
    public IHylandClientOptions ClientOptions => _options;

    /// <inheritdoc />
    public TApi CreateClient<TApi>() where TApi : IHylandRestAPI
        => IHylandRestAPI.Get<TApi>(_factory.CreateClient(nameof(IdentityAdminApiClient)), Settings);

    /// <summary>Shared Refit settings.</summary>
    public static RefitSettings Settings => OnBaseClientFactory.Settings;
}
