using System.Net;
using HyRest.Session;

namespace HyRest;

/// <summary>
/// Supplies the cookie jar that holds the OnBase session cookie for the current caller.
/// </summary>
/// <remarks>
/// A single application identity (basic or client credentials) shares one OnBase session, so one jar is enough:
/// see <see cref="SharedSessionCookieStore"/>. Applications that act for many signed-in users must give each user
/// a jar of their own so that one user's requests never carry another user's session.
/// </remarks>
public interface ISessionCookieStore
{
    /// <summary>The jar for the caller the current request is made for.</summary>
    CookieContainer Current { get; }
}

/// <summary>One cookie jar for the whole application, for apps that use a single OnBase identity.</summary>
public sealed class SharedSessionCookieStore : ISessionCookieStore
{
    /// <inheritdoc />
    public CookieContainer Current { get; } = new();
}

/// <summary>
/// Keeps the OnBase session cookie across requests and adds the query-metering license header.
/// </summary>
/// <remarks>
/// Cookies are kept in an <see cref="ISessionCookieStore"/>, not in the primary handler. <see cref="IHttpClientFactory"/>
/// recycles primary handlers every few minutes, and a cookie stored in a recycled handler would be lost, so OnBase
/// would quietly open a new session (and consume another license) for the next request.
/// </remarks>
public sealed class SessionCookieHandler : DelegatingHandler
{
    /// <summary>The header that selects the query-metering license.</summary>
    public const string LicenseTypeHeader = "Hyland-License-Type";

    private readonly ISessionCookieStore _cookies;
    private readonly HylandClientOptions _options;

    /// <summary>Creates the handler.</summary>
    public SessionCookieHandler(ISessionCookieStore cookies, HylandClientOptions options)
    {
        _cookies = cookies;
        _options = options;
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var jar = _cookies.Current;
        var uri = request.RequestUri ?? throw new InvalidOperationException("The request has no URI.");

        var cookieHeader = jar.GetCookieHeader(uri);
        if (cookieHeader.Length > 0)
        {
            request.Headers.Remove("Cookie");
            request.Headers.TryAddWithoutValidation("Cookie", cookieHeader);
        }
        if (_options.UseQueryMetering && !request.Headers.Contains(LicenseTypeHeader))
            request.Headers.TryAddWithoutValidation(LicenseTypeHeader, "QueryMetering");

        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);

        if (response.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            foreach (var setCookie in setCookies)
            {
                try { jar.SetCookies(uri, setCookie); }
                catch (CookieException) { /* A malformed cookie from the server is not worth failing the request over. */ }
            }
        }
        return response;
    }

    /// <summary>Reads the OnBase session cookie for <paramref name="apiBaseUri"/> from <paramref name="jar"/>.</summary>
    public static SessionCookie? GetSessionCookie(CookieContainer jar, Uri apiBaseUri)
    {
        var cookie = jar.GetCookies(apiBaseUri).FirstOrDefault(c => c.Name == SessionCookie.CookieName);
        return cookie is null ? null : SessionCookie.Create(cookie);
    }
}
