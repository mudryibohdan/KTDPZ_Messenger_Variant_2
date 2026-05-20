using Microsoft.AspNetCore.SignalR;

namespace Lab_2_Messenger.Hubs;

/// <summary>
/// WebSocket channel for real-time status updates to the sender (Lab 1 design).
/// </summary>
public class StatusHub : Hub
{
    public async Task Subscribe(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new HubException("userId is required.");
        await Groups.AddToGroupAsync(Context.ConnectionId, userId);
    }
}
