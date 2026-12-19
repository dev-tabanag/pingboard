namespace API.Services.Interfaces
{
    public interface IAlertDeliveryService
    {
        // Sends the oldest alert that is due, and records how it went. Returns false when nothing was due.
        Task<bool> SendNextAsync(CancellationToken cancellationToken = default);
    }
}
