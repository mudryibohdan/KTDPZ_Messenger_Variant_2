namespace Lab_2_Messenger.Services;

public interface IStatusNotifier
{
    Task NotifyStatusChangedAsync(string senderId, string messageId, string status, CancellationToken ct = default);
}
