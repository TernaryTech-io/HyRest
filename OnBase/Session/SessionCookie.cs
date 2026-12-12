using System.Net;

namespace HyRest.Session;

/// <summary>The OnBase session cookie: the session id and when it expires.</summary>
public class SessionCookie : ISessionCookie
{
    /// <summary>The name OnBase gives its session cookie.</summary>
    public const string CookieName = "Cookie.Session.OnBase.Hyland";

    private readonly Cookie _cookie;
    internal SessionCookie(Cookie cookie)
    {
        _cookie = cookie;
    }

    /// <summary>The OnBase session id.</summary>
    public string SessionId => _cookie.Value;

    /// <summary>When the cookie expires, or <see cref="DateTime.MinValue"/> for a cookie that lasts for the session.</summary>
    public DateTime Expiration => _cookie.Expires;

    /// <summary>Whether the cookie has expired.</summary>
    public bool Expired => _cookie.Expired;

    /// <summary>Wraps <paramref name="cookie"/>.</summary>
    public static SessionCookie Create(Cookie cookie)
        => new SessionCookie(cookie);
}
