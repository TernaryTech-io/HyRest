using HyRest.Hyland.IdentityAdministration;
using System.Text.Json.Serialization;

namespace HyRest;

/// <summary>The values HyRest sends to Identity Server to get an access token. Use the derived types, or the <c>Create…Credentials</c> factory methods.</summary>
public class AuthenticationCredentials : IAuthenticationCredentials
{
    /// <summary>The OAuth grant type to request.</summary>
    [JsonPropertyName("grant_type")]
    public virtual GrantType GrantType { get; set; }

    /// <summary>The scopes to request.</summary>
    [JsonPropertyName("scope")]
    public virtual List<Scope> Scopes { get; set; } = [];

    /// <summary>The Identity Server client id.</summary>
    [JsonPropertyName("client_id")]
    public string? ClientId { get; set; }

    /// <summary>The Identity Server client secret.</summary>
    [JsonPropertyName("client_secret")]
    public string? ClientSecret { get; set; }

    /// <summary>The OnBase user name, for password sign-in.</summary>
    [JsonPropertyName("username")]
    public virtual string? Username { get; set; }

    /// <summary>The OnBase password, for password sign-in.</summary>
    [JsonPropertyName("password")]
    public virtual string? Password { get;  set; }

    /// <summary>The Identity Server tenant, when the grant requires one.</summary>
    [JsonPropertyName("tenant")]
    public virtual string? Tenant { get; set; }
    /// <summary>The token request body; empty values are left out.</summary>
    public FormUrlEncodedContent ToBody()
    {
        var dict = new Dictionary<string, string>();
        dict["grant_type"] = GrantType.Value;
        if (Scopes.Count > 0)
            dict["scope"] = string.Join(" ", Scopes.Select(s => s.Value));
        if (!string.IsNullOrEmpty(ClientId))
            dict["client_id"] = ClientId;
        if (!string.IsNullOrEmpty(ClientSecret))
            dict["client_secret"] = ClientSecret;
        if (!string.IsNullOrEmpty(Tenant))
            dict["tenant"] = Tenant;
        if (!string.IsNullOrEmpty(Username))
            dict["username"] = Username;
        if (!string.IsNullOrEmpty(Password))
            dict["password"] = Password;
        return new FormUrlEncodedContent(dict);
    }
    /// <summary>Client credentials with the SCIM read and write scopes.</summary>
    public static SCIMCredentials CreateSCIMCredentials(string clientId, string clientSecret)
    {
        return new SCIMCredentials()
        {
            ClientId = clientId,
            ClientSecret = clientSecret
        };
    }
    /// <summary>Client credentials with the read-only SCIM scope.</summary>
    public static ReadOnlySCIMCredentials CreateReadOnlySCIMCredentials(string clientId, string clientSecret)
    {
        return new ReadOnlySCIMCredentials()
        {
            ClientId = clientId,
            ClientSecret = clientSecret
        };
    }
    /// <summary>Client credentials for the Identity Server administration API.</summary>
    public static IdentityAdminCredentials CreateIdentityAdminCredentials(string clientId, string clientSecret)
    {
        return new IdentityAdminCredentials()
        {
            ClientId = clientId,
            ClientSecret = clientSecret
        };
    }
    /// <summary>
    /// Create an instance of authentication credentials for user access to the Rest API
    /// </summary>
    /// <param name="username"></param>
    /// <param name="password"></param>
    /// <param name="clientId"></param>
    /// <param name="clientSecret"></param>
    /// <returns></returns>
    public static BasicUserCredentials CreateUserCredentials(string username, string password, string clientId, string clientSecret)
    {
        return new BasicUserCredentials()
        {
            Username = username,
            Password = password,
            ClientId = clientId,
            ClientSecret = clientSecret
        };
    }
}

