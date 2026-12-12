using HyRest.OnBase.ApiServices;
using Microsoft.Extensions.Logging;

namespace HyRest;

/// <summary>
/// The connection to OnBase: the entry point to the Document Management, WorkView, Workflow and Administration APIs.
/// </summary>
/// <remarks>
/// Creating the app starts an OnBase session. Keep it for the life of your process and call
/// <see cref="OnBaseSession.Disconnect"/> when you are done, or use <see cref="OnBaseScopedApp"/>, which disconnects when disposed.
/// Build one with <see cref="OnBase.OnBaseAppBuilder"/> or the HyRest.DependencyInjection extensions.
/// </remarks>
public partial class OnBaseApp : OnBaseAppBase
{
    private readonly Lazy<User?> _currentUser;

    /// <summary>Created by dependency injection or <see cref="OnBase.OnBaseAppBuilder"/>; starts the OnBase session.</summary>
    public OnBaseApp(ILogger<OnBaseApp> logger, OnBaseClientFactory clientFactory, OnBaseSessionService sessionService,
        OnBaseAdministrationService administrationService, OnBaseCoreService coreService, OnBaseWorkViewService workViewService,
        OnBaseWorkflowService workflowService)
        : base(logger, clientFactory)
    {
        Session = new OnBaseSession(this, sessionService);
        Core = new OnBaseCore(this, coreService);
        WorkView = new OnBaseWorkView(this, workViewService);
        Workflow = new OnBaseWorkflow(this, workflowService);
        Administration = new OnBaseAdministration(this, administrationService);
        _currentUser = new Lazy<User?>(FindCurrentUser, LazyThreadSafetyMode.ExecutionAndPublication);
        if (!IsConnected)
            Session.Initiate();
    }

    /// <inheritdoc />
    public override bool IsConnected => Session.IsActive;

    /// <inheritdoc cref="OnBaseAppBase.ClientFactory" />
    public override OnBaseClientFactory ClientFactory => (OnBaseClientFactory)base.ClientFactory;

    /// <inheritdoc cref="OnBaseAppBase.ClientOptions" />
    public override HylandClientOptions ClientOptions => (HylandClientOptions)base.ClientOptions;

    /// <summary>
    /// The OnBase user the app is signed in as, looked up on first use. <see langword="null"/> when the user
    /// cannot be identified, for example because the account may not read the Administration API.
    /// </summary>
    public User? CurrentUser => _currentUser.Value;

    /// <summary>The Document Management API: documents, queries, keywords and their configuration.</summary>
    public new OnBaseCore Core { get => (OnBaseCore)base.Core; protected set => base.Core = value; }

    /// <summary>Session lifetime: initiate, heartbeat and disconnect.</summary>
    public new OnBaseSession Session { get => (OnBaseSession)base.Session; protected set => base.Session = value; }

    /// <summary>The WorkView API: applications, classes, attributes and filters.</summary>
    public new OnBaseWorkView WorkView { get => (OnBaseWorkView)base.WorkView; protected set => base.WorkView = value; }

    /// <summary>The Workflow API: life cycles, queues, work items and tasks.</summary>
    public new OnBaseWorkflow Workflow { get => (OnBaseWorkflow)base.Workflow; protected set => base.Workflow = value; }

    /// <summary>The Administration API: users and system configuration.</summary>
    public new OnBaseAdministration Administration { get => (OnBaseAdministration)base.Administration; protected set => base.Administration = value; }

    private User? FindCurrentUser()
    {
        var info = ClientFactory.AuthClient.UserInfo;
        if (info is null)
            return null;
        try
        {
            if (info.UserId != null)
                return Administration.Users[info.UserId];
            if (info.UserName != null)
                return Administration.Users.FirstOrDefault(u => string.Equals(u.Name, info.UserName, StringComparison.OrdinalIgnoreCase));
            if (info.Email != null)
                return Administration.Users.FirstOrDefault(u => string.Equals(u.EmailAddress, info.Email, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Could not look up the current OnBase user {User}", info);
        }
        return null;
    }
}
