namespace HyRest;

/// <summary>Signs in with a user name and password (the OAuth password grant).</summary>
public class HylandBasicAuthClient : HylandAuthClient
{
    private readonly IHylandIdentityServiceAuthenticationAPI _api;

    /// <summary>Creates the client; <paramref name="httpClient"/> must have Identity Server as its base address.</summary>
    public HylandBasicAuthClient(HttpClient httpClient) : base(httpClient)
    {
        _api = IHylandRestAPI.Get<IHylandIdentityServiceAuthenticationAPI>(_httpClient, OnBaseClientFactory.Settings);
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentException"><paramref name="credentials"/> are not <see cref="BasicUserCredentials"/>.</exception>
    public override HylandBasicAuthClient WithCredentials(IAuthenticationCredentials credentials)
    {
        _credentials = credentials as BasicUserCredentials
            ?? throw new ArgumentException($"{nameof(HylandBasicAuthClient)} requires {nameof(BasicUserCredentials)}.", nameof(credentials));
        return this;
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">Identity Server rejected the credentials.</exception>
    public override Task<IAuthenticationToken> AuthenticateAsync()
        => RequestTokenAsync(_api);

    /// <inheritdoc />
    public override Task GetUserInfoAsync()
    {
        _userInfo = new UserInfo { UserName = Credentials.Username };
        return Task.CompletedTask;
    }

    /// <summary>Creates a client signed in as <paramref name="credentials"/>.</summary>
    public static HylandBasicAuthClient Create(HttpClient httpClient, IAuthenticationCredentials credentials)
        => new HylandBasicAuthClient(httpClient).WithCredentials(credentials);
}
