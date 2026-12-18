using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    // The live connection of the web app (/hubs/live). It only carries messages from the server to the browser, so it
    // has no methods of its own: LiveUpdateService decides who receives what.
    [Authorize]
    public class LiveHub : Hub
    {
        // The message sent when a monitor changed. The web app listens for this name.
        public const string MonitorChanged = "monitorChanged";

        public const string Path = "/hubs/live";
    }
}
