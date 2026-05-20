namespace Lab_2_Messenger.Models;

public record CreateUserRequest(string Name);

public record CreateUserResponse(string Id, string Name);

public record SendMessageRequest(
    string? ConversationId,
    string SenderId,
    string? ReceiverId,
    string Text);

public record SendMessageResponse(
    string MessageId,
    string ConversationId,
    string Status,
    DateTime Timestamp);

public record MessageDto(
    string Id,
    string ConversationId,
    string SenderId,
    string Text,
    string Status,
    DateTime CreatedAt);

public record StatusResponse(string MessageId, string Status, DateTime UpdatedAt);

public record AckRequest(string UserId);

public record ConversationResponse(string Id, string Type, IReadOnlyList<string> ParticipantIds);

public record ErrorResponse(string Error, string? Detail = null);
