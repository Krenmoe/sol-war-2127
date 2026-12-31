using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using SolWar.Core;

namespace SolWar.Game.Net;

public sealed class OnlineSession : IDisposable
{
    public const int DefaultPort = 21270;

    private readonly ConcurrentQueue<NetEnvelope> _inbox = new();
    private readonly List<TcpClient> _clients = [];
    private TcpListener? _listener;
    private TcpClient? _server;
    private CancellationTokenSource? _cts;
    private readonly object _gate = new();

    public bool IsHost { get; private set; }
    public bool IsConnected { get; private set; }
    public int LocalSlot { get; private set; }
    public int PlayerCount { get; private set; } = 2;
    public string Status { get; private set; } = "";
    public List<string> LobbyNames { get; } = [];

    public void Host(int playerCount, string name, int port = DefaultPort)
    {
        Dispose();
        IsHost = true;
        PlayerCount = Math.Clamp(playerCount, 2, 4);
        LocalSlot = 0;
        LobbyNames.Clear();
        LobbyNames.Add(name);
        _cts = new CancellationTokenSource();
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();
        IsConnected = true;
        Status = $"Hosting on port {port}. Waiting for {PlayerCount - 1} more commander(s).";
        _ = Task.Run(() => AcceptLoop(_cts.Token));
    }

    public void Join(string host, string name, int port = DefaultPort)
    {
        Dispose();
        IsHost = false;
        _cts = new CancellationTokenSource();
        _server = new TcpClient();
        _server.Connect(host, port);
        IsConnected = true;
        Status = "Connected. Waiting for host.";
        Send(_server, new NetEnvelope { Type = "hello", Name = name });
        _ = Task.Run(() => ReadLoop(_server, _cts.Token));
    }

    public bool TryDequeue(out NetEnvelope envelope) => _inbox.TryDequeue(out envelope!);

    public void Broadcast(NetEnvelope envelope)
    {
        lock (_gate)
        {
            foreach (var client in _clients.ToList())
            {
                Send(client, envelope);
            }
        }
    }

    public void SendToHost(NetEnvelope envelope)
    {
        if (_server is not null)
        {
            Send(_server, envelope);
        }
    }

    public void Dispose()
    {
        try { _cts?.Cancel(); } catch { /* ignore */ }
        try { _listener?.Stop(); } catch { /* ignore */ }
        lock (_gate)
        {
            foreach (var client in _clients)
            {
                try { client.Close(); } catch { /* ignore */ }
            }

            _clients.Clear();
        }

        try { _server?.Close(); } catch { /* ignore */ }
        _listener = null;
        _server = null;
        IsConnected = false;
    }

    private async Task AcceptLoop(CancellationToken token)
    {
        while (!token.IsCancellationRequested && _listener is not null)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(token);
                lock (_gate)
                {
                    if (_clients.Count >= PlayerCount - 1)
                    {
                        client.Close();
                        continue;
                    }

                    _clients.Add(client);
                }

                _ = Task.Run(() => ReadLoop(client, token), token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Status = ex.Message;
            }
        }
    }

    private async Task ReadLoop(TcpClient client, CancellationToken token)
    {
        try
        {
            using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            while (!token.IsCancellationRequested && client.Connected)
            {
                var line = await reader.ReadLineAsync(token);
                if (line is null)
                {
                    break;
                }

                var envelope = NetCommandBus.DeserializeEnvelope(line);
                if (IsHost && envelope.Type == "hello")
                {
                    int slot;
                    lock (_gate)
                    {
                        slot = LobbyNames.Count;
                        LobbyNames.Add(string.IsNullOrWhiteSpace(envelope.Name) ? $"Commander {slot + 1}" : envelope.Name);
                    }

                    Send(client, new NetEnvelope { Type = "welcome", Slot = slot, PlayerCount = PlayerCount });
                    Broadcast(new NetEnvelope
                    {
                        Type = "lobby",
                        PlayerCount = PlayerCount,
                        Payload = string.Join("|", LobbyNames)
                    });
                    Status = $"Lobby {LobbyNames.Count}/{PlayerCount}";
                    if (LobbyNames.Count >= PlayerCount)
                    {
                        Status = "All commanders connected. Host can start.";
                    }
                }

                _inbox.Enqueue(envelope);
            }
        }
        catch (Exception ex)
        {
            Status = "Connection lost: " + ex.Message;
            IsConnected = false;
        }
    }

    private static void Send(TcpClient client, NetEnvelope envelope)
    {
        try
        {
            var json = NetCommandBus.SerializeEnvelope(envelope) + "\n";
            var bytes = Encoding.UTF8.GetBytes(json);
            client.GetStream().Write(bytes);
        }
        catch
        {
            // Dropped peers are noticed on the next read.
        }
    }
}
