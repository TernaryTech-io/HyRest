using HyRest.Hyland.IdentityAdministration;
using System.ComponentModel;

namespace HyRest;

/// <summary>
/// Password sign-in: a username and password, plus the client id and secret of the Identity Server client.
/// </summary>
public class BasicUserCredentials : AuthenticationCredentials
{    
    /// <inheritdoc />
    public override GrantType GrantType { get; set; } = GrantType.Password;
    /// <inheritdoc />
    public override List<Scope> Scopes { get; set; } = [Scope.Evolution];
    /// <inheritdoc />
    public required override string? Username { get; set; }
    /// <inheritdoc />
    public required override string? Password { get; set; }
}