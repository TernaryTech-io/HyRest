using HyRest.Identity;
using HyRest.Utilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Refit;

namespace HyRest;

/// <summary>
/// Creates the Refit clients for the OnBase APIs. Each client's requests carry the bearer token,
/// the OnBase session cookie and, when configured, the query-metering license header.
/// </summary>
public sealed class OnBaseClientFactory : IOnBaseClientFactory
{
    private readonly IHttpClientFactory _factory;
    private readonly IHylandAuthClient _authClient;
    private readonly IOnBaseApiClient _apiClient;
    private readonly HylandClientOptions _options;

    /// <summary>Created by dependency injection; see <see cref="RegisterBasicAuthServices"/>.</summary>
    public OnBaseClientFactory(IHttpClientFactory factory, IHylandAuthClient authClient, OnBaseApiClient apiClient, HylandClientOptions options)
    {
        _factory = factory;
        _authClient = authClient;
        _apiClient = apiClient;
        _options = options;
    }

    /// <summary>Shared Refit settings. Created once, because each settings instance carries its own JSON metadata cache.</summary>
    public static RefitSettings Settings { get; } = new RefitSettings
    {
        CaptureRequestContent = true,
        ContentSerializer = new SystemTextJsonContentSerializer(JsonUtility.ApiOptions)
    };

    /// <inheritdoc />
    public IOnBaseApiClient ApiClient => _apiClient;

    /// <inheritdoc />
    public IHylandAuthClient AuthClient => _authClient;

    /// <inheritdoc />
    public IHylandClientOptions ClientOptions => _options;

    /// <inheritdoc />
    public TApi CreateClient<TApi>() where TApi : IHylandRestAPI
        => IHylandRestAPI.Get<TApi>(_factory.CreateClient(nameof(OnBaseApiClient)), Settings);

    /// <summary>
    /// Registers everything needed to call OnBase as a single user signed in with a user name and password.
    /// </summary>
    public static IServiceCollection RegisterBasicAuthServices(IServiceCollection services, HylandClientOptions options, IAuthenticationCredentials credentials)
    {
        services.AddSingleton(credentials);
        services.TryAddSingleton(options);
        services.AddHttpClient(nameof(HylandBasicAuthClient), client => client.BaseAddress = new Uri(options.IdsBaseUrl));
        services.TryAddSingleton(sp => HylandBasicAuthClient.Create(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(HylandBasicAuthClient)), credentials));
        services.TryAddSingleton<IHylandAuthClient>(sp => sp.GetRequiredService<HylandBasicAuthClient>());
        services.TryAddTransient<BearerTokenHandler>();
        AddOnBaseApiClient(services, options).AddHttpMessageHandler<BearerTokenHandler>();
        services.TryAddSingleton<OnBaseClientFactory>();
        return services;
    }

    /// <summary>
    /// Registers the OnBase API HTTP client and its session cookie handling, without any authentication handler.
    /// Add one to the returned builder.
    /// </summary>
    /// <remarks>Registers a <see cref="SharedSessionCookieStore"/> unless an <see cref="ISessionCookieStore"/> is already registered.</remarks>
    public static IHttpClientBuilder AddOnBaseApiClient(IServiceCollection services, HylandClientOptions options)
    {
        services.TryAddSingleton<ISessionCookieStore, SharedSessionCookieStore>();
        services.TryAddTransient<SessionCookieHandler>();
        return services.AddHttpClient<OnBaseApiClient>(client =>
            {
                client.BaseAddress = new Uri(options.ApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(options.RequestTimeOut);
            })
            // Cookies live in the ISessionCookieStore, which survives handler recycling; see SessionCookieHandler.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { UseCookies = false })
            .AddHttpMessageHandler<SessionCookieHandler>();
    }
}
