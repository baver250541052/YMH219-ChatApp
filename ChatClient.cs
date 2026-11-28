using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace YMH219.ChatApp;

internal sealed class ChatClient : IAsyncDisposable
{
    private TcpClient? _tcpClient;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private CancellationTokenSource? _stop;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private Task? _readTask;

    public event Action<ChatMessage>? MessageReceived;
    public event Action<string>? StatusChanged;
    public bool IsConnected => _tcpClient?.Connected == true;

    public async Task ConnectAsync(string host, int port, string userName)
    {
        if (IsConnected) throw new InvalidOperationException("Zaten bağlısınız.");

        var client = new TcpClient();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            await client.ConnectAsync(host, port, timeout.Token);
            _tcpClient = client;
            NetworkStream stream = client.GetStream();
            _reader = new StreamReader(stream, Encoding.UTF8, false, 1024, leaveOpen: true);
            _writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, leaveOpen: true) { AutoFlush = true };
            _stop = new CancellationTokenSource();
            await WritePacketAsync(new ClientPacket("hello", UserName: userName), _stop.Token);
            StatusChanged?.Invoke($"{host}:{port} adresine bağlandı");
            _readTask = ReadLoopAsync(_stop.Token);
        }
        catch
        {
            client.Dispose();
            _tcpClient = null;
            throw;
        }
    }

    public async Task SendMessageAsync(string text)
    {
        if (!IsConnected || _stop is null)
            throw new InvalidOperationException("Önce sunucuya bağlanın.");
        await WritePacketAsync(new ClientPacket("message", Text: text), _stop.Token);
    }

    private async Task WritePacketAsync(ClientPacket packet, CancellationToken token)
    {
        if (_writer is null) throw new InvalidOperationException("Bağlantı akışı hazır değil.");
        string line = JsonSerializer.Serialize(packet);
        await _sendLock.WaitAsync(token);
        try { await _writer.WriteLineAsync(line.AsMemory(), token); }
        finally { _sendLock.Release(); }
    }

    private async Task ReadLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested && _reader is not null)
            {
                string? line = await _reader.ReadLineAsync(token);
                if (line is null) break;
                ChatMessage? message = JsonSerializer.Deserialize<ChatMessage>(line);
                if (message is not null) MessageReceived?.Invoke(message);
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (IOException ex) { StatusChanged?.Invoke($"Bağlantı kesildi: {ex.Message}"); }
        catch (SocketException ex) { StatusChanged?.Invoke($"Ağ hatası: {ex.Message}"); }
        finally
        {
            if (!token.IsCancellationRequested)
                StatusChanged?.Invoke("Sunucu bağlantıyı kapattı");
        }
    }

    public async Task DisconnectAsync()
    {
        CancellationTokenSource? stop = _stop;
        _stop = null;
        stop?.Cancel();
        _tcpClient?.Close();
        if (_readTask is not null)
        {
            try { await _readTask.WaitAsync(TimeSpan.FromSeconds(1)); }
            catch (Exception ex) when (ex is OperationCanceledException or TimeoutException or IOException or ObjectDisposedException) { }
        }
        _tcpClient?.Dispose();
        _tcpClient = null;
        _reader?.Dispose();
        if (_writer is not null) await _writer.DisposeAsync();
        _reader = null;
        _writer = null;
        _readTask = null;
        stop?.Dispose();
        StatusChanged?.Invoke("Bağlantı kesildi");
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
        _sendLock.Dispose();
    }
}
