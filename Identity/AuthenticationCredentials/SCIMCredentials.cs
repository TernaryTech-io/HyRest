using HyRest.Hyland.IdentityAdministration;
using System.ComponentModel;

namespace HyRest;
/// <summary>Client credentials for reading and changing users and groups through SCIM.</summary>
public class SCIMCredentials : AuthenticationCredentials
{
    /// <inheritdoc />
    public override GrantType GrantType { get; set; } =  GrantType.ClientCredentials;
    /// <inheritdoc />
    public override List<Scope> Scopes { get; set; } = [ Scope.IamUserCatalog, Scope.IamUserCatalogRead, Scope.IamUserCatalogWrite ];

}
/// <summary>Client credentials for reading users and groups through SCIM.</summary>
public class ReadOnlySCIMCredentials : AuthenticationCredentials
{
    /// <inheritdoc />
    public override GrantType GrantType { get; set; } = GrantType.ClientCredentials;
    /// <inheritdoc />
    public override List<Scope> Scopes { get; set; } = [ Scope.IamUserCatalog, Scope.IamUserCatalogRead ];
}