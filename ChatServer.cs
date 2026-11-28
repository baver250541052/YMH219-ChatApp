using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace YMH219.ChatApp;

internal sealed class ChatServer : IAsyncDisposable
{
    private readonly ConcurrentDictionary<TcpClient, ClientSession> _clients = new();
    private TcpListener? _listener;
    private CancellationTokenSource? _stop;
    private Task? _acceptTask;

    public event Action<ChatMessage>? MessageReceived;
    public event Action<IReadOnlyCollection<string>>? ClientsChanged;
    public event Action<string>? StatusChanged;
    public bool IsRunning => _listener is not null;

    public Task StartAsync(int port)
    {
        if (IsRunning)
            throw new InvalidOperationException("Sunucu zaten çalışıyor.");

        _stop = new CancellationTokenSource();
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();
        _acceptTask = AcceptLoopAsync(_listener, _stop.Token);
        StatusChanged?.Invoke($"Sunucu {port} portunda dinliyor");
        return Task.CompletedTask;
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                TcpClient client = await listener.AcceptTcpClientAsync(token);
                _ = HandleClientAsync(client, token);
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (SocketException) when (token.IsCancellationRequested) { }
        catch (SocketException ex)
        {
            StatusChanged?.Invoke($"Sunucu hatası: {ex.Message}");
        }
    }

    private async Task HandleClientAsync(TcpClient tcpClient, CancellationToken token)
    {
        ClientSession? session = null;
        try
        {
            session = new ClientSession(tcpClient);
            string? helloLine = await session.ReadLineAsync(token);
            ClientPacket? hello = helloLine is null ? null : JsonSerializer.Deserialize<ClientPacket>(helloLine);
            string name = CleanUserName(hello?.UserName);
            session.UserName = name;
            if (!_clients.TryAdd(tcpClient, session))
                return;

            PublishClients();
            await BroadcastAsync(new ChatMessage("system", "Sistem", $"{name} sohbete katıldı.", DateTimeOffset.Now), token);
            while (!token.IsCancellationRequested)
            {
                string? line = await session.ReadLineAsync(token);
                if (line is null) break;
                ClientPacket? packet = JsonSerializer.Deserialize<ClientPacket>(line);
                if (packet?.Kind != "message" || string.IsNullOrWhiteSpace(packet.Text)) continue;
                await BroadcastAsync(new ChatMessage("message", name, packet.Text.Trim(), DateTimeOffset.Now), token);
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (IOException) { }
        catch (SocketException) { }
        catch (JsonException ex)
        {
            StatusChanged?.Invoke($"Geçersiz ileti alındı: {ex.Message}");
        }
        finally
        {
            if (_clients.TryRemove(tcpClient, out ClientSession? removed))
            {
                await removed.DisposeAsync();
                PublishClients();
                await BroadcastAsync(new ChatMessage("system", "Sistem", $"{removed.UserName} sohbetten ayrıldı.", DateTimeOffset.Now), CancellationToken.None);
            }
            else
            {
                if (session is not null) await session.DisposeAsync();
                else tcpClient.Dispose();
            }
        }
    }

    private async Task BroadcastAsync(ChatMessage message, CancellationToken token)
    {
        MessageReceived?.Invoke(message);
        string line = JsonSerializer.Serialize(message);
        foreach (ClientSession client in _clients.Values)
        {
            try { await client.SendLineAsync(line, token); }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException)
            {
                StatusChanged?.Invoke($"{client.UserName} bağlantısı kesildi.");
            }
        }
    }

    private void PublishClients() => ClientsChanged?.Invoke(_clients.Values
        .Select(client => $"{client.UserName}  ·  {client.RemoteAddress}")
        .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
        .ToArray());

    private static string CleanUserName(string? name)
    {
        string clean = (name ?? "").Trim();
        if (clean.Length == 0) clean = "Misafir";
        return clean.Length > 24 ? clean[..24] : clean;
    }

    public async Task StopAsync()
    {
        TcpListener? listener = _listener;
        CancellationTokenSource? stop = _stop;
        _listener = null;
        _stop = null;
        listener?.Stop();
        stop?.Cancel();

        foreach ((TcpClient tcp, ClientSession session) in _clients.ToArray())
        {
            _clients.TryRemove(tcp, out _);
            await session.DisposeAsync();
        }
        PublishClients();
        if (_acceptTask is not null)
        {
            try { await _acceptTask; }
            catch (OperationCanceledException) { }
        }
        _acceptTask = null;
        stop?.Dispose();
        StatusChanged?.Invoke("Sunucu durduruldu");
    }

    public async ValueTask DisposeAsync() => await StopAsync();

    private sealed class ClientSession(TcpClient client) : IAsyncDisposable
    {
        private readonly StreamReader _reader = new(client.GetStream(), Encoding.UTF8, false, 1024, leaveOpen: true);
        private readonly StreamWriter _writer = new(client.GetStream(), new UTF8Encoding(false), 1024, leaveOpen: true) { AutoFlush = true };
        private readonly SemaphoreSlim _sendLock = new(1, 1);

        public string UserName { get; set; } = "Misafir";
        public string RemoteAddress => client.Client.RemoteEndPoint?.ToString() ?? "Yerel ağ";
        public ValueTask<string?> ReadLineAsync(CancellationToken token) => _reader.ReadLineAsync(token);

        public async Task SendLineAsync(string line, CancellationToken token)
        {
            await _sendLock.WaitAsync(token);
            try { await _writer.WriteLineAsync(line.AsMemory(), token); }
            finally { _sendLock.Release(); }
        }

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            _reader.Dispose();
            await _writer.DisposeAsync();
            _sendLock.Dispose();
        }
    }
}
