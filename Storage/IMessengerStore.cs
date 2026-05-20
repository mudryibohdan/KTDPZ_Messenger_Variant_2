using Lab_2_Messenger.Models;

namespace Lab_2_Messenger.Storage;

public interface IMessengerStore
{
    Task<User?> GetUserAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<User>> GetAllUsersAsync(CancellationToken ct = default);
    Task<User> AddUserAsync(User user, CancellationToken ct = default);
    Task<Conversation?> GetConversationAsync(string id, CancellationToken ct = default);
    Task<Conversation?> FindDirectConversationAsync(string userA, string userB, CancellationToken ct = default);
    Task<Conversation> AddConversationAsync(Conversation conversation, CancellationToken ct = default);
    Task<Message?> GetMessageAsync(string id, CancellationToken ct = default);
    Task<Message> SaveMessageAsync(Message message, CancellationToken ct = default);
    Task<IReadOnlyList<Message>> GetConversationMessagesAsync(string conversationId, CancellationToken ct = default);
}
