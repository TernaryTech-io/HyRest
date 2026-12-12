using HyRest.OnBase.ApiServices;
using Microsoft.Extensions.Logging;

namespace HyRest;

/// <summary>
/// An <see cref="OnBaseApp"/> for one unit of work: it starts a session when created and disconnects,
/// releasing the license, when disposed.
/// </summary>
public class OnBaseScopedApp : OnBaseApp, IDisposable, IAsyncDisposable
{
    private int _disposed;

    /// <summary>Created by dependency injection or <see cref="OnBase.OnBaseAppBuilder.BuildScoped"/>; starts the OnBase session.</summary>
    public OnBaseScopedApp(ILogger<OnBaseScopedApp> logger, OnBaseClientFactory clientFactory, OnBaseSessionService sessionService,
        OnBaseAdministrationService administrationService, OnBaseCoreService coreService, OnBaseWorkViewService workViewService,
        OnBaseWorkflowService workflowService)
        : base(logger, clientFactory, sessionService, administrationService, coreService, workViewService, workflowService)
    {
    }

    /// <summary>Disconnects the OnBase session.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0 && IsConnected)
            Session.Disconnect();
        GC.SuppressFinalize(this);
    }

    /// <summary>Disconnects the OnBase session.</summary>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0 && IsConnected)
            await Session.DisconnectAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }
}
