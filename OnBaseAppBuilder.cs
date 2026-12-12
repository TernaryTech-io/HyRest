using HyRest.Cache;
using HyRest.OnBase.ApiServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HyRest.OnBase;

/// <summary>
/// Builds an <see cref="OnBaseApp"/> without a host. Applications that use dependency injection should
/// use the HyRest.DependencyInjection extensions instead.
/// </summary>
/// <example>
/// <code>
/// var app = OnBaseAppBuilder
///     .Create(HylandClientOptions.Create(idsUrl, apiUrl), AuthenticationCredentials.CreateUserCredentials(user, password, clientId, secret))
///     .Build();
/// </code>
/// </example>
public class OnBaseAppBuilder
{
    private readonly HylandClientOptions _options;
    private bool _authRegistered;

    /// <summary>The services the app is built from. Add logging or other services here before calling <see cref="Build"/>.</summary>
    public IServiceCollection ServiceCollection { get; }

    /// <summary>The provider created by the last <see cref="Build"/> or <see cref="BuildScoped"/>.</summary>
    internal IServiceProvider? Services { get; private set; }

    /// <summary>Starts a builder.</summary>
    /// <param name="options">Server addresses and client behaviour.</param>
    /// <param name="credentials">The user to sign in as; may instead be given later with <see cref="WithCredentials"/>.</param>
    /// <param name="serviceCollection">An existing collection to register into; a new one is created when omitted.</param>
    public OnBaseAppBuilder(HylandClientOptions options, IAuthenticationCredentials? credentials = null, IServiceCollection? serviceCollection = null)
    {
        _options = options;
        ServiceCollection = serviceCollection ?? new ServiceCollection();
        ServiceCollection.AddLogging();
        if (credentials != null)
            WithCredentials(credentials);
    }

    /// <summary>Sets the user to sign in as.</summary>
    /// <exception cref="InvalidOperationException">Credentials were already given.</exception>
    public OnBaseAppBuilder WithCredentials(IAuthenticationCredentials credentials)
    {
        if (_authRegistered)
            throw new InvalidOperationException("Credentials have already been set for this builder.");
        OnBaseClientFactory.RegisterBasicAuthServices(ServiceCollection, _options, credentials);
        _authRegistered = true;
        return this;
    }

    /// <summary>Builds the app and starts its OnBase session.</summary>
    /// <exception cref="InvalidOperationException">No credentials were given.</exception>
    public OnBaseApp Build() => Build<OnBaseApp>();

    /// <summary>Builds an app that disconnects when disposed, and starts its OnBase session.</summary>
    /// <exception cref="InvalidOperationException">No credentials were given.</exception>
    public OnBaseScopedApp BuildScoped() => Build<OnBaseScopedApp>();

    private T Build<T>() where T : class, IOnBaseApp
    {
        if (!_authRegistered)
            throw new InvalidOperationException("Credentials are required; pass them to Create or call WithCredentials.");
        RegisterAppServices<T>(ServiceCollection, _options);
        Services = ServiceCollection.BuildServiceProvider();
        return Services.GetRequiredService<T>();
    }

    /// <summary>
    /// Registers the app and its module services. Authentication must be registered separately,
    /// for example with <see cref="OnBaseClientFactory.RegisterBasicAuthServices"/>.
    /// </summary>
    /// <typeparam name="T"><see cref="OnBaseApp"/> (registered as a singleton) or <see cref="OnBaseScopedApp"/> (registered as scoped).</typeparam>
    public static void RegisterAppServices<T>(IServiceCollection sc, HylandClientOptions options)
        where T : class, IOnBaseApp
    {
        sc.TryAddSingleton(options);
        sc.TryAddSingleton<OnBaseAppCache>();
        sc.TryAddSingleton<OnBaseClientFactory>();
        sc.TryAddSingleton<OnBaseSessionService>();
        sc.TryAddSingleton<OnBaseCoreService>();
        sc.TryAddSingleton<OnBaseWorkViewService>();
        sc.TryAddSingleton<OnBaseWorkflowService>();
        sc.TryAddSingleton<OnBaseAdministrationService>();

        if (typeof(T) == typeof(OnBaseApp))
            sc.TryAddSingleton<OnBaseApp>();
        else
            sc.TryAddScoped<OnBaseScopedApp>();
    }

    /// <summary>Starts a builder.</summary>
    /// <param name="options">Server addresses and client behaviour.</param>
    /// <param name="credentials">The user to sign in as; may instead be given later with <see cref="WithCredentials"/>.</param>
    public static OnBaseAppBuilder Create(HylandClientOptions options, IAuthenticationCredentials? credentials = null)
        => new OnBaseAppBuilder(options, credentials);
}
