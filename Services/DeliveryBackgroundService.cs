using Lab_2_Messenger.Models;
using Lab_2_Messenger.Storage;

namespace Lab_2_Messenger.Services;

public class DeliveryBackgroundService : BackgroundService
{
    private readonly MessageQueue _queue;
    private readonly IServiceProvider _services;
    private readonly ILogger<DeliveryBackgroundService> _logger;

    public DeliveryBackgroundService(
        MessageQueue queue,
        IServiceProvider services,
        ILogger<DeliveryBackgroundService> logger)
    {
        _queue = queue;
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var messageId in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await DeliverAsync(messageId, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Delivery failed for message {MessageId}", messageId);
            }
        }
    }

    private async Task DeliverAsync(string messageId, CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IMessengerStore>();
        var status = scope.ServiceProvider.GetRequiredService<StatusService>();

        var message = await store.GetMessageAsync(messageId, ct);
        if (message is null) return;

        if (message.Status is MessageStatus.Delivered or MessageStatus.Read)
            return;

        try
        {
            if (message.Status == MessageStatus.Failed)
                await status.BeginRetryAsync(messageId, ct);

            if (message.Status == MessageStatus.Retrying)
                await status.SetStatusAsync(messageId, MessageStatus.Sent, ct);

            // Simulate network push + TCP-level WebSocket ACK from recipient device.
            await Task.Delay(150, ct);
            await status.MarkDeliveredAsync(messageId, ct);
            _logger.LogInformation("Message {MessageId} delivered to {ReceiverId}", messageId, message.ReceiverId);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Maximum retry"))
        {
            _logger.LogWarning("Message {MessageId} permanently failed", messageId);
        }
        catch (Exception)
        {
            await status.MarkFailedAsync(messageId, ct);
            var updated = await store.GetMessageAsync(messageId, ct);
            if (updated is not null && updated.DeliveryAttempts < 5)
            {
                await status.BeginRetryAsync(messageId, ct);
                await _queue.EnqueueAsync(messageId, ct);
                await Task.Delay(ExponentialBackoff(updated.DeliveryAttempts), ct);
            }
        }
    }

    private static int ExponentialBackoff(int attempt) =>
        (int)Math.Min(1000 * Math.Pow(2, attempt), 8000);
}
