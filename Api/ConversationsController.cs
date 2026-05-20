using Lab_2_Messenger.Models;
using Lab_2_Messenger.Services;
using Lab_2_Messenger.Storage;
using Microsoft.AspNetCore.Mvc;

namespace Lab_2_Messenger.Api;

[ApiController]
[Route("conversations")]
public class ConversationsController : ControllerBase
{
    private readonly MessageService _messages;
    private readonly IMessengerStore _store;

    public ConversationsController(MessageService messages, IMessengerStore store)
    {
        _messages = messages;
        _store = store;
    }

    [HttpGet("direct")]
    public async Task<ActionResult<ConversationResponse>> FindDirect(
        [FromQuery] string userA,
        [FromQuery] string userB,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userA) || string.IsNullOrWhiteSpace(userB))
            return BadRequest(new ErrorResponse("userA and userB are required."));

        var conversation = await _store.FindDirectConversationAsync(userA, userB, ct);
        if (conversation is null)
            return NotFound(new ErrorResponse("No conversation between these users yet."));

        return Ok(new ConversationResponse(
            conversation.Id,
            conversation.Type.ToString().ToLowerInvariant(),
            conversation.ParticipantIds));
    }

    [HttpGet("{id}/messages")]
    public async Task<ActionResult<IEnumerable<MessageDto>>> GetMessages(string id, CancellationToken ct)
    {
        var conversation = await _store.GetConversationAsync(id, ct);
        if (conversation is null)
            return NotFound(new ErrorResponse($"Conversation '{id}' does not exist."));

        var messages = await _messages.GetHistoryAsync(id, ct);
        var dtos = messages.Select(m => new MessageDto(
            m.Id,
            m.ConversationId,
            m.SenderId,
            m.Text,
            m.Status.ToString().ToLowerInvariant(),
            m.CreatedAt));

        return Ok(dtos);
    }
}
