using System.Threading.Channels;
using Lab_2_Messenger.Models;

namespace Lab_2_Messenger.Services;
public class MessageQueue
{
    private readonly Channel<string> _channel = Channel.CreateUnbounded<string>();

    public ValueTask EnqueueAsync(string messageId, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(messageId, ct);

    public IAsyncEnumerable<string> ReadAllAsync(CancellationToken ct = default) =>
        _channel.Reader.ReadAllAsync(ct);
}
