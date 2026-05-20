using Lab_2_Messenger.Models;
using Microsoft.EntityFrameworkCore;

namespace Lab_2_Messenger.Storage;

public class SqliteMessengerStore : IMessengerStore
{
    private readonly MessengerDbContext _db;

    public SqliteMessengerStore(MessengerDbContext db) => _db = db;

    public async Task<User?> GetUserAsync(string id, CancellationToken ct = default)
    {
        var entity = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
        return entity is null ? null : EntityMapper.ToModel(entity);
    }

    public async Task<IReadOnlyList<User>> GetAllUsersAsync(CancellationToken ct = default)
    {
        var entities = await _db.Users.AsNoTracking().OrderBy(u => u.Name).ToListAsync(ct);
        return entities.Select(EntityMapper.ToModel).ToList();
    }

    public async Task<User> AddUserAsync(User user, CancellationToken ct = default)
    {
        _db.Users.Add(EntityMapper.ToEntity(user));
        await _db.SaveChangesAsync(ct);
        return user;
    }

    public async Task<Conversation?> GetConversationAsync(string id, CancellationToken ct = default)
    {
        var entity = await _db.Conversations.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        return entity is null ? null : EntityMapper.ToModel(entity);
    }

    public async Task<Conversation?> FindDirectConversationAsync(string userA, string userB, CancellationToken ct = default)
    {
        var all = await _db.Conversations.AsNoTracking().Where(c => c.Type == "direct").ToListAsync(ct);
        foreach (var entity in all)
        {
            var conv = EntityMapper.ToModel(entity);
            if (conv.ParticipantIds.Contains(userA) && conv.ParticipantIds.Contains(userB))
                return conv;
        }
        return null;
    }

    public async Task<Conversation> AddConversationAsync(Conversation conversation, CancellationToken ct = default)
    {
        _db.Conversations.Add(EntityMapper.ToEntity(conversation));
        await _db.SaveChangesAsync(ct);
        return conversation;
    }

    public async Task<Message?> GetMessageAsync(string id, CancellationToken ct = default)
    {
        var entity = await _db.Messages.FirstOrDefaultAsync(m => m.Id == id, ct);
        return entity is null ? null : EntityMapper.ToModel(entity);
    }

    public async Task<Message> SaveMessageAsync(Message message, CancellationToken ct = default)
    {
        var existing = await _db.Messages.FirstOrDefaultAsync(m => m.Id == message.Id, ct);
        if (existing is null)
            _db.Messages.Add(EntityMapper.ToEntity(message));
        else
        {
            existing.ConversationId = message.ConversationId;
            existing.SenderId = message.SenderId;
            existing.ReceiverId = message.ReceiverId;
            existing.Text = message.Text;
            existing.CreatedAt = message.CreatedAt;
            existing.Status = message.Status.ToString();
            existing.DeliveryAttempts = message.DeliveryAttempts;
        }
        await _db.SaveChangesAsync(ct);
        return message;
    }

    public async Task<IReadOnlyList<Message>> GetConversationMessagesAsync(string conversationId, CancellationToken ct = default)
    {
        var entities = await _db.Messages.AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);
        return entities.Select(EntityMapper.ToModel).ToList();
    }
}
