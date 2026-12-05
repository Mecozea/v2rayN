using System.Buffers.Binary;
using System.IO.Pipes;
using System.Security.Principal;
using Microsoft.Win32;

namespace v2rayN.Common;

internal sealed class WindowsSubscriptionProtocol : IDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private readonly NamedPipeServerStream _server;

    public WindowsSubscriptionProtocol(string executableKey)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User
            ?? throw new InvalidOperationException("Windows user identity is unavailable.");
        var security = new PipeSecurity();
        // Restrict access to this user; medium integrity also permits a browser launch
        // to forward a link when this user's existing client is elevated for TUN.
        security.SetSecurityDescriptorSddlForm($"D:P(A;;GA;;;{user.Value})S:(ML;;NW;;;ME)");
        _server = NamedPipeServerStreamAcl.Create(
            GetPipeName(executableKey), PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous,
            4096, 4096, security, HandleInheritability.None, (PipeAccessRights)0);
    }

    public static bool RegisterCurrentUser()
    {
        try
        {
            var executable = Utils.GetExePath();
            if (string.IsNullOrEmpty(executable) || executable.Contains('"'))
            {
                return false;
            }
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\v2rayn");
            key.SetValue(string.Empty, "URL:v2rayN subscription");
            key.SetValue("URL Protocol", string.Empty);
            using var icon = key.CreateSubKey("DefaultIcon");
            icon.SetValue(string.Empty, $"\"{executable}\",0");
            using var command = key.CreateSubKey(@"shell\open\command");
            command.SetValue(string.Empty, $"\"{executable}\" \"%1\"");
            return true;
        }
        catch
        {
            Logging.SaveLog("Unable to register the v2rayn subscription protocol for this Windows user.");
            return false;
        }
    }

    public void Start(Func<string, bool> receive)
    {
        _ = ListenAsync(receive, _stop.Token);
    }

    public static async Task<bool> ForwardAsync(string executableKey, string value)
    {
        if (!SubscriptionImportUri.TryParse(value, out _))
        {
            return false;
        }
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await using var pipe = new NamedPipeClientStream(
                ".", GetPipeName(executableKey), PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(timeout.Token).ConfigureAwait(false);
            var payload = Encoding.UTF8.GetBytes(value);
            var header = new byte[sizeof(int)];
            BinaryPrimitives.WriteInt32LittleEndian(header, payload.Length);
            await pipe.WriteAsync(header, timeout.Token).ConfigureAwait(false);
            await pipe.WriteAsync(payload, timeout.Token).ConfigureAwait(false);
            var acknowledgement = new byte[1];
            await pipe.ReadExactlyAsync(acknowledgement, timeout.Token).ConfigureAwait(false);
            return acknowledgement[0] == 1;
        }
        catch
        {
            // The URI can carry a subscription token. Never log its value or an I/O exception containing it.
            return false;
        }
    }

    private async Task ListenAsync(Func<string, bool> receive, CancellationToken stop)
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                await _server.WaitForConnectionAsync(stop).ConfigureAwait(false);
                try
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
                    timeout.CancelAfter(TimeSpan.FromSeconds(5));
                    var header = new byte[sizeof(int)];
                    await _server.ReadExactlyAsync(header, timeout.Token).ConfigureAwait(false);
                    var length = BinaryPrimitives.ReadInt32LittleEndian(header);
                    if (length <= 0 || length > SubscriptionImportUri.MaxLength * 4)
                    {
                        continue;
                    }
                    var payload = new byte[length];
                    await _server.ReadExactlyAsync(payload, timeout.Token).ConfigureAwait(false);
                    var value = Encoding.UTF8.GetString(payload);
                    var accepted = SubscriptionImportUri.TryParse(value, out _) && receive(value);
                    await _server.WriteAsync(new byte[] { accepted ? (byte)1 : (byte)0 }, timeout.Token).ConfigureAwait(false);
                }
                catch (Exception error) when (error is IOException or OperationCanceledException or ObjectDisposedException)
                {
                    // Disconnect malformed or stalled senders, then accept another request.
                }
                finally
                {
                    if (_server.IsConnected)
                    {
                        _server.Disconnect();
                    }
                }
            }
        }
        catch (Exception error) when (stop.IsCancellationRequested
            && error is OperationCanceledException or ObjectDisposedException or IOException)
        {
        }
        catch
        {
            Logging.SaveLog("The Windows subscription protocol listener stopped.");
        }
    }

    private static string GetPipeName(string executableKey)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User
            ?? throw new InvalidOperationException("Windows user identity is unavailable.");
        return $"v2rayN-subscription-{executableKey}-{user.Value}";
    }

    public void Dispose()
    {
        _stop.Cancel();
        _server.Dispose();
        _stop.Dispose();
    }
}
