using System.Buffers.Binary;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace KawaiiLauncher;

internal sealed class DiscordRichPresenceClient : IDisposable
{
    private NamedPipeClientStream? _pipe;
    public bool IsConnected => _pipe?.IsConnected == true;

    public async Task ConnectAsync(string applicationId, string imageKey)
    {
        if (!ulong.TryParse(applicationId, out _))
            throw new ArgumentException("The Application ID must contain only digits.", nameof(applicationId));

        Dispose();
        _pipe = await ConnectPipeAsync();

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var handshake = JsonSerializer.SerializeToUtf8Bytes(new { v = 1, client_id = applicationId });
        await WriteFrameAsync(0, handshake, timeout.Token);

        var response = await ReadFrameAsync(timeout.Token);
        using var responseJson = JsonDocument.Parse(response.Payload);
        if (!responseJson.RootElement.TryGetProperty("evt", out var evt) ||
            evt.GetString() != "READY")
        {
            Dispose();
            throw new InvalidOperationException("Discord did not accept the Rich Presence handshake.");
        }

        var activity = new Dictionary<string, object?>
        {
            ["name"] = "Kawaii",
            ["type"] = 0,
            ["details"] = "Playing Kawaii",
            ["state"] = "Active on kwi.us.ci",
            ["instance"] = false,
        };
        if (!string.IsNullOrWhiteSpace(imageKey))
        {
            activity["assets"] = new { large_image = imageKey, large_text = "Kawaii" };
        }

        var command = JsonSerializer.SerializeToUtf8Bytes(new
        {
            cmd = "SET_ACTIVITY",
            args = new
            {
                pid = Environment.ProcessId,
                activity,
            },
            nonce = Guid.NewGuid().ToString("N"),
        });

        await WriteFrameAsync(1, command, timeout.Token);
        var activityResponse = await ReadFrameAsync(timeout.Token);
        using var activityJson = JsonDocument.Parse(activityResponse.Payload);
        if (activityJson.RootElement.TryGetProperty("evt", out var activityEvent) &&
            activityEvent.ValueKind == JsonValueKind.String &&
            activityEvent.GetString() == "ERROR")
        {
            var message = activityJson.RootElement
                .GetProperty("data")
                .GetProperty("message")
                .GetString();
            Dispose();
            throw new InvalidOperationException(message ?? "Discord rejected the activity.");
        }
    }

    private static async Task<NamedPipeClientStream> ConnectPipeAsync()
    {
        Exception? lastError = null;
        for (var index = 0; index < 10; index++)
        {
            var pipe = new NamedPipeClientStream(".", $"discord-ipc-{index}", PipeDirection.InOut, PipeOptions.Asynchronous);
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(700));
                await pipe.ConnectAsync(timeout.Token);
                return pipe;
            }
            catch (Exception exception) when (exception is IOException or TimeoutException or OperationCanceledException)
            {
                lastError = exception;
                pipe.Dispose();
            }
        }

        throw new InvalidOperationException(
            "Open the Discord desktop app, then try again.",
            lastError);
    }

    private async Task WriteFrameAsync(int opcode, byte[] payload, CancellationToken cancellationToken)
    {
        if (_pipe is null || !_pipe.IsConnected)
            throw new InvalidOperationException("The Discord IPC connection is closed.");

        var header = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(0, 4), opcode);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(4, 4), payload.Length);
        await _pipe.WriteAsync(header, cancellationToken);
        await _pipe.WriteAsync(payload, cancellationToken);
        await _pipe.FlushAsync(cancellationToken);
    }

    private async Task<(int Opcode, byte[] Payload)> ReadFrameAsync(CancellationToken cancellationToken)
    {
        if (_pipe is null)
            throw new InvalidOperationException("The Discord IPC connection is closed.");

        var header = new byte[8];
        await ReadExactlyAsync(_pipe, header, cancellationToken);
        var opcode = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(0, 4));
        var length = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4, 4));
        if (length is < 0 or > 1024 * 1024)
            throw new InvalidDataException("Discord sent an invalid IPC response.");

        var payload = new byte[length];
        await ReadExactlyAsync(_pipe, payload, cancellationToken);
        return (opcode, payload);
    }

    private static async Task ReadExactlyAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset), cancellationToken);
            if (read == 0)
                throw new EndOfStreamException("Discord closed its IPC connection.");
            offset += read;
        }
    }

    public void Dispose()
    {
        _pipe?.Dispose();
        _pipe = null;
    }
}
