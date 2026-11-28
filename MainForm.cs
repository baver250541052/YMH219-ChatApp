using System.Net.Sockets;

namespace YMH219.ChatApp;

internal sealed class MainForm : Form
{
    private readonly ChatServer _server = new();
    private readonly ChatClient _client = new();
    private readonly TextBox _host = new() { Text = "127.0.0.1" };
    private readonly NumericUpDown _port = new() { Minimum = 1024, Maximum = 65535, Value = 5055 };
    private readonly TextBox _userName = new() { Text = "Misafir" };
    private readonly TextBox _messageInput = new();
    private readonly RichTextBox _messages = new();
    private readonly ListBox _clients = new();
    private readonly Label _status = new();
    private readonly Button _connectButton;
    private readonly Button _disconnectButton;

    public MainForm()
    {
        Text = "Local Chat | YMH 219";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1080, 720);
        MinimumSize = new Size(900, 620);
        BackColor = Color.FromArgb(18, 25, 43);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5F);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 3, BackColor = BackColor };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 126));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var heading = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = BackColor };
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        var titleStack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        titleStack.Controls.Add(new Label { Text = "LOCAL CHAT", AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 18F, FontStyle.Bold) });
        titleStack.Controls.Add(new Label { Text = "İstemci · Sunucu · TCP/IP", AutoSize = true, ForeColor = Color.FromArgb(155, 171, 197), Font = new Font("Segoe UI", 9F) });
        heading.Controls.Add(titleStack, 0, 0);
        _status.Text = "● Bağlantı yok";
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleRight;
        _status.ForeColor = Color.FromArgb(255, 184, 108);
        _status.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        heading.Controls.Add(_status, 1, 0);
        root.Controls.Add(heading, 0, 0);

        var setup = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(30, 39, 61), Padding = new Padding(16) };
        root.Controls.Add(setup, 0, 1);
        AddField(setup, "HOST / IP", _host, 0, 0, 190);
        AddField(setup, "PORT", _port, 1, 0, 105);
        AddField(setup, "KULLANICI ADI", _userName, 2, 0, 190);
        Button startServer = MakeButton("SUNUCUYU BAŞLAT", Color.FromArgb(29, 154, 119), 144);
        startServer.Location = new Point(18, 70);
        startServer.Click += async (_, _) => await StartServerAsync();
        setup.Controls.Add(startServer);
        _connectButton = MakeButton("BAĞLAN", Color.FromArgb(108, 92, 231), 112);
        _connectButton.Location = new Point(174, 70);
        _connectButton.Click += async (_, _) => await ConnectAsync();
        setup.Controls.Add(_connectButton);
        _disconnectButton = MakeButton("KES", Color.FromArgb(68, 81, 105), 80);
        _disconnectButton.Location = new Point(296, 70);
        _disconnectButton.Enabled = false;
        _disconnectButton.Click += async (_, _) => await DisconnectAsync();
        setup.Controls.Add(_disconnectButton);
        setup.Controls.Add(new Label { Text = "Aynı bilgisayarda denemek için sunucuyu başlatın, sonra 127.0.0.1 adresine bağlanın.", AutoSize = true, ForeColor = Color.FromArgb(155, 171, 197), Font = new Font("Segoe UI", 8.5F), Location = new Point(405, 78) });

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = BackColor, Padding = new Padding(0, 12, 0, 0) };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 75));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        root.Controls.Add(content, 0, 2);

        var chat = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.FromArgb(30, 39, 61), Padding = new Padding(16) };
        chat.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        chat.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        _messages.Dock = DockStyle.Fill;
        _messages.ReadOnly = true;
        _messages.BorderStyle = BorderStyle.None;
        _messages.BackColor = Color.FromArgb(24, 32, 51);
        _messages.ForeColor = Color.FromArgb(225, 233, 245);
        _messages.Font = new Font("Consolas", 10F);
        chat.Controls.Add(_messages, 0, 0);
        var compose = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0, 10, 0, 0) };
        compose.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        compose.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126));
        _messageInput.Dock = DockStyle.Fill;
        _messageInput.BackColor = Color.FromArgb(24, 32, 51);
        _messageInput.ForeColor = Color.White;
        _messageInput.BorderStyle = BorderStyle.FixedSingle;
        _messageInput.Font = new Font("Segoe UI", 10F);
        _messageInput.PlaceholderText = "Mesajınızı yazın…";
        _messageInput.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SendMessageAsync(); } };
        compose.Controls.Add(_messageInput, 0, 0);
        Button send = MakeButton("GÖNDER", Color.FromArgb(108, 92, 231), 114);
        send.Dock = DockStyle.Fill;
        send.Click += async (_, _) => await SendMessageAsync();
        compose.Controls.Add(send, 1, 0);
        chat.Controls.Add(compose, 0, 1);
        content.Controls.Add(chat, 0, 0);

        var roster = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(30, 39, 61), Padding = new Padding(14), Margin = new Padding(12, 0, 0, 0) };
        roster.Controls.Add(new Label { Text = "BAĞLI İSTEMCİLER", Dock = DockStyle.Top, Height = 31, ForeColor = Color.FromArgb(155, 171, 197), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) });
        _clients.Dock = DockStyle.Fill;
        _clients.BackColor = Color.FromArgb(24, 32, 51);
        _clients.ForeColor = Color.FromArgb(225, 233, 245);
        _clients.BorderStyle = BorderStyle.None;
        roster.Controls.Add(_clients);
        content.Controls.Add(roster, 1, 0);

        _server.MessageReceived += message => Ui(() => AppendMessage(message));
        _server.ClientsChanged += clients => Ui(() => { _clients.Items.Clear(); _clients.Items.AddRange(clients.Cast<object>().ToArray()); });
        _server.StatusChanged += message => Ui(() => SetStatus(message));
        _client.MessageReceived += message => Ui(() => { if (!_server.IsRunning) AppendMessage(message); });
        _client.StatusChanged += message => Ui(() => SetStatus(message));
        FormClosed += (_, _) => { _ = _client.DisposeAsync(); _ = _server.DisposeAsync(); };
    }

    private static void AddField(Control parent, string label, Control input, int index, int top, int width)
    {
        int left = 18 + index * 205;
        parent.Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = Color.FromArgb(155, 171, 197), Font = new Font("Segoe UI", 8F, FontStyle.Bold), Location = new Point(left, top + 1) });
        input.Location = new Point(left, top + 23);
        input.Width = width;
        input.Height = 30;
        input.BackColor = Color.FromArgb(24, 32, 51);
        input.ForeColor = Color.White;
        parent.Controls.Add(input);
    }

    private static Button MakeButton(string text, Color color, int width)
    {
        var button = new Button { Text = text, Width = width, Height = 34, BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Cursor = Cursors.Hand };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private async Task StartServerAsync()
    {
        try
        {
            await _server.StartAsync((int)_port.Value);
        }
        catch (Exception ex) when (ex is SocketException or InvalidOperationException or ArgumentOutOfRangeException)
        {
            SetStatus($"Sunucu başlatılamadı: {ex.Message}");
            MessageBox.Show(this, $"Sunucu başlatılamadı. Portun kullanımda olmadığını kontrol edin.\n\n{ex.Message}", "Bağlantı hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    internal void PrepareDemoScreenshot()
    {
        _userName.Text = "Baver";
        _clients.Items.Add("Baver  ·  127.0.0.1 (örnek)");
        _clients.Items.Add("Misafir  ·  127.0.0.1 (örnek)");
        _messages.Text = $"{DateTime.Now:HH:mm:ss}  Sistem: Ekran görüntüsü önizlemesi\r\n{DateTime.Now:HH:mm:ss}  Baver: Merhaba! Bu yerel sohbet örneği.\r\n{DateTime.Now:HH:mm:ss}  Misafir: Selam!\r\n";
        SetStatus("Bağlantı yok · örnek sohbet görünümü");
    }

    private async Task ConnectAsync()
    {
        try
        {
            await _client.ConnectAsync(_host.Text.Trim(), (int)_port.Value, _userName.Text.Trim());
            _connectButton.Enabled = false;
            _disconnectButton.Enabled = true;
            _messageInput.Focus();
        }
        catch (Exception ex) when (ex is SocketException or IOException or InvalidOperationException or ArgumentException or OperationCanceledException)
        {
            SetStatus($"Bağlanılamadı: {ex.Message}");
            MessageBox.Show(this, $"Sunucuya bağlanılamadı. Host ve portu kontrol edin.\n\n{ex.Message}", "Bağlantı hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task DisconnectAsync()
    {
        await _client.DisconnectAsync();
        _connectButton.Enabled = true;
        _disconnectButton.Enabled = false;
    }

    private async Task SendMessageAsync()
    {
        string text = _messageInput.Text.Trim();
        if (text.Length == 0) return;
        try
        {
            await _client.SendMessageAsync(text);
            _messageInput.Clear();
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or SocketException or OperationCanceledException)
        {
            SetStatus($"Mesaj gönderilemedi: {ex.Message}");
        }
    }

    private void AppendMessage(ChatMessage message)
    {
        _messages.AppendText(message.DisplayText + Environment.NewLine);
        _messages.SelectionStart = _messages.TextLength;
        _messages.ScrollToCaret();
    }

    private void SetStatus(string text)
    {
        _status.Text = $"● {text}";
        bool failed = text.Contains("hata", StringComparison.OrdinalIgnoreCase) || text.Contains("kesildi", StringComparison.OrdinalIgnoreCase);
        bool active = text.Contains("bağlandı", StringComparison.OrdinalIgnoreCase) || text.Contains("dinliyor", StringComparison.OrdinalIgnoreCase);
        _status.ForeColor = failed ? Color.FromArgb(255, 119, 131) : active ? Color.FromArgb(119, 215, 181) : Color.FromArgb(255, 184, 108);
    }

    private void Ui(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired) BeginInvoke(action);
        else action();
    }
}
