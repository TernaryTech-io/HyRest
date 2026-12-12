using HyRest.OnBase.ApiServices;

namespace HyRest.OnBase.Session;

/// <summary>The lifetime of the OnBase session, which holds the license the app consumes.</summary>
public sealed partial class OnBaseSession : OnBaseModule<OnBaseSessionService>, IOnBaseSession
{
    private readonly OnBaseApiClient _apiClient;

    internal OnBaseSession(OnBaseApp app, OnBaseSessionService service) : base(app, service)
    {
        _apiClient = (OnBaseApiClient)app.ClientFactory.ApiClient;
    }

    /// <summary>
    /// Starts the OnBase session and captures its cookie by calling a lightweight endpoint.
    /// The app does this when it is created; call it again after <see cref="Disconnect"/> to reconnect.
    /// </summary>
    public Task InitiateAsync(CancellationToken token = default) => Service.InitiateSession(token);

    /// <inheritdoc cref="InitiateAsync"/>
    public void Initiate() => Sync(InitiateAsync);

    /// <summary>
    /// Extends the session by resetting OnBase's idle timer.
    /// Call it every few minutes while idle to keep the session from expiring.
    /// </summary>
    public Task HeartbeatAsync(CancellationToken token = default) => Service.HeartBeat(token);

    /// <inheritdoc cref="HeartbeatAsync"/>
    public void Heartbeat() => Sync(HeartbeatAsync);

    /// <summary>
    /// Ends the OnBase session and releases its license.
    /// Always disconnect when finished so licenses are not held until the session times out.
    /// </summary>
    public Task DisconnectAsync(CancellationToken token = default) => Service.Disconnect(token);

    /// <inheritdoc cref="DisconnectAsync"/>
    public void Disconnect() => Sync(DisconnectAsync);

    /// <summary>The session cookie, with the session id and its expiry; <see langword="null"/> when there is no session.</summary>
    public ISessionCookie? Cookie => _apiClient.SessionCookie;

    /// <summary>Whether there is a session cookie that has not expired.</summary>
    public bool IsActive => _apiClient.IsActive;

    private void Sync(Func<CancellationToken, Task> work) => Utilities.SyncBridge.Run(work, App.RequestTimeOut);
}
