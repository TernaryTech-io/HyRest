using HyRest.Hyland.IdentityAdministration;
using System.ComponentModel;

namespace HyRest;

/// <summary>
/// Credential set for authenticating to the Identity Server Admin API
/// </summary>
public class OpenIdCredentials : AuthenticationCredentials
{
    /// <inheritdoc />
    public override GrantType GrantType { get; set; } = GrantType.AuthorizationCode;
    /// <inheritdoc />
    public override List<Scope> Scopes { get; set; } = [ Scope.OpenId, Scope.Evolution, Scope.Profile, Scope.ProfileOnbase ];
    /// <summary>The path OnBase's Identity Server redirects to after sign-in; the ASP.NET Core default.</summary>
    public string CallbackPath { get; set; } = "/signin-oidc";
    /// <summary>The path Identity Server redirects to after sign-out; the ASP.NET Core default.</summary>
    public string SignedOutCallbackPath { get; set; } = "/signout-callback-oidc";
    public string SignedOutRedirectUri { get; set; } = "/";
}