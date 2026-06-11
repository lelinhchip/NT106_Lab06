using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace GuessClient;

public partial class Form1 : Form
{
    private readonly Random _random = new();
    private readonly HashSet<int> _triedNumbers = [];
    private readonly StringBuilder _serverHistory = new();

    private TcpClient? _tcpClient;
    private StreamWriter? _writer;
    private CancellationTokenSource? _clientCts;
    private System.Windows.Forms.Timer _cooldownTimer = null!;
    private System.Windows.Forms.Timer _autoPlayTimer = null!;

    private int _cooldownSeconds;
    private int _rangeMin;
    private int _rangeMax;
    private int _round;
    private bool _connected;

    private TextBox txtHost = null!;
    private NumericUpDown nudPort = null!;
    private TextBox txtName = null!;
    private NumericUpDown nudGuess = null!;
    private Button btnConnect = null!;
    private Button btnGuess = null!;
    private CheckBox chkAutoPlay = null!;
    private Label lblStatus = null!;
    private Label lblRange = null!;
    private Label lblRound = null!;
    private Label lblPlayers = null!;
    private Label lblCooldown = null!;
    private TextBox txtMessages = null!;

    public Form1()
    {
        InitializeComponent();
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Client - Game đoán số";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(940, 660);
        ClientSize = new Size(940, 660);
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.FromArgb(247, 250, 252);

        var accent = Color.FromArgb(5, 150, 105);
        var secondary = Color.FromArgb(14, 165, 233);
        var ink = Color.FromArgb(15, 23, 42);
        var muted = Color.FromArgb(100, 116, 139);

        Controls.Clear();
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = BackColor
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 154F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        Controls.Add(root);

        var headerPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(6, 78, 59),
            Padding = new Padding(24, 14, 24, 14)
        };

        var title = new Label
        {
            Text = "CLIENT ĐOÁN SỐ",
            Dock = DockStyle.Top,
            Height = 44,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 17F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var subtitle = new Label
        {
            Text = "Nhập dự đoán, theo dõi phạm vi và bật tự động chơi khi cần demo nhiều client",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(209, 250, 229),
            Font = new Font("Segoe UI", 10F),
            TextAlign = ContentAlignment.MiddleLeft
        };
        headerPanel.Controls.Add(subtitle);
        headerPanel.Controls.Add(title);
        root.Controls.Add(headerPanel, 0, 0);

        var connectionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 18, 24, 14),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = Color.White
        };

        connectionPanel.Controls.Add(CreateFieldLabel("Server"));
        txtHost = new TextBox { Text = "127.0.0.1", Width = 150, Height = 34, BorderStyle = BorderStyle.FixedSingle };
        connectionPanel.Controls.Add(txtHost);

        connectionPanel.Controls.Add(CreateFieldLabel("Port", 18));
        nudPort = new NumericUpDown { Minimum = 1024, Maximum = 65535, Value = 5000, Width = 96, Height = 34 };
        connectionPanel.Controls.Add(nudPort);

        connectionPanel.Controls.Add(CreateFieldLabel("Tên", 18));
        txtName = new TextBox { Text = $"Player{Random.Shared.Next(100, 999)}", Width = 160, Height = 34, BorderStyle = BorderStyle.FixedSingle };
        connectionPanel.Controls.Add(txtName);

        btnConnect = new Button { Text = "Kết nối", Width = 112, Height = 38, Margin = new Padding(18, 0, 4, 0) };
        StyleButton(btnConnect, accent, Color.White);
        btnConnect.Click += async (_, _) => await ConnectAsync();
        connectionPanel.Controls.Add(btnConnect);

        connectionPanel.SetFlowBreak(btnConnect, true);

        connectionPanel.Controls.Add(CreateFieldLabel("Dự đoán", 0, 18));
        nudGuess = new NumericUpDown { Minimum = int.MinValue, Maximum = int.MaxValue, Width = 130, Height = 34, Margin = new Padding(0, 16, 4, 0) };
        connectionPanel.Controls.Add(nudGuess);

        btnGuess = new Button { Text = "Gửi", Width = 96, Height = 38, Enabled = false, Margin = new Padding(12, 14, 4, 0) };
        StyleButton(btnGuess, secondary, Color.White);
        btnGuess.Click += async (_, _) => await SendGuessAsync((int)nudGuess.Value);
        connectionPanel.Controls.Add(btnGuess);

        chkAutoPlay = new CheckBox
        {
            Text = "Tự động chơi",
            AutoSize = true,
            Margin = new Padding(18, 22, 4, 0),
            Enabled = false,
            ForeColor = ink,
            Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold)
        };
        connectionPanel.Controls.Add(chkAutoPlay);

        lblCooldown = new Label
        {
            Text = "Có thể gửi",
            AutoSize = false,
            Width = 150,
            Height = 38,
            Margin = new Padding(18, 14, 0, 0),
            BackColor = Color.FromArgb(236, 253, 245),
            ForeColor = Color.FromArgb(4, 120, 87),
            Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        };
        connectionPanel.Controls.Add(lblCooldown);

        root.Controls.Add(connectionPanel, 0, 1);

        var infoPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 18, 24, 14),
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.FromArgb(247, 250, 252)
        };
        infoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        infoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        infoPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        infoPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        lblStatus = CreateInfoLabel("Chưa kết nối");
        lblRange = CreateInfoLabel("Phạm vi: -");
        lblRound = CreateInfoLabel("Lượt chơi: -");
        lblPlayers = CreateInfoLabel("Người chơi: 0");
        infoPanel.Controls.Add(lblStatus, 0, 0);
        infoPanel.Controls.Add(lblRange, 1, 0);
        infoPanel.Controls.Add(lblRound, 0, 1);
        infoPanel.Controls.Add(lblPlayers, 1, 1);
        root.Controls.Add(infoPanel, 0, 2);

        var messagesPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 10, 24, 24),
            BackColor = Color.FromArgb(247, 250, 252)
        };

        var messagesTitle = new Label
        {
            Text = "Thông báo từ server",
            Dock = DockStyle.Top,
            Height = 34,
            ForeColor = ink,
            Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };

        txtMessages = new TextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(15, 23, 42),
            ForeColor = Color.FromArgb(226, 232, 240),
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 10.5F)
        };
        messagesPanel.Controls.Add(txtMessages);
        messagesPanel.Controls.Add(messagesTitle);
        root.Controls.Add(messagesPanel, 0, 3);

        _cooldownTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _cooldownTimer.Tick += (_, _) => TickCooldown();

        _autoPlayTimer = new System.Windows.Forms.Timer { Interval = 800 };
        _autoPlayTimer.Tick += async (_, _) => await TryAutoPlayAsync();
        _autoPlayTimer.Start();
    }

    private static Label CreateInfoLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = false,
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(15, 23, 42),
            Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
            Margin = new Padding(0, 0, 12, 12),
            Padding = new Padding(16, 10, 16, 10),
            TextAlign = ContentAlignment.MiddleLeft
        };
    }

    private static Label CreateFieldLabel(string text, int leftMargin = 0, int topMargin = 8)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            ForeColor = Color.FromArgb(71, 85, 105),
            Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
            Margin = new Padding(leftMargin, topMargin, 8, 0)
        };
    }

    private static void StyleButton(Button button, Color backColor, Color foreColor)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = backColor;
        button.ForeColor = foreColor;
        button.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
    }

    private async Task ConnectAsync()
    {
        if (_connected)
        {
            Disconnect();
            return;
        }

        if (string.IsNullOrWhiteSpace(txtName.Text))
        {
            MessageBox.Show("Vui lòng nhập tên người chơi.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            btnConnect.Enabled = false;
            _clientCts = new CancellationTokenSource();
            _tcpClient = new TcpClient();
            await _tcpClient.ConnectAsync(txtHost.Text.Trim(), (int)nudPort.Value, _clientCts.Token);
            _tcpClient.NoDelay = true;
            _writer = new StreamWriter(_tcpClient.GetStream(), new UTF8Encoding(false)) { AutoFlush = true };
            _connected = true;

            txtHost.Enabled = false;
            nudPort.Enabled = false;
            txtName.Enabled = false;
            btnConnect.Text = "Ngắt";
            btnConnect.Enabled = true;
            btnGuess.Enabled = true;
            chkAutoPlay.Enabled = true;
            lblStatus.Text = "Đã kết nối";

            await SendAsync(new ClientMessage { Type = "join", Name = txtName.Text.Trim() });
            _ = Task.Run(() => ListenAsync(_clientCts.Token));
        }
        catch (Exception ex)
        {
            btnConnect.Enabled = true;
            MessageBox.Show($"Không thể kết nối server: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Disconnect();
        }
    }

    private async Task ListenAsync(CancellationToken token)
    {
        try
        {
            using var reader = new StreamReader(_tcpClient!.GetStream(), Encoding.UTF8);
            while (!token.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(token);
                if (line is null)
                {
                    break;
                }

                var message = JsonSerializer.Deserialize<ServerMessage>(line);
                if (message is not null)
                {
                    RunOnUi(() => HandleServerMessage(message));
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            RunOnUi(() => AppendMessage($"Mất kết nối: {ex.Message}"));
        }
        finally
        {
            RunOnUi(Disconnect);
        }
    }

    private void HandleServerMessage(ServerMessage message)
    {
        if (message.Round != _round)
        {
            _triedNumbers.Clear();
            _round = message.Round;
        }

        _rangeMin = message.Min;
        _rangeMax = message.Max;

        lblRange.Text = $"Phạm vi: {_rangeMin} < x < {_rangeMax}";
        lblRound.Text = $"Lượt chơi: {message.Round}/{message.MaxRounds}";
        lblPlayers.Text = $"Người chơi: {message.Players}";

        if (_rangeMax > _rangeMin + 1)
        {
            nudGuess.Minimum = _rangeMin + 1;
            nudGuess.Maximum = _rangeMax - 1;
            if (nudGuess.Value < nudGuess.Minimum || nudGuess.Value > nudGuess.Maximum)
            {
                nudGuess.Value = nudGuess.Minimum;
            }
        }

        AppendMessage(message.Text);

        if (message.Type == "winner")
        {
            ResetCooldown();
        }
        else if (message.Type == "gameover")
        {
            SaveHistory(message.History);
            AppendMessage($"Đã lưu lịch sử vào history_{txtName.Text.Trim()}.txt.");
            AppendMessage("Trò chơi kết thúc, bạn có thể xem lại kết quả ở trên hoặc ngắt kết nối.");
            Disconnect();
        }
    }

    private async Task SendGuessAsync(int guess)
    {
        if (!_connected || _writer is null || _cooldownSeconds > 0)
        {
            return;
        }

        _triedNumbers.Add(guess);
        await SendAsync(new ClientMessage { Type = "guess", Guess = guess });
        StartCooldown();
    }

    private async Task TryAutoPlayAsync()
    {
        if (!_connected || !chkAutoPlay.Checked || _cooldownSeconds > 0 || _rangeMax <= _rangeMin + 1)
        {
            return;
        }

        var availableNumbers = Enumerable.Range(_rangeMin + 1, _rangeMax - _rangeMin - 1)
            .Where(number => !_triedNumbers.Contains(number))
            .ToList();

        if (availableNumbers.Count == 0)
        {
            return;
        }

        var guess = availableNumbers[_random.Next(availableNumbers.Count)];
        nudGuess.Value = guess;
        await SendGuessAsync(guess);
    }

    private async Task SendAsync(ClientMessage message)
    {
        if (_writer is null)
        {
            return;
        }

        var json = JsonSerializer.Serialize(message);
        await _writer.WriteLineAsync(json);
    }

    private void StartCooldown()
    {
        _cooldownSeconds = 3;
        btnGuess.Enabled = false;
        lblCooldown.Text = $"Chờ {_cooldownSeconds}s";
        _cooldownTimer.Start();
    }

    private void TickCooldown()
    {
        _cooldownSeconds--;
        if (_cooldownSeconds <= 0)
        {
            ResetCooldown();
            return;
        }

        lblCooldown.Text = $"Chờ {_cooldownSeconds}s";
    }

    private void ResetCooldown()
    {
        _cooldownSeconds = 0;
        _cooldownTimer.Stop();
        btnGuess.Enabled = _connected;
        lblCooldown.Text = "Có thể gửi";
    }

    private void AppendMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        _serverHistory.AppendLine(line);
        txtMessages.AppendText(line + Environment.NewLine);
    }

    private void RunOnUi(Action action)
    {
        if (!IsHandleCreated)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(action);
        }
        else
        {
            action();
        }
    }

    private void SaveHistory(string serverHistory)
    {
        var content = string.IsNullOrWhiteSpace(serverHistory) ? _serverHistory.ToString() : serverHistory;
        var playerName = txtName.Text.Trim();
        var path = Path.Combine(AppContext.BaseDirectory, $"history_{playerName}.txt");
        File.WriteAllText(path, content, Encoding.UTF8);
    }

    private void Disconnect()
    {
        _clientCts?.Cancel();
        _writer?.Dispose();
        _tcpClient?.Close();
        _writer = null;
        _tcpClient = null;
        _connected = false;

        txtHost.Enabled = true;
        nudPort.Enabled = true;
        txtName.Enabled = true;
        btnConnect.Text = "Kết nối";
        btnConnect.Enabled = true;
        btnGuess.Enabled = false;
        chkAutoPlay.Enabled = false;
        chkAutoPlay.Checked = false;
        lblStatus.Text = "Chưa kết nối";
        ResetCooldown();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        Disconnect();
        base.OnFormClosing(e);
    }

    private sealed class ClientMessage
    {
        public string Type { get; set; } = "";
        public string? Name { get; set; }
        public int? Guess { get; set; }
    }

    private sealed class ServerMessage
    {
        public string Type { get; set; } = "";
        public string Text { get; set; } = "";
        public int Min { get; set; }
        public int Max { get; set; }
        public int Round { get; set; }
        public int MaxRounds { get; set; }
        public int Players { get; set; }
        public string? Winner { get; set; }
        public string History { get; set; } = "";
    }
}
