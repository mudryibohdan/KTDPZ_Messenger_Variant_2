using Lab_2_Messenger.Models;
using Lab_2_Messenger.Storage;

namespace Lab_2_Messenger.Services;

public class MessageService
{
    private readonly IMessengerStore _store;
    private readonly StatusService _statusService;
    private readonly MessageQueue _queue;

    public MessageService(IMessengerStore store, StatusService statusService, MessageQueue queue)
    {
        _store = store;
        _statusService = statusService;
        _queue = queue;
    }

    public async Task<(Message Message, bool CreatedConversation)> SendMessageAsync(
        string senderId,
        string? receiverId,
        string? conversationId,
        string text,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Message text cannot be empty.");

        var sender = await _store.GetUserAsync(senderId, ct)
            ?? throw new KeyNotFoundException($"Sender '{senderId}' does not exist.");

        Conversation conversation;
        string resolvedReceiverId;

        if (!string.IsNullOrWhiteSpace(conversationId))
        {
            conversation = await _store.GetConversationAsync(conversationId, ct)
                ?? throw new KeyNotFoundException($"Conversation '{conversationId}' does not exist.");

            if (!conversation.ParticipantIds.Contains(senderId))
                throw new InvalidOperationException("Sender is not a participant of this conversation.");

            resolvedReceiverId = conversation.ParticipantIds.First(id => id != senderId);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(receiverId))
                throw new ArgumentException("Either conversationId or receiverId is required.");

            if (senderId == receiverId)
                throw new InvalidOperationException("Cannot send a message to yourself.");

            var receiver = await _store.GetUserAsync(receiverId, ct)
                ?? throw new KeyNotFoundException($"Receiver '{receiverId}' does not exist.");

            var existing = await _store.FindDirectConversationAsync(senderId, receiver.Id, ct);
            if (existing is not null)
            {
                conversation = existing;
            }
            else
            {
                conversation = new Conversation
                {
                    Type = ConversationType.Direct,
                    ParticipantIds = [senderId, receiver.Id]
                };
                await _store.AddConversationAsync(conversation, ct);
            }
            resolvedReceiverId = receiver.Id;
        }

        var message = new Message
        {
            ConversationId = conversation.Id,
            SenderId = sender.Id,
            ReceiverId = resolvedReceiverId,
            Text = text.Trim(),
            Status = MessageStatus.Created
        };

        await _store.SaveMessageAsync(message, ct);
        await _statusService.MarkSentAsync(message.Id, ct);
        await _queue.EnqueueAsync(message.Id, ct);

        return (message, string.IsNullOrWhiteSpace(conversationId));
    }

    public Task<IReadOnlyList<Message>> GetHistoryAsync(string conversationId, CancellationToken ct = default) =>
        _store.GetConversationMessagesAsync(conversationId, ct);

    public Task<Message?> GetMessageAsync(string id, CancellationToken ct = default) =>
        _store.GetMessageAsync(id, ct);
}
