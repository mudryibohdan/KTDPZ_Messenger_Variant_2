namespace Lab_2_Messenger.Models;

public class Conversation
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public ConversationType Type { get; set; } = ConversationType.Direct;
    public List<string> ParticipantIds { get; set; } = [];
}
