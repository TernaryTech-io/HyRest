using System.Net.Http.Headers;

namespace HyRest.Identity;

/// <summary>
/// Adds the bearer token from the application's <see cref="IHylandAuthClient"/> to each request,
/// signing in or refreshing the token first when it is missing or about to expire.
/// </summary>
/// <remarks>Used by the basic and client-credential flows. The OpenID Connect flow uses Duende's per-user token handler instead.</remarks>
public sealed class BearerTokenHandler : DelegatingHandler
{
    private readonly IHylandAuthClient _authClient;

    /// <summary>Creates the handler.</summary>
    public BearerTokenHandler(IHylandAuthClient authClient)
    {
        _authClient = authClient;
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _authClient.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
