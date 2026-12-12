using Microsoft.Extensions.Logging;

namespace HyRest;

/// <summary>Where the Hyland servers are and how HyRest talks to them.</summary>
public class HylandClientOptions : IHylandClientOptions
{
    /// <summary>
    /// The base url of your Hyland Identity server, ex: https://onbase.server.com/IdentityServer
    /// </summary>
    public string IdsBaseUrl { get; set; } = string.Empty;
    /// <summary>
    /// The base url of your Hyland RestApi server, ex: https://onbase.server.com/ApiServer
    /// </summary>
    public string ApiBaseUrl { get; set; } = string.Empty;
    /// <summary>
    /// Set to True if using QueryMetering API license, false to use standard concurrent / named licenses
    /// </summary>
    public bool UseQueryMetering { get; set; }
    /// <summary>
    /// The language for localized names; <c>en-US</c> by default.
    /// </summary>
    public string DefaultLanguage { get; set; } = "en-US";
    /// <summary>
    /// The request timeout in seconds. It also bounds each synchronous call, which throws <see cref="TimeoutException"/> when it runs out.
    /// </summary>
    public int RequestTimeOut { get; set; } = 120;
    /// <summary>
    /// The Identity Server tenant, used by the Identity administration app; <c>OnBase</c> by default.
    /// </summary>
    public string Tenant { get; set; } = "OnBase";
    /// <summary>Creates options for an Identity Server and API server.</summary>
    /// <param name="idsBaseUrl">The Identity Server base URL, such as <c>https://onbase.example.com/IdentityServer</c>.</param>
    /// <param name="apiBaseUrl">The API server base URL, such as <c>https://onbase.example.com/ApiServer</c>.</param>
    /// <param name="useQueryMetering">Use a Query Metering license instead of a concurrent or named license.</param>
    /// <param name="defaultLanguage">The language for localized names.</param>
    /// <param name="requestTimeOut">The request timeout in seconds; also bounds each synchronous call.</param>
    public static HylandClientOptions Create(string idsBaseUrl, string apiBaseUrl,
        bool useQueryMetering = false, string defaultLanguage = "en-US", int requestTimeOut = 120) => new HylandClientOptions
        {
            IdsBaseUrl = idsBaseUrl,
            ApiBaseUrl = apiBaseUrl,
            UseQueryMetering = useQueryMetering,
            DefaultLanguage = defaultLanguage,    
            RequestTimeOut = requestTimeOut
        };
}

