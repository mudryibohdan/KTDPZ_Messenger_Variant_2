using Lab_2_Messenger.Models;
using Lab_2_Messenger.Storage;

namespace Lab_2_Messenger.Services;

public class UserService
{
    private readonly IMessengerStore _store;

    public UserService(IMessengerStore store) => _store = store;

    public async Task<User> CreateUserAsync(string name, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("User name cannot be empty.");

        var user = new User { Name = name.Trim() };
        return await _store.AddUserAsync(user, ct);
    }

    public Task<User?> GetUserAsync(string id, CancellationToken ct = default) =>
        _store.GetUserAsync(id, ct);

    public Task<IReadOnlyList<User>> GetAllUsersAsync(CancellationToken ct = default) =>
        _store.GetAllUsersAsync(ct);
}
