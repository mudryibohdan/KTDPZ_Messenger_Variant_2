using Lab_2_Messenger.Models;
using Lab_2_Messenger.Services;
using Microsoft.AspNetCore.Mvc;

namespace Lab_2_Messenger.Api;

[ApiController]
public class MessagesController : ControllerBase
{
    private readonly MessageService _messages;
    private readonly StatusService _status;

    public MessagesController(MessageService messages, StatusService status)
    {
        _messages = messages;
        _status = status;
    }

    [HttpPost("messages")]
    public async Task<ActionResult<SendMessageResponse>> Send([FromBody] SendMessageRequest request, CancellationToken ct)
    {
        try
        {
            var (message, _) = await _messages.SendMessageAsync(
                request.SenderId,
                request.ReceiverId,
                request.ConversationId,
                request.Text,
                ct);

            return Accepted(new SendMessageResponse(
                message.Id,
                message.ConversationId,
                message.Status.ToString().ToLowerInvariant(),
                message.CreatedAt));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ErrorResponse(ex.Message));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ErrorResponse(ex.Message));
        }
    }

    [HttpGet("messages/{id}/status")]
    public async Task<ActionResult<StatusResponse>> GetStatus(string id, CancellationToken ct)
    {
        var message = await _messages.GetMessageAsync(id, ct);
        if (message is null)
            return NotFound(new ErrorResponse($"Message '{id}' does not exist."));

        return Ok(new StatusResponse(
            message.Id,
            message.Status.ToString().ToLowerInvariant(),
            message.CreatedAt));
    }

    [HttpPost("messages/{id}/ack/read")]
    public async Task<ActionResult<StatusResponse>> AckRead(string id, [FromBody] AckRequest request, CancellationToken ct)
    {
        try
        {
            var message = await _status.MarkReadAsync(id, request.UserId, ct);
            return Ok(new StatusResponse(
                message.Id,
                message.Status.ToString().ToLowerInvariant(),
                DateTime.UtcNow));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ErrorResponse(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ErrorResponse(ex.Message));
        }
    }
}
