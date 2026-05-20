using Lab_2_Messenger.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Lab_2_Messenger.Services;

public class SignalRStatusNotifier : IStatusNotifier
{
    private readonly IHubContext<StatusHub> _hub;

    public SignalRStatusNotifier(IHubContext<StatusHub> hub) => _hub = hub;

    public Task NotifyStatusChangedAsync(string senderId, string messageId, string status, CancellationToken ct = default) =>
        _hub.Clients.Group(senderId).SendAsync("statusUpdate", new { messageId, status }, ct);
}
