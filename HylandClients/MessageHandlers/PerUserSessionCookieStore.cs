using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Http;

namespace HyRest;

/// <summary>
/// One OnBase session cookie jar per signed-in user, for web applications that call OnBase on behalf of many users.
/// </summary>
/// <remarks>
/// Users are told apart by their <c>sub</c> claim, falling back to their identity name. Requests made outside an
/// HTTP request, or for an anonymous user, share a separate jar of their own. Jars are kept for the life of the
/// application; each holds only that user's session cookie.
/// </remarks>
public sealed class PerUserSessionCookieStore : ISessionCookieStore
{
    private readonly IHttpContextAccessor _accessor;
    private readonly ConcurrentDictionary<string, CookieContainer> _jars = new(StringComparer.Ordinal);
    private readonly CookieContainer _anonymous = new();

    /// <summary>Creates the store.</summary>
    public PerUserSessionCookieStore(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    /// <summary>The number of users with a jar.</summary>
    public int UserCount => _jars.Count;

    /// <inheritdoc />
    public CookieContainer Current
    {
        get
        {
            var user = _accessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return _anonymous;
            var key = user.FindFirst("sub")?.Value ?? user.Identity.Name;
            return key is null ? _anonymous : _jars.GetOrAdd(key, static _ => new CookieContainer());
        }
    }
}
