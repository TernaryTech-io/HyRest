using HyRest.Session;
using HyRest.Utilities;
using System.Net;

namespace HyRest;

/// <summary>The HTTP client for the OnBase API server, and the view of the current OnBase session.</summary>
public class OnBaseApiClient : IOnBaseApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ISessionCookieStore _cookies;
    private readonly IOnBaseSessionAPI _api;

    /// <summary>Created by <see cref="IHttpClientFactory"/> as a typed client.</summary>
    public OnBaseApiClient(HttpClient httpClient, ISessionCookieStore cookies)
    {
        _httpClient = httpClient;
        _cookies = cookies;
        _api = IHylandRestAPI.Get<IOnBaseSessionAPI>(_httpClient, OnBaseClientFactory.Settings);
    }

    /// <inheritdoc />
    public HttpClient HttpClient => _httpClient;

    /// <inheritdoc />
    public CookieContainer CookieContainer => _cookies.Current;

    /// <summary>The current OnBase session cookie, or <see langword="null"/> when there is no session.</summary>
    public SessionCookie? SessionCookie => _httpClient.BaseAddress is { } baseAddress
        ? SessionCookieHandler.GetSessionCookie(CookieContainer, baseAddress)
        : null;

    /// <inheritdoc />
    public bool IsActive => SessionCookie is { Expired: false };

    /// <inheritdoc />
    public async Task RefreshSessionAsync()
    {
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;
        if (!IsActive)
            await ApiCall.SendAsync(() => _api.InitiateSessionAsync(), logger).ConfigureAwait(false);
        else
            await ApiCall.SendAsync(() => _api.HeartbeatAsync(), logger).ConfigureAwait(false);
    }
}
