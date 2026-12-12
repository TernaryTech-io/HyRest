using Duende.AccessTokenManagement.OpenIdConnect;
using Microsoft.AspNetCore.Http;

namespace HyRest;

/// <summary>
/// Supplies the signed-in user's token and identity in an OpenID Connect web application.
/// </summary>
/// <remarks>
/// One instance serves every user, so nothing user-specific is cached here. Each call reads the current
/// <see cref="HttpContext"/>: Duende's access token management stores and refreshes the token per user, and the
/// identity comes from the user's claims.
/// </remarks>
public class HylandOpenIdAuthClient : HylandAuthClient
{
    private IHttpContextAccessor? _contextAccessor;

    /// <summary>Created by <see cref="IHttpClientFactory"/> as a typed client.</summary>
    public HylandOpenIdAuthClient(HttpClient httpClient) : base(httpClient)
    {
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentException"><paramref name="credentials"/> are not <see cref="OpenIdCredentials"/>.</exception>
    public override HylandOpenIdAuthClient WithCredentials(IAuthenticationCredentials credentials)
    {
        _credentials = credentials as OpenIdCredentials
            ?? throw new ArgumentException($"{nameof(HylandOpenIdAuthClient)} requires {nameof(OpenIdCredentials)}.", nameof(credentials));
        return this;
    }

    /// <summary>Sets the accessor used to find the current user.</summary>
    public HylandOpenIdAuthClient WithContextAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _contextAccessor = httpContextAccessor;
        return this;
    }

    private HttpContext Context
        => _contextAccessor?.HttpContext
           ?? throw new InvalidOperationException("There is no current HttpContext, so there is no signed-in user to act for.");

    /// <inheritdoc />
    /// <remarks>Returns the current user's token; it is never cached on this shared instance.</remarks>
    public override async Task<IAuthenticationToken> AuthenticateAsync()
    {
        var result = await Context.GetUserAccessTokenAsync().ConfigureAwait(false);
        if (!result.Succeeded)
            throw new InvalidOperationException("Could not retrieve the signed-in user's access token.");
        var credentials = (OpenIdCredentials)Credentials;
        return new AuthenticationToken
        {
            AccessToken = result.Token.AccessToken,
            ExpiresIn = ToExpiresIn(result.Token.Expiration, DateTimeOffset.UtcNow),
            Scope = string.Join(" ", credentials.Scopes.Select(s => s.Value)),
            TokenType = result.Token.AccessTokenType.HasValue ? result.Token.AccessTokenType.Value : string.Empty
        };
    }

    /// <inheritdoc />
    public override async Task<string> GetAccessTokenAsync(CancellationToken token = default)
        => (await AuthenticateAsync().ConfigureAwait(false)).AccessToken;

    /// <inheritdoc />
    /// <remarks>Read from the current user's claims on every call.</remarks>
    public override UserInfo? UserInfo
    {
        get
        {
            var user = _contextAccessor?.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return null;
            string? Claim(string type) => user.FindFirst(type)?.Value;
            return new UserInfo
            {
                UserId = Claim("sub"),
                UserName = Claim("username") ?? Claim("preferred_username"),
                RealName = Claim("name"),
                Email = Claim("email")
            };
        }
    }

    /// <inheritdoc />
    public override Task GetUserInfoAsync() => Task.CompletedTask;

    /// <summary>Whole seconds from <paramref name="now"/> until <paramref name="expiration"/>, never negative.</summary>
    internal static int ToExpiresIn(DateTimeOffset expiration, DateTimeOffset now)
        => (int)Math.Max(0, Math.Floor((expiration - now).TotalSeconds));
}
