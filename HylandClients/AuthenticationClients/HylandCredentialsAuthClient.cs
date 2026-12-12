namespace HyRest;

/// <summary>Signs in with a client id and secret (the OAuth client-credentials grant), as the Identity Server admin API requires.</summary>
public class HylandCredentialAuthClient : HylandAuthClient
{
    private readonly IHylandIdentityServiceAuthenticationAPI _api;

    /// <summary>Creates the client; <paramref name="httpClient"/> must have Identity Server as its base address.</summary>
    public HylandCredentialAuthClient(HttpClient httpClient) : base(httpClient)
    {
        _api = IHylandRestAPI.Get<IHylandIdentityServiceAuthenticationAPI>(_httpClient, OnBaseClientFactory.Settings);
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">Identity Server rejected the credentials.</exception>
    public override Task<IAuthenticationToken> AuthenticateAsync()
        => RequestTokenAsync(_api);

    /// <inheritdoc />
    /// <remarks>A client-credentials token has no user, so the client id stands in for one.</remarks>
    public override Task GetUserInfoAsync()
    {
        _userInfo = new UserInfo { UserName = Credentials.ClientId };
        return Task.CompletedTask;
    }
}
