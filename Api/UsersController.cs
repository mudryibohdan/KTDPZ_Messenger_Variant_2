using Lab_2_Messenger.Models;
using Lab_2_Messenger.Services;
using Microsoft.AspNetCore.Mvc;

namespace Lab_2_Messenger.Api;

[ApiController]
[Route("users")]
public class UsersController : ControllerBase
{
    private readonly UserService _users;

    public UsersController(UserService users) => _users = users;

    [HttpPost]
    public async Task<ActionResult<CreateUserResponse>> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        try
        {
            var user = await _users.CreateUserAsync(request.Name, ct);
            return Ok(new CreateUserResponse(user.Id, user.Name));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(ex.Message));
        }
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CreateUserResponse>>> List(CancellationToken ct)
    {
        var users = await _users.GetAllUsersAsync(ct);
        return Ok(users.Select(u => new CreateUserResponse(u.Id, u.Name)));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CreateUserResponse>> Get(string id, CancellationToken ct)
    {
        var user = await _users.GetUserAsync(id, ct);
        if (user is null)
            return NotFound(new ErrorResponse($"User '{id}' does not exist."));
        return Ok(new CreateUserResponse(user.Id, user.Name));
    }
}
