using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace GuessServer;

public partial class Form1 : Form
{
    private readonly object _syncRoot = new();
    private readonly List<ClientSession> _clients = [];
    private readonly Dictionary<string, PlayerStats> _stats = new(StringComparer.OrdinalIgnoreCase);
    private readonly Random _random = new();
    private readonly StringBuilder _history = new();

    private TcpListener? _listener;
    private CancellationTokenSource? _serverCts;
    private int _round;
    private int _maxRounds = 5;
    private int _rangeMin;
    private int _rangeMax;
    private int _secretNumber;
    private bool _roundSolved;

    private NumericUpDown nudPort = null!;
    private NumericUpDown nudRounds = null!;
    private Button btnStart = null!;
    private Button btnStop = null!;
    private Label lblStatus = null!;
    private Label lblSecret = null!;
    private Label lblRange = null!;
    private Label lblPlayers = null!;
    private Label lblRound = null!;
    private TextBox txtHistory = null!;

    public Form1()
    {
        InitializeComponent();
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Server - Game đoán số";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(900, 620);
        Font = new Font("Segoe UI", 10F);

        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 58,
            Padding = new Padding(12),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        topPanel.Controls.Add(new Label { Text = "Port", AutoSize = true, Padding = new Padding(0, 7, 4, 0) });
        nudPort = new NumericUpDown { Minimum = 1024, Maximum = 65535, Value = 5000, Width = 90 };
        topPanel.Controls.Add(nudPort);

        topPanel.Controls.Add(new Label { Text = "Số lượt", AutoSize = true, Padding = new Padding(18, 7, 4, 0) });
        nudRounds = new NumericUpDown { Minimum = 5, Maximum = 50, Value = 5, Width = 70 };
        topPanel.Controls.Add(nudRounds);

        btnStart = new Button { Text = "Bắt đầu", Width = 100, Height = 32, Margin = new Padding(18, 0, 4, 0) };
        btnStart.Click += async (_, _) => await StartServerAsync();
        topPanel.Controls.Add(btnStart);

        btnStop = new Button { Text = "Dừng", Width = 100, Height = 32, Enabled = false };
        btnStop.Click += (_, _) => StopServer();
        topPanel.Controls.Add(btnStop);

        lblStatus = new Label { Text = "Chưa chạy", AutoSize = true, Padding = new Padding(18, 7, 0, 0) };
        topPanel.Controls.Add(lblStatus);
        Controls.Add(topPanel);

        var infoPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 115,
            Padding = new Padding(12),
            ColumnCount = 2,
            RowCount = 2
        };
        infoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        infoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        infoPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        infoPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        lblSecret = CreateInfoLabel("Số cần tìm: -");
        lblRange = CreateInfoLabel("Phạm vi: -");
        lblPlayers = CreateInfoLabel("Người chơi: 0");
        lblRound = CreateInfoLabel("Lượt chơi: 0/0");
        infoPanel.Controls.Add(lblSecret, 0, 0);
        infoPanel.Controls.Add(lblRange, 1, 0);
        infoPanel.Controls.Add(lblPlayers, 0, 1);
        infoPanel.Controls.Add(lblRound, 1, 1);
        Controls.Add(infoPanel);

