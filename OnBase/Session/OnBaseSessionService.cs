using HyRest.Cache;
using Microsoft.Extensions.Logging;

namespace HyRest.OnBase.ApiServices;

public class OnBaseSessionService : OnBaseService<IOnBaseSessionAPI>, IOnBaseSessionService
{
    public OnBaseSessionService(OnBaseAppCache cache, OnBaseClientFactory hylandClientFactory, ILogger<OnBaseSessionService> logger)
        : base(cache, hylandClientFactory, logger)
    {
        
    }

    public Task InitiateSession(CancellationToken token)
        => Run(api => api.InitiateSessionAsync(), token);
    public Task HeartBeat(CancellationToken token)
        => Run(api => api.HeartbeatAsync(), token);
    public Task Disconnect(CancellationToken token)
        => Run(api => api.DisconnectAsync(), token);
}
