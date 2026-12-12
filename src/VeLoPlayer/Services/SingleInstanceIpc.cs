using System.IO;
using System.IO.Pipes;
using System.Text;

namespace VeLoPlayer.Services;

public static class SingleInstanceIpc
{
    public const string PipeName = "VeLoPlayer.SingleInstance.Pipe.0D8D91D6";

    public static bool TrySend(IEnumerable<string> args)
    {
        var message = string.Join("\n", args.Where(a => !string.IsNullOrWhiteSpace(a)));
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
                client.Connect(700);
                using var writer = new global::System.IO.StreamWriter(client, new UTF8Encoding(false)) { AutoFlush = true };
                writer.WriteLine(message.Replace("\r", string.Empty));
                return true;
            }
            catch when (attempt < 4) { Thread.Sleep(180); }
            catch { /* The owning process may still be starting or shutting down. */ }
        }
        return false;
    }

    public static async Task RunServerAsync(Action<IReadOnlyList<string>> onFiles, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            NamedPipeServerStream? server = null;
            try
            {
                server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly, 64 * 1024, 64 * 1024);
                await server.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
                using var reader = new global::System.IO.StreamReader(server, Encoding.UTF8);
                var payload = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                if (payload is not null)
                {
                    var files = payload.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    onFiles(files);
                }
            }
            catch (OperationCanceledException) { }
            catch { /* Keep IPC alive after a malformed or interrupted client. */ }
            finally { server?.Dispose(); }
        }
    }
}