        txtHistory = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 10F)
        };
        Controls.Add(txtHistory);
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

    private async Task StartServerAsync()
    {
        btnStart.Enabled = false;
        nudPort.Enabled = false;
        nudRounds.Enabled = false;
        btnStop.Enabled = true;

        _maxRounds = (int)nudRounds.Value;
        _serverCts = new CancellationTokenSource();
        _listener = new TcpListener(IPAddress.Any, (int)nudPort.Value);
        _listener.Start();

        lock (_syncRoot)
        {
            _clients.Clear();
            _stats.Clear();
            _history.Clear();
            _round = 0;
        }

        AddHistory($"Server started on port {nudPort.Value}.");
        StartNewRound();
        lblStatus.Text = "Đang chạy";

        try
        {
            while (!_serverCts.IsCancellationRequested)
            {
                var tcpClient = await _listener.AcceptTcpClientAsync(_serverCts.Token);
                _ = Task.Run(() => HandleClientAsync(tcpClient, _serverCts.Token));
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (Exception ex)
        {
            AddHistory($"Server error: {ex.Message}");
        }
    }

    private async Task HandleClientAsync(TcpClient tcpClient, CancellationToken token)
    {
        var session = new ClientSession(tcpClient);

        try
        {
            using var reader = new StreamReader(tcpClient.GetStream(), Encoding.UTF8);
            using var writer = new StreamWriter(tcpClient.GetStream(), new UTF8Encoding(false)) { AutoFlush = true };
            session.Writer = writer;

            while (!token.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(token);
                if (line is null)
                {
                    break;
                }

                var message = JsonSerializer.Deserialize<ClientMessage>(line);
                if (message is null)
                {
                    continue;
                }

                if (message.Type == "join")
                {
                    session.Name = MakeUniqueName(message.Name);
                    lock (_syncRoot)
                    {
                        _clients.Add(session);
                        _stats.TryAdd(session.Name, new PlayerStats());
                    }

                    AddHistory($"{session.Name} joined the game.");
                    await SendAsync(session, CreateStateMessage($"Xin chào {session.Name}."));
                    await BroadcastAsync(CreateStateMessage($"{session.Name} đã tham gia."));
                    UpdateDashboard();
                }
                else if (message.Type == "guess" && session.Name.Length > 0)
                {
                    await ProcessGuessAsync(session.Name, message.Guess);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            AddHistory($"{session.DisplayName} disconnected: {ex.Message}");
        }
        finally
        {
            lock (_syncRoot)
            {
                _clients.Remove(session);
            }

            tcpClient.Close();
            if (session.Name.Length > 0)
            {
                AddHistory($"{session.Name} left the game.");
                await BroadcastAsync(CreateStateMessage($"{session.Name} đã rời phòng."));
            }

            UpdateDashboard();
        }
    }

    private async Task ProcessGuessAsync(string playerName, int? guess)
    {
        if (guess is null)
        {
            return;
        }

        ServerMessage? winMessage = null;
        string response;

        lock (_syncRoot)
        {
            if (_roundSolved || _round == 0 || _round > _maxRounds)
            {
                return;
            }

            var stats = _stats[playerName];
            if (guess.Value <= _rangeMin || guess.Value >= _rangeMax)
            {
                stats.WrongGuesses++;
                stats.Score -= 1;
                response = $"{playerName} đoán {guess}, ngoài phạm vi ({_rangeMin}, {_rangeMax}).";
            }
            else if (guess.Value == _secretNumber)
            {
                _roundSolved = true;
                stats.Wins++;
                stats.Score += 10;
                response = $"{playerName} đoán đúng số {_secretNumber} và thắng lượt {_round}.";
                winMessage = CreateStateMessage(response, "winner", playerName);
            }
            else
            {
                stats.WrongGuesses++;
                stats.Score -= 1;
                var hint = guess.Value < _secretNumber ? "nhỏ hơn" : "lớn hơn";
                response = $"{playerName} đoán {guess}, {hint} số cần tìm.";
            }
        }

        AddHistory(response);

        if (winMessage is not null)
        {
            await BroadcastAsync(winMessage);
            await Task.Delay(1500);

            if (_round >= _maxRounds)
            {
                await EndGameAsync();
            }
            else
            {
                StartNewRound();
                await BroadcastAsync(CreateStateMessage($"Bắt đầu lượt {_round}."));
            }
        }
        else
        {
            await BroadcastAsync(CreateStateMessage(response));
        }
    }

    private void StartNewRound()
    {
        lock (_syncRoot)
        {
            _round++;
            _rangeMin = _random.Next(1, 80);
            _rangeMax = _rangeMin + _random.Next(25, 101);
            _secretNumber = _random.Next(_rangeMin + 1, _rangeMax);
            _roundSolved = false;
        }

        AddHistory($"Round {_round}/{_maxRounds}: find x where {_rangeMin} < x < {_rangeMax}.");
        UpdateDashboard();
    }

    private async Task EndGameAsync()
    {
        var champion = GetChampionText();
        AddHistory($"Game ended. {champion}");

        var uploadResult = await UploadHistoryAsync(_history.ToString());
        if (uploadResult.Length > 0)
        {
            AddHistory(uploadResult);
        }

        await BroadcastAsync(new ServerMessage
        {
            Type = "gameover",
            Text = $"Trò chơi kết thúc. {champion}",
            Min = _rangeMin,
            Max = _rangeMax,
            Round = _round,
            MaxRounds = _maxRounds,
            Players = _clients.Count,
            History = _history.ToString()
        });

        await Task.Delay(2000);
        BeginInvoke(Close);
    }

    private string GetChampionText()
    {
        lock (_syncRoot)
        {
            if (_stats.Count == 0)
            {
                return "Không có người thắng chung cuộc.";
            }

            var champion = _stats
                .OrderByDescending(item => item.Value.Wins)
                .ThenBy(item => item.Value.WrongGuesses)
                .ThenByDescending(item => item.Value.Score)
                .First();

            return $"Thắng chung cuộc: {champion.Key} (đúng {champion.Value.Wins}, sai {champion.Value.WrongGuesses}, điểm {champion.Value.Score}).";
        }
    }

    private async Task<string> UploadHistoryAsync(string history)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["content"] = history
            });
            var response = await http.PostAsync("https://ctxt.io/new", content);
            return response.IsSuccessStatusCode
                ? $"History uploaded to ctxt.io: {response.RequestMessage?.RequestUri}"
                : $"Could not upload history to ctxt.io: HTTP {(int)response.StatusCode}.";
        }
        catch (Exception ex)
        {
            return $"Could not upload history to ctxt.io: {ex.Message}";
        }
    }

    private ServerMessage CreateStateMessage(string text, string type = "state", string? winner = null)
    {
        lock (_syncRoot)
        {
            return new ServerMessage
            {
                Type = type,
                Text = text,
                Min = _rangeMin,
                Max = _rangeMax,
                Round = _round,
                MaxRounds = _maxRounds,
                Players = _clients.Count,
                Winner = winner,
                History = _history.ToString()
            };
        }
    }

    private async Task BroadcastAsync(ServerMessage message)
    {
        List<ClientSession> clients;
        lock (_syncRoot)
        {
            clients = [.. _clients];
        }

        foreach (var client in clients)
        {
            await SendAsync(client, message);
        }

        UpdateDashboard();
    }

    private static async Task SendAsync(ClientSession session, ServerMessage message)
    {
        if (session.Writer is null)
        {
            return;
        }

        try
        {
            var json = JsonSerializer.Serialize(message);
            await session.Writer.WriteLineAsync(json);
        }
        catch
        {
        }
    }

    private string MakeUniqueName(string? rawName)
    {
        var baseName = string.IsNullOrWhiteSpace(rawName) ? "Player" : rawName.Trim();
        lock (_syncRoot)
        {
            if (!_stats.ContainsKey(baseName))
            {
                return baseName;
            }

            var index = 2;
            while (_stats.ContainsKey($"{baseName}{index}"))
            {
                index++;
            }

            return $"{baseName}{index}";
        }
    }

    private void AddHistory(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        lock (_syncRoot)
        {
            _history.AppendLine(line);
        }

        if (IsHandleCreated)
        {
            BeginInvoke(() =>
            {
                txtHistory.AppendText(line + Environment.NewLine);
            });
        }
    }

    private void UpdateDashboard()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        BeginInvoke(() =>
        {
            lock (_syncRoot)
            {
                lblSecret.Text = $"Số cần tìm: {_secretNumber}";
                lblRange.Text = $"Phạm vi: {_rangeMin} < x < {_rangeMax}";
                lblPlayers.Text = $"Người chơi: {_clients.Count}";
                lblRound.Text = $"Lượt chơi: {_round}/{_maxRounds}";
            }
        });
    }

    private void StopServer()
    {
        _serverCts?.Cancel();
        _listener?.Stop();

        lock (_syncRoot)
        {
            foreach (var client in _clients)
            {
                client.TcpClient.Close();
            }

            _clients.Clear();
        }

        btnStart.Enabled = true;
        nudPort.Enabled = true;
        nudRounds.Enabled = true;
        btnStop.Enabled = false;
        lblStatus.Text = "Đã dừng";
        UpdateDashboard();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        StopServer();
        base.OnFormClosing(e);
    }

    private sealed class ClientSession(TcpClient tcpClient)
    {
        public TcpClient TcpClient { get; } = tcpClient;
        public StreamWriter? Writer { get; set; }
        public string Name { get; set; } = "";
        public string DisplayName => Name.Length == 0 ? "Unknown client" : Name;
    }

    private sealed class PlayerStats
    {
        public int Wins { get; set; }
        public int WrongGuesses { get; set; }
        public int Score { get; set; }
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
