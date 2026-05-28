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
        ClientSize = new Size(820, 600);
        Font = new Font("Segoe UI", 10F);

        var connectionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 96,
            Padding = new Padding(12),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        connectionPanel.Controls.Add(new Label { Text = "Server", AutoSize = true, Padding = new Padding(0, 7, 4, 0) });
        txtHost = new TextBox { Text = "127.0.0.1", Width = 130 };
        connectionPanel.Controls.Add(txtHost);

        connectionPanel.Controls.Add(new Label { Text = "Port", AutoSize = true, Padding = new Padding(14, 7, 4, 0) });
        nudPort = new NumericUpDown { Minimum = 1024, Maximum = 65535, Value = 5000, Width = 90 };
        connectionPanel.Controls.Add(nudPort);

        connectionPanel.Controls.Add(new Label { Text = "Tên", AutoSize = true, Padding = new Padding(14, 7, 4, 0) });
        txtName = new TextBox { Text = $"Player{Random.Shared.Next(100, 999)}", Width = 150 };
        connectionPanel.Controls.Add(txtName);

        btnConnect = new Button { Text = "Kết nối", Width = 100, Height = 32, Margin = new Padding(14, 0, 4, 0) };
        btnConnect.Click += async (_, _) => await ConnectAsync();
        connectionPanel.Controls.Add(btnConnect);

        connectionPanel.Controls.Add(new Label { Text = "Dự đoán", AutoSize = true, Padding = new Padding(0, 42, 4, 0) });
        nudGuess = new NumericUpDown { Minimum = int.MinValue, Maximum = int.MaxValue, Width = 120, Margin = new Padding(0, 36, 4, 0) };
        connectionPanel.Controls.Add(nudGuess);

        btnGuess = new Button { Text = "Gửi", Width = 92, Height = 32, Enabled = false, Margin = new Padding(10, 36, 4, 0) };
        btnGuess.Click += async (_, _) => await SendGuessAsync((int)nudGuess.Value);
        connectionPanel.Controls.Add(btnGuess);

        chkAutoPlay = new CheckBox { Text = "Tự động chơi", AutoSize = true, Margin = new Padding(14, 42, 4, 0), Enabled = false };
        connectionPanel.Controls.Add(chkAutoPlay);

        lblCooldown = new Label { Text = "Có thể gửi", AutoSize = true, Padding = new Padding(14, 42, 0, 0) };
        connectionPanel.Controls.Add(lblCooldown);

        Controls.Add(connectionPanel);

        var infoPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 105,
            Padding = new Padding(12),
            ColumnCount = 2,
            RowCount = 2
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
        Controls.Add(infoPanel);

        txtMessages = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 10F)
        };
        Controls.Add(txtMessages);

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
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(10),
            TextAlign = ContentAlignment.MiddleLeft
        };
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
                    BeginInvoke(() => HandleServerMessage(message));
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            BeginInvoke(() => AppendMessage($"Mất kết nối: {ex.Message}"));
        }
        finally
        {
            BeginInvoke(Disconnect);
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
            AppendMessage("Đã lưu lịch sử vào history.txt. Chương trình sẽ đóng.");
            Task.Delay(2000).ContinueWith(_ => BeginInvoke(Close));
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

    private void SaveHistory(string serverHistory)
    {
        var content = string.IsNullOrWhiteSpace(serverHistory) ? _serverHistory.ToString() : serverHistory;
        var path = Path.Combine(AppContext.BaseDirectory, "history.txt");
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
