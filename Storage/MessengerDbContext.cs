using Lab_2_Messenger.Models;
using Microsoft.EntityFrameworkCore;

namespace Lab_2_Messenger.Storage;

public class MessengerDbContext : DbContext
{
    public MessengerDbContext(DbContextOptions<MessengerDbContext> options) : base(options) { }

    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<ConversationEntity> Conversations => Set<ConversationEntity>();
    public DbSet<MessageEntity> Messages => Set<MessageEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
        });

        modelBuilder.Entity<ConversationEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ParticipantIdsJson).IsRequired();
        });

        modelBuilder.Entity<MessageEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Text).IsRequired();
            e.HasIndex(x => x.ConversationId);
            e.HasIndex(x => x.SenderId);
        });
    }
}

public class UserEntity
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class ConversationEntity
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = "direct";
    public string ParticipantIdsJson { get; set; } = "[]";
}

public class MessageEntity
{
    public string Id { get; set; } = string.Empty;
    public string ConversationId { get; set; } = string.Empty;
    public string SenderId { get; set; } = string.Empty;
    public string ReceiverId { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = MessageStatus.Created.ToString();
    public int DeliveryAttempts { get; set; }
}
