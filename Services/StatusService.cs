using Lab_2_Messenger.Models;
using Lab_2_Messenger.Storage;

namespace Lab_2_Messenger.Services;

public class StatusService
{
    private const int MaxDeliveryAttempts = 5;
    private readonly IMessengerStore _store;
    private readonly IStatusNotifier _notifier;

    public StatusService(IMessengerStore store, IStatusNotifier notifier)
    {
        _store = store;
        _notifier = notifier;
    }

    public async Task<Message> SetStatusAsync(string messageId, MessageStatus newStatus, CancellationToken ct = default)
    {
        var message = await _store.GetMessageAsync(messageId, ct)
            ?? throw new InvalidOperationException($"Message '{messageId}' not found.");

        ValidateTransition(message.Status, newStatus);
        message.Status = newStatus;
        await _store.SaveMessageAsync(message, ct);
        await _notifier.NotifyStatusChangedAsync(message.SenderId, message.Id, newStatus.ToString().ToLowerInvariant(), ct);
        return message;
    }

    public Task<Message> MarkSentAsync(string messageId, CancellationToken ct = default) =>
        SetStatusAsync(messageId, MessageStatus.Sent, ct);

    public Task<Message> MarkDeliveredAsync(string messageId, CancellationToken ct = default) =>
        SetStatusAsync(messageId, MessageStatus.Delivered, ct);

    public Task<Message> MarkReadAsync(string messageId, string userId, CancellationToken ct = default)
    {
        return MarkReadInternalAsync(messageId, userId, ct);
    }

    private async Task<Message> MarkReadInternalAsync(string messageId, string userId, CancellationToken ct)
    {
        var message = await _store.GetMessageAsync(messageId, ct)
            ?? throw new InvalidOperationException($"Message '{messageId}' not found.");

        if (message.ReceiverId != userId)
            throw new InvalidOperationException("Only the recipient can acknowledge read.");

        if (message.Status != MessageStatus.Delivered)
            throw new InvalidOperationException($"Cannot mark as read from status '{message.Status}'.");

        return await SetStatusAsync(messageId, MessageStatus.Read, ct);
    }

    public async Task<Message> MarkFailedAsync(string messageId, CancellationToken ct = default)
    {
        var message = await _store.GetMessageAsync(messageId, ct)
            ?? throw new InvalidOperationException($"Message '{messageId}' not found.");
        message.DeliveryAttempts++;
        message.Status = MessageStatus.Failed;
        await _store.SaveMessageAsync(message, ct);
        return message;
    }

    public async Task<Message> BeginRetryAsync(string messageId, CancellationToken ct = default)
    {
        var message = await _store.GetMessageAsync(messageId, ct)
            ?? throw new InvalidOperationException($"Message '{messageId}' not found.");

        if (message.DeliveryAttempts >= MaxDeliveryAttempts)
            throw new InvalidOperationException("Maximum retry count exceeded.");

        message.Status = MessageStatus.Retrying;
        await _store.SaveMessageAsync(message, ct);
        return message;
    }

    private static void ValidateTransition(MessageStatus current, MessageStatus next)
    {
        var allowed = (current, next) switch
        {
            (MessageStatus.Created, MessageStatus.Sent) => true,
            (MessageStatus.Sent, MessageStatus.Delivered) => true,
            (MessageStatus.Sent, MessageStatus.Failed) => true,
            (MessageStatus.Delivered, MessageStatus.Read) => true,
            (MessageStatus.Failed, MessageStatus.Retrying) => true,
            (MessageStatus.Retrying, MessageStatus.Sent) => true,
            (MessageStatus.Retrying, MessageStatus.Failed) => true,
            _ => false
        };

        if (!allowed)
            throw new InvalidOperationException($"Invalid status transition: {current} → {next}.");
    }
}
