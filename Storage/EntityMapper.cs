using System.Text.Json;
using Lab_2_Messenger.Models;

namespace Lab_2_Messenger.Storage;

internal static class EntityMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static User ToModel(UserEntity e) => new() { Id = e.Id, Name = e.Name };

    public static UserEntity ToEntity(User m) => new() { Id = m.Id, Name = m.Name };

    public static Conversation ToModel(ConversationEntity e) => new()
    {
        Id = e.Id,
        Type = e.Type.Equals("group", StringComparison.OrdinalIgnoreCase) ? ConversationType.Group : ConversationType.Direct,
        ParticipantIds = JsonSerializer.Deserialize<List<string>>(e.ParticipantIdsJson, JsonOptions) ?? []
    };

    public static ConversationEntity ToEntity(Conversation c) => new()
    {
        Id = c.Id,
        Type = c.Type == ConversationType.Group ? "group" : "direct",
        ParticipantIdsJson = JsonSerializer.Serialize(c.ParticipantIds, JsonOptions)
    };

    public static Message ToModel(MessageEntity e) => new()
    {
        Id = e.Id,
        ConversationId = e.ConversationId,
        SenderId = e.SenderId,
        ReceiverId = e.ReceiverId,
        Text = e.Text,
        CreatedAt = e.CreatedAt,
        Status = Enum.Parse<MessageStatus>(e.Status, ignoreCase: true),
        DeliveryAttempts = e.DeliveryAttempts
    };

    public static MessageEntity ToEntity(Message m) => new()
    {
        Id = m.Id,
        ConversationId = m.ConversationId,
        SenderId = m.SenderId,
        ReceiverId = m.ReceiverId,
        Text = m.Text,
        CreatedAt = m.CreatedAt,
        Status = m.Status.ToString(),
        DeliveryAttempts = m.DeliveryAttempts
    };
}
