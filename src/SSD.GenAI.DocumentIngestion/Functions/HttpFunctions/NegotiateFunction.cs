// NegotiateFunction - T088
// SignalR connection negotiation per contracts/api-endpoints.md

namespace SSD.GenAI.DocumentIngestion.Functions.HttpFunctions;

using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

/// <summary>
/// HTTP function for SignalR connection negotiation.
/// Per contracts/api-endpoints.md POST /negotiate.
/// </summary>
public sealed class NegotiateFunction
{
    /// <summary>
    /// Handles SignalR connection negotiation.
    /// Returns connection info for clients to connect to SignalR hub.
    /// </summary>
    [Function("negotiate")]
    public static SignalRConnectionInfo Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "negotiate")] HttpRequest req,
        [SignalRConnectionInfoInput(HubName = "ingestion")] SignalRConnectionInfo connectionInfo)
    {
        return connectionInfo;
    }
}
