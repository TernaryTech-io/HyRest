using Microsoft.Extensions.Logging;

namespace HyRest.OnBase.Administration;

/// <summary>The OnBase Administration API: users and other configuration.</summary>
public class OnBaseAdministration : OnBaseModule<OnBaseAdministrationService>, IOnBaseAdministration
{
    internal OnBaseAdministration(OnBaseApp app, OnBaseAdministrationService service) : base(app, service)
    {
        Users = new Users(this);
    }
    /// <summary>The OnBase users, fetched on first use.</summary>
    public Users Users { get; }
}

