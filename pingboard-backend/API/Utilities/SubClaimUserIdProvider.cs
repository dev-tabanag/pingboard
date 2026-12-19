using Microsoft.AspNetCore.SignalR;

namespace API.Utilities
{
    // Tells SignalR which user a connection belongs to, so messages can be sent to a user. Its default looks for a
    // different claim; our tokens keep the user ID in "sub".
    public class SubClaimUserIdProvider : IUserIdProvider
    {
        public string? GetUserId(HubConnectionContext connection)
        {
            return connection.User?.FindFirst("sub")?.Value;
        }
    }
}
