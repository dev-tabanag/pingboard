using API.Models;

namespace API.Services.Interfaces
{
    public interface ILiveUpdateService
    {
        // Tells the workspace's signed-in members that a monitor changed. Call it after the change is saved.
        // It never throws: a live message that can't be sent must not undo or fail the change.
        Task MonitorChangedAsync(MonitorChangedModel change);
    }
}
