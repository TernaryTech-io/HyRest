using Duende.IdentityModel.Client;
using HyRest.Utilities;

namespace HyRest;

/// <summary>Base class for the clients that sign in to Hyland Identity Server.</summary>
public abstract class HylandAuthClient : IHylandAuthClient
{
    /// <summary>A token this close to expiry is treated as expired, so it is never sent and rejected in flight.</summary>
    public static readonly TimeSpan ExpirySkew = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan SyncTimeout = TimeSpan.FromSeconds(180);
    private readonly SemaphoreSlim _signInGate = new(1, 1);

    /// <summary>The last token obtained.</summary>
    protected internal IAuthenticationToken? _token { get; set; }

    /// <summary>The credentials to sign in with.</summary>
    protected internal IAuthenticationCredentials? _credentials;

    /// <summary>The client for Identity Server.</summary>
    protected internal HttpClient _httpClient { get; set; }

    /// <summary>Identity Server's discovery document, once fetched.</summary>
    protected internal DiscoveryDocumentResponse? _discoveryDocument { get; set; }

    /// <summary>The cached identity.</summary>
    protected internal UserInfo? _userInfo { get; set; }

    /// <summary>Creates the client.</summary>
    protected HylandAuthClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public IAuthenticationToken? AuthToken => _token;

    /// <inheritdoc />
    public bool IsAuthenticated => _token is not null && _token.Expiration - ExpirySkew > DateTime.UtcNow;

    /// <inheritdoc />
    public bool IsExpired => !IsAuthenticated;

    /// <summary>The credentials, or an exception explaining that none were supplied.</summary>
    protected IAuthenticationCredentials Credentials
        => _credentials ?? throw new InvalidOperationException($"{GetType().Name} has no credentials. Call WithCredentials first.");

    /// <inheritdoc />
    public abstract Task<IAuthenticationToken> AuthenticateAsync();

    /// <inheritdoc />
    public virtual UserInfo? UserInfo
    {
        get
        {
            if (_userInfo == null)
                SyncBridge.Run(_ => GetUserInfoAsync(), SyncTimeout);
            return _userInfo;
        }
    }

    /// <inheritdoc />
    /// <remarks>Concurrent callers share one sign-in rather than each requesting a token.</remarks>
    public virtual async Task<string> GetAccessTokenAsync(CancellationToken token = default)
    {
        if (!IsAuthenticated)
        {
            await _signInGate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (!IsAuthenticated)
                    await AuthenticateAsync().ConfigureAwait(false);
            }
            finally
            {
                _signInGate.Release();
            }
        }
        return _token?.AccessToken is { Length: > 0 } accessToken
            ? accessToken
            : throw new InvalidOperationException("Failed to retrieve an access token. The user is not authenticated.");
    }

    /// <inheritdoc />
    public string GetAccessToken()
        => SyncBridge.Run(GetAccessTokenAsync, SyncTimeout);

    /// <summary>Fetches and stores Identity Server's discovery document.</summary>
    protected internal async Task GetDiscoveryDocumentAsync()
        => _discoveryDocument = await _httpClient.GetDiscoveryDocumentAsync().ConfigureAwait(false);

    /// <summary>Works out the identity the client authenticates as and stores it in <see cref="_userInfo"/>.</summary>
    public abstract Task GetUserInfoAsync();

    /// <summary>Sets the credentials to sign in with.</summary>
    public virtual IHylandAuthClient WithCredentials(IAuthenticationCredentials credentials)
    {
        _credentials = credentials;
        return this;
    }

    /// <summary>Posts <see cref="Credentials"/> to the token endpoint and stores the token.</summary>
    protected async Task<IAuthenticationToken> RequestTokenAsync(IHylandIdentityServiceAuthenticationAPI api)
    {
        var response = await api.GetAuthToken(Credentials.ToBody()).ConfigureAwait(false);
        if (!response.IsSuccessful || response.Content is null)
            throw new InvalidOperationException(
                $"Authentication with Hyland Identity Server failed: {(int?)response.StatusCode} {response.ReasonPhrase}", response.Error);
        _token = response.Content;
        return _token;
    }
}
