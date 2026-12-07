using PoolScoreTracker.Domain;
using PoolScoreTracker.Server;
using QRCoder;

namespace PoolScoreTracker.Ui;

/// <summary>
/// The operator's window. The top half is the scoring area, sized to be read
/// from across the room; everything below it is reference material that only
/// has to be readable at arm's length, and controls that only have to be big
/// enough to tap on a laptop touchscreen.
/// </summary>
public sealed class MainWindow : Form
{
    /// <summary>Comfortable to tap, no bigger - this is not scoreboard furniture.</summary>
    private const int TouchHeight = 46;

    /// <summary>
    /// As narrow as a phone camera will still read at arm's length. The address
    /// under it is the fallback if it will not scan.
    /// </summary>
    private const int QrSize = 116;

    /// <summary>Behind the Match settings columns: a shade off the page, so the controls read as a form.</summary>
    private static readonly Color SettingsPanel = ColorTranslator.FromHtml("#d4ddd5");

    /// <summary>The right-hand strip's width inside its padding: wide enough for the commands' labels.</summary>
    private const int StripWidth = 168;

    private static readonly Color Ink = ColorTranslator.FromHtml("#2b3846");
    private static readonly Color Paper = ColorTranslator.FromHtml("#f5f7fa");

    /// <summary>An entry in a line-up picker; a null id means the slot is empty.</summary>
    private sealed record SlotChoice(string? Id, string Label)
    {
        public override string ToString() => Label;
    }

    private readonly Session _session;
    private readonly ScoringPanel _scoring = new();
    // The commands used during play, stacked under the phone code.
    private readonly FlowLayoutPanel _actions = new()
    {
        Dock = DockStyle.Top,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Padding = new Padding(0, 10, 0, 0)
    };
    private readonly TabControl _tabs = new();
    private readonly ListView _leaders = NewList();

    // Singles and doubles races already played tonight, under the player stats.
    private readonly ListView _history = NewList();
    private readonly SplitContainer _statsSplit = new() { Orientation = Orientation.Horizontal };
    private readonly ListView _matches = NewList();

    // Fastest, slowest and average game, over the Matches list and the history.
    private readonly Label _matchesSummary = SummaryLine();
    private readonly Label _historySummary = SummaryLine();

    /// <summary>The games under a match are greyed, so the matches still read as the list.</summary>
    private static readonly Color GameRow = ColorTranslator.FromHtml("#6b7a8c");

    /// <summary>The Matches row being played, so the clock can tick in it without a refill.</summary>
    private ListViewItem? _playingRow;
    private const int TimeColumn = 7;

    private Button _undo = null!;
    private Button _reset = null!;
    private Button _bannerButton = null!;

    /// <summary>Over the settings: Edit match while in play, Start while setting up.</summary>
    private readonly Button _edit = new()
    {
        Dock = DockStyle.Right,
        Width = 170,
        TabStop = false,
        FlatStyle = FlatStyle.Flat,
        TextImageRelation = TextImageRelation.ImageBeforeText,
        Font = new Font(FontFamily.GenericSansSerif, 11f, FontStyle.Bold)
    };

    private readonly Button _playersButton = new()
    {
        Text = "Players",
        AutoSize = true,
        MinimumSize = new Size(256, 36),
        Margin = new Padding(0, 0, 0, 8),
        FlatStyle = FlatStyle.System,
        TabStop = false,
        Font = new Font(FontFamily.GenericSansSerif, 10.5f)
    };

    // Match settings: locked while the match is in play.
    private Control _settings = null!;
    private readonly Label _lockNote = new()
    {
        Dock = DockStyle.Fill,
        Padding = new Padding(8, 0, 8, 0),
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true,
        ForeColor = Ink,
        Font = new Font(FontFamily.GenericSansSerif, 10.5f)
    };

    private readonly Panel _lockBar = new()
    {
        Dock = DockStyle.Top,
        Height = TouchHeight,
        Padding = new Padding(0, 0, 0, 0),
        BackColor = ColorTranslator.FromHtml("#e6ebf1")
    };

    private readonly Button _shuffle = new()
    {
        Text = "Shuffle player order",
        AutoSize = true,
        MinimumSize = new Size(256, 36),
        Margin = new Padding(0, 6, 0, 2),
        FlatStyle = FlatStyle.System,
        TabStop = false,
        Font = new Font(FontFamily.GenericSansSerif, 10.5f)
    };

    private readonly Label _shuffleNote = new()
    {
        AutoSize = true,
        MaximumSize = new Size(260, 0),
        ForeColor = ColorTranslator.FromHtml("#6b7a8c"),
        Font = new Font(FontFamily.GenericSansSerif, 9.5f)
    };

    private PlayersDialog? _players;

    private readonly ComboBox _modeBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230, Font = new Font(FontFamily.GenericSansSerif, 11f) };
    private readonly ComboBox _breakBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230, Font = new Font(FontFamily.GenericSansSerif, 11f) };
    private readonly ComboBox _nameBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230, Font = new Font(FontFamily.GenericSansSerif, 11f) };

    private readonly Stepper _raceHome = new();
    private readonly Stepper _raceAway = new();
    private readonly Label _raceHomeLabel = new() { AutoSize = true, Padding = new Padding(0, 8, 0, 0), Font = new Font(FontFamily.GenericSansSerif, 10.5f) };
    private readonly Label _raceAwayLabel = new() { AutoSize = true, Padding = new Padding(0, 8, 0, 0), Font = new Font(FontFamily.GenericSansSerif, 10.5f) };
    private readonly FlowLayoutPanel _lineup = new() { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };

    private readonly PictureBox _qrView = new()
    {
        SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = Color.White,
        Visible = false
    };

    private readonly Label _phoneLabel = new()
    {
        ForeColor = ColorTranslator.FromHtml("#5b6b7d"),
        Font = new Font(FontFamily.GenericSansSerif, 8f)
    };

    // Scoring a rack fires several changes in a row; saving on a short delay
    // writes once when the flurry stops rather than once per keystroke.
    private readonly System.Windows.Forms.Timer _save = new() { Interval = 1200 };

    private readonly ScoreServer _server = new();

    // The clocks tick on their own; nothing in the session changes each
    // second, so this redraws the times without saving or publishing.
    private readonly System.Windows.Forms.Timer _tick = new() { Interval = 1000 };

    // How long a turned-away rack's notice stays over the scoreboard.
    private readonly System.Windows.Forms.Timer _noticeTimer = new() { Interval = 4000 };

    // The evening's pace, in a slim status bar along the bottom of the window.
    private readonly Label _pace = new()
    {
        Dock = DockStyle.Bottom,
        Height = 34,
        Padding = new Padding(14, 0, 14, 0),
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true,
        BackColor = ColorTranslator.FromHtml("#e6ebf1"),
        ForeColor = Ink,
        Font = new Font(FontFamily.GenericSansSerif, 11f)
    };

    // A phone asking to score shows up in a bar between the scoreboard and
    // the tabs - in view, but never over the score and never taking focus.
    private readonly Panel _askBar = new()
    {
        Dock = DockStyle.Top,
        Height = TouchHeight + 12,
        BackColor = ColorTranslator.FromHtml("#fbf0d9"),
        Padding = new Padding(12, 6, 8, 6),
        Visible = false
    };

    private readonly Label _askLabel = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true,
        ForeColor = Ink,
        Font = new Font(FontFamily.GenericSansSerif, 11.5f)
    };

    private int? _askingId;

    private readonly ToolTip _tips = new();

    // Phones allowed to score, under the code down the right.
    private readonly Label _scorersHeading = new()
    {
        Text = "Scoring",
        Dock = DockStyle.Top,
        AutoSize = true,
        Font = new Font(FontFamily.GenericSansSerif, 10f, FontStyle.Bold),
        ForeColor = Ink,
        Padding = new Padding(0, 14, 0, 2),
        Visible = false
    };

    private readonly FlowLayoutPanel _scorers = new()
    {
        Dock = DockStyle.Top,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink
    };
    private readonly List<ComboBox> _slots = [];

    private TabPage _settingsPage = null!;
    private TabPage _matchesPage = null!;
    private TabPage _leaderboardPage = null!;

    private string _lineupSignature = string.Empty;
    private bool _loading;

    private BannerForm? _banner;

    public MainWindow(Session session)
    {
        _session = session;

        Text = "Pool Score";
        ClientSize = new Size(960, 1000);
        MinimumSize = new Size(620, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Paper;

        BuildCommands();
        BuildTabs();

        _scoring.Dock = DockStyle.Top;
        _scoring.Height = ClientSize.Height / 2;
        _scoring.HomeDelta += (_, delta) => Score(Side.Home, delta);
        _scoring.AwayDelta += (_, delta) => Score(Side.Away, delta);
        _scoring.ActionClicked += (_, _) => PressCentre();

        // Docking resolves from the last control added outwards, so this reads
        // backwards: the pace line full width along the very bottom like a
        // status bar, the scoreboard full width at the very top, then the
        // phone strip - code and commands - down the right of what is left,
        // and the tabs filling the rest.
        Controls.Add(_tabs);
        _phoneStrip = BuildPhoneStrip();
        Controls.Add(_phoneStrip);
        Controls.Add(BuildAskBar());
        Controls.Add(_scoring);
        Controls.Add(_pace);
        Controls.Add(BuildSmallBar());

        _save.Tick += (_, _) =>
        {
            _save.Stop();
            SessionStore.Save(_session);
        };

        _tick.Tick += (_, _) => SyncPace(_session);
        _tick.Start();

        _noticeTimer.Tick += (_, _) =>
        {
            _noticeTimer.Stop();
            _scoring.Notice = string.Empty;
        };

        _session.Changed += (_, _) =>
        {
            Sync();

            // Snapshots are built here, on the UI thread, so the server never
            // reaches into the live session from a request thread.
            if (_server.Running) _server.Publish(Snapshot.From(_session, 0));

            _save.Stop();
            _save.Start();
        };

        _server.Phones.Changed += (_, _) =>
        {
            if (IsDisposed || Disposing || !IsHandleCreated) return;
            BeginInvoke(SyncPhones);
        };

        // A phone's plus or minus arrives on a request thread, and only from a
        // phone allowed here. It is handed to the UI thread and applied there
        // like a keypress - unless the game it was aimed at is no longer the
        // one being scored.
        _server.Tapped += (_, tap) =>
        {
            if (IsDisposed || Disposing || !IsHandleCreated) return;

            BeginInvoke(() =>
            {
                if (Snapshot.GameFor(_session) != tap.Game) return;

                // Turned away because that rack was just scored - tell the
                // phone that tried, not the room.
                var phone = new ScoreSource(tap.Key, tap.Name);
                if (_session.Adjust(tap.Side, tap.Delta, phone) is { } refusal)
                {
                    _server.Tell(tap.Key, refusal.MessageFor(phone));
                }
            });
        };

        // The race, a player or clearing the scores, from an allowed phone -
        // one-off matches only. Checked against the live session here, so a
        // change aimed at a match that has since become a round robin is
        // dropped, as is a player who has since left the roster.
        _server.SetupRequested += (_, change) =>
        {
            if (IsDisposed || Disposing || !IsHandleCreated) return;

            BeginInvoke(() =>
            {
                if (Snapshot.GameFor(_session) != change.Game) return;

                // The centre button is for any format. It only ever does what
                // it says at that moment - Start before a match, moving on once
                // a side has won - so a stray tap cannot touch a game in play.
                if (change.Change == SetupChange.Centre)
                {
                    _session.PressCentre();
                    return;
                }

                if (_session.IsRoundRobin) return;

                switch (change.Change)
                {
                    case SetupChange.Race:
                        _session.SetTarget(change.Side, change.Value);
                        break;

                    case SetupChange.Slot:
                        if (change.Value >= _session.Current.Lineup.Count) return;
                        if (change.Player is not null && _session.Roster.All(player => player.Id != change.Player)) return;
                        _session.SetLineupSlot(change.Value, change.Player);
                        break;

                    case SetupChange.Clear:
                        _session.ResetScores();
                        break;
                }
            });
        };

        Sync();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);

        try
        {
            // Phone sharing is a bonus; if the port is taken the app carries on.
            var started = await _server.StartAsync();

            // The window can be gone by the time the server finishes starting,
            // and an async void that touches a disposed form takes the app
            // down with it.
            if (IsDisposed || Disposing) return;

            if (!started)
            {
                _phoneLabel.Text = "Phone view unavailable - port 4174 is in use.";
                return;
            }

            _server.Publish(Snapshot.From(_session, 0));

            // The address can arrive late or change under us - a laptop opened
            // at the venue may well reach the wifi after the app is already up.
            _server.AddressesChanged += (_, _) =>
            {
                if (IsDisposed || Disposing || !IsHandleCreated) return;
                BeginInvoke(ShowPhoneAddress);
            };

            ShowPhoneAddress();
        }
        catch (Exception)
        {
            if (!IsDisposed) _phoneLabel.Text = "Phone view could not start.";
        }
    }

    /// <summary>
    /// The address and code phones scan, redrawn whenever the machine's
    /// addresses change. Without that a code made at startup outlives the
    /// address it points at, and the phone gets a page that never loads.
    /// </summary>
    private void ShowPhoneAddress()
    {
        var address = _server.Addresses.FirstOrDefault();
        if (address is null)
        {
            _phoneLabel.Text = "Phone view running, but this PC is not on a network.";
            _qrView.Visible = false;
            return;
        }

        // Shown without the scheme so it fits the narrow strip on one line
        // instead of wrapping mid-port. The code itself carries the full URL.
        _phoneLabel.Text = address.Replace("http://", string.Empty).TrimEnd('/');

        var previous = _qrView.Image;
        _qrView.Image = MakeQr(address);
        _qrView.Visible = _qrView.Image is not null;
        previous?.Dispose();
    }

    /// <summary>Scan-to-watch code for the phone view, or null if it cannot be made.</summary>
    private static Image? MakeQr(string url)
    {
        try
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
            var png = new PngByteQRCode(data).GetGraphic(8);

            using var stream = new MemoryStream(png);
            using var loaded = new Bitmap(stream);

            // Copied off the stream, which a Bitmap would otherwise keep open.
            return new Bitmap(loaded);
        }
        catch
        {
            return null; // the address line still tells them where to go
        }
    }

    /// <summary>The scoring area takes the top half, whatever the window size - or all of it in small mode.</summary>
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (!_small) _scoring.Height = ClientSize.Height / 2;
    }

    // ---------------------------------------------------------- small mode

    private bool _small;
    private Control _phoneStrip = null!;
    private Panel _smallBar = null!;
    private Rectangle _fullBounds;
    private Size? _smallSize;
    private int _scoringIndex;

    /// <summary>Client size the first time small mode is used, at 96 DPI: a scoreboard you can keep beside a game.</summary>
    private static readonly Size SmallStart = new(480, 206);

    /// <summary>
    /// The way back out of small mode: a slim strip under the scoreboard, in
    /// its colours, with the one button on it.
    /// </summary>
    private Panel BuildSmallBar()
    {
        _smallBar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = (int)Math.Round(34 * DeviceDpi / 96.0),
            BackColor = ColorTranslator.FromHtml("#2b3846"),
            Padding = new Padding(8, 2, 8, 6),
            Visible = false
        };

        var icon = (int)Math.Round(20 * DeviceDpi / 96.0);
        var full = new Button
        {
            Text = "Full size",
            Image = Icons.Render(Icons.FullSize, icon, Color.White),
            TextImageRelation = TextImageRelation.ImageBeforeText,
            Dock = DockStyle.Right,
            Width = (int)Math.Round(116 * DeviceDpi / 96.0),
            TabStop = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = ColorTranslator.FromHtml("#3d4c5c"),
            ForeColor = Color.White,
            Font = new Font(FontFamily.GenericSansSerif, 9.5f, FontStyle.Bold)
        };
        full.FlatAppearance.BorderSize = 0;
        full.Click += (_, _) => SetSmall(false);

        _smallBar.Controls.Add(full);
        return _smallBar;
    }

    /// <summary>
    /// Small mode: just the scoreboard - names, score, the plus and minus,
    /// the clocks and the centre button - in a window a fraction of the size,
    /// for a night of singles when the rest is only in the way. Everything
    /// else is hidden, not changed, and Full size puts the window back where
    /// and how it was.
    /// </summary>
    private void SetSmall(bool small)
    {
        if (small == _small) return;

        SuspendLayout();

        if (small)
        {
            _fullBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            WindowState = FormWindowState.Normal;

            // Fill has to dock after the strip along the bottom, so it goes to
            // the front of the docking order for as long as it fills.
            _scoringIndex = Controls.GetChildIndex(_scoring);
            _scoring.Dock = DockStyle.Fill;
            _scoring.BringToFront();
        }
        else
        {
            _smallSize = ClientSize;
            _scoring.Dock = DockStyle.Top;
            Controls.SetChildIndex(_scoring, _scoringIndex);
        }

        _small = small;
        _scoring.Compact = small;
        _tabs.Visible = !small;
        _phoneStrip.Visible = !small;
        _smallBar.Visible = small;

        if (small)
        {
            var scale = DeviceDpi / 96.0;
            MinimumSize = new Size((int)(360 * scale), (int)(190 * scale));
            ClientSize = _smallSize ?? new Size((int)(SmallStart.Width * scale), (int)(SmallStart.Height * scale));
        }
        else
        {
            MinimumSize = new Size(620, 700);
            Bounds = _fullBounds;
            _scoring.Height = ClientSize.Height / 2;
        }

        ResumeLayout();
        SyncPace(_session);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);

        // Whatever the debounce was still holding, write it now.
        _save.Stop();
        _tick.Stop();
        SessionStore.Save(_session);

        _banner?.Close();

        // Not awaited: the process is on its way out either way, and blocking
        // the UI thread on a shutdown handshake would only risk a deadlock.
        _ = _server.StopAsync();
    }

    /// <summary>
    /// The left and right arrows add a rack to that side; hold Alt to take one
    /// off. Handled on the form rather than on the panel so they work wherever
    /// the focus happens to be.
    ///
    /// A dropdown keeps the focus after a player or a setting is picked from
    /// it, and would take the key too - an arrow there quietly picks another
    /// player instead of scoring. Only typing has first call on it: a text
    /// field, where the arrows move the cursor, or a dropdown whose list is
    /// actually open.
    /// </summary>
    protected override bool ProcessCmdKey(ref Message message, Keys keyData)
    {
        if (Shortcuts.Read(keyData) is { } shortcut && !TypingInto(ActiveControl))
        {
            if (!Shortcuts.IsRepeat(message)) Score(shortcut.Side, shortcut.Delta);
            return true;
        }

        return base.ProcessCmdKey(ref message, keyData);
    }

    private static bool TypingInto(Control? control) =>
        control is TextBoxBase || control is ComboBox { DroppedDown: true };

    /// <summary>
    /// A rack from the PC - a button, a key, or a key in the banner. If it is
    /// turned away for following the last rack too closely, say so over the
    /// scoreboard for a few seconds.
    /// </summary>
    private void Score(Side side, int delta)
    {
        // Shows on the button that it took the press, whether it came from
        // the mouse, a key or the banner - and keeps it from being pressed
        // again for the half second a double click is caught in. Not while
        // the match is being set up: that press is only going to be refused.
        if (!_session.Editing) _scoring.Updating(side, delta);

        if (_session.Adjust(side, delta, ScoreSource.Pc) is not { } refusal) return;

        _scoring.Notice = refusal.MessageFor(ScoreSource.Pc);
        _noticeTimer.Stop();
        _noticeTimer.Start();
    }

    // ------------------------------------------------------------ building

    /// <summary>
    /// The commands used while playing, one under another beneath the phone
    /// code. Setting up has its own buttons on the Match settings tab.
    /// </summary>
    private void BuildCommands()
    {
        // Rendered at whatever this display actually needs, so the outlines stay
        // sharp on a scaled screen instead of a small bitmap stretched up.
        var icon = (int)Math.Round(22 * DeviceDpi / 96.0);

        _undo = Command("Previous match", Icons.Undo, icon, _session.UndoLastCommit);
        _reset = Command("Reset", Icons.RestartAlt, icon, ResetScores);
        _bannerButton = Command("Banner", Icons.Tv, icon, ToggleBanner);

        _actions.Controls.Add(Command("Swap break", Icons.SwapHoriz, icon, _session.SwapBreak));
        _actions.Controls.Add(Command("Reset game clock", Icons.Timer, icon, _session.ResetGameClock));
        _actions.Controls.Add(_reset);
        _actions.Controls.Add(_undo);
        _actions.Controls.Add(_bannerButton);
        _actions.Controls.Add(Command("Small mode", Icons.SmallMode, icon, () => SetSmall(true)));

        _edit.Image = Icons.Render(Icons.Edit, icon, Ink);
        _edit.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#c9b27d");
        _edit.Click += (_, _) => _session.SetEditing(!_session.Editing);

        _playersButton.Click += (_, _) => ShowPlayers();
    }

    /// <summary>
    /// The scan-to-watch code, down the right-hand side where it is always in
    /// view. It lived on the settings tab, which meant hunting for it whenever
    /// somebody new wanted to follow the game.
    ///
    /// Docked after the scoreboard on purpose, so it takes its width from the
    /// tabs below rather than narrowing the scoreboard - that is the part that
    /// has to be read from across the room.
    /// </summary>
    private Control BuildPhoneStrip()
    {
        var strip = new Panel
        {
            Dock = DockStyle.Right,
            Width = StripWidth + 12,
            BackColor = Paper,
            Padding = new Padding(6, 10, 6, 8)
        };

        // Stays hidden until the server is up and there is a code to show,
        // rather than flashing an empty white square on startup.
        _qrView.Dock = DockStyle.Top;
        _qrView.Height = QrSize;

        _phoneLabel.Dock = DockStyle.Top;
        _phoneLabel.AutoSize = true;
        _phoneLabel.MaximumSize = new Size(StripWidth, 0);
        _phoneLabel.Padding = new Padding(0, 6, 0, 0);

        var heading = Heading("Scan to watch");
        heading.Dock = DockStyle.Top;
        heading.Margin = Padding.Empty;

        // Added bottom-up: heading, then code, then the address under it, then
        // the commands, then whichever phones are allowed to score.
        strip.Controls.Add(_scorers);
        strip.Controls.Add(_scorersHeading);
        strip.Controls.Add(_actions);
        strip.Controls.Add(_phoneLabel);
        strip.Controls.Add(_qrView);
        strip.Controls.Add(heading);
        return strip;
    }

    private Control BuildAskBar()
    {
        var allow = BarButton("Allow", ColorTranslator.FromHtml("#2f7d4a"), Color.White);
        var deny = BarButton("Deny", Color.White, Ink);

        allow.Click += (_, _) => { if (_askingId is { } id) _server.Phones.Approve(id); };
        deny.Click += (_, _) => { if (_askingId is { } id) _server.Phones.Deny(id); };

        // Docked right-to-left, so Allow ends up nearest the text.
        _askBar.Controls.Add(_askLabel);
        _askBar.Controls.Add(allow);
        _askBar.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
        _askBar.Controls.Add(deny);
        return _askBar;
    }

    /// <summary>
    /// Never a tab stop, so a click on one does not leave it holding focus
    /// for the next Space or Enter meant for something else.
    /// </summary>
    private static Button BarButton(string text, Color back, Color fore)
    {
        var button = new Button
        {
            Text = text,
            Dock = DockStyle.Right,
            Width = 96,
            TabStop = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = back,
            ForeColor = fore,
            Font = new Font(FontFamily.GenericSansSerif, 11f, FontStyle.Bold)
        };

        button.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#c9b27d");
        return button;
    }

    /// <summary>
    /// Brings the ask bar and the list of scoring phones up to date. Asks are
    /// answered one at a time, oldest first, with a count of any waiting
    /// behind.
    /// </summary>
    private void SyncPhones()
    {
        var phones = _server.Phones.List();
        var waiting = phones.Where(phone => phone.Status == PhoneStatus.Pending).ToList();

        if (waiting.FirstOrDefault() is { } first)
        {
            _askingId = first.Id;
            _askLabel.Text = waiting.Count > 1
                ? $"{first.Name} wants to score  (+{waiting.Count - 1} more waiting)"
                : $"{first.Name} wants to score";
            _askBar.Visible = true;
        }
        else
        {
            _askingId = null;
            _askBar.Visible = false;
        }

        var allowed = phones.Where(phone => phone.Status == PhoneStatus.Approved).ToList();

        _scorers.SuspendLayout();
        foreach (Control old in _scorers.Controls.Cast<Control>().ToList()) old.Dispose();

        foreach (var phone in allowed)
        {
            var row = new Panel { Width = StripWidth, Height = 30, Margin = new Padding(0, 2, 0, 0) };

            var name = new Label
            {
                Text = phone.Name,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                ForeColor = Ink,
                Font = new Font(FontFamily.GenericSansSerif, 9.5f)
            };

            var remove = new Button
            {
                Text = "\u2715",
                Dock = DockStyle.Right,
                Width = 30,
                TabStop = false,
                FlatStyle = FlatStyle.Flat,
                ForeColor = ColorTranslator.FromHtml("#5b6b7d")
            };
            remove.FlatAppearance.BorderSize = 0;

            var id = phone.Id;
            remove.Click += (_, _) => _server.Phones.Revoke(id);
            _tips.SetToolTip(remove, "Stop this phone scoring");

            row.Controls.Add(name);
            row.Controls.Add(remove);
            _scorers.Controls.Add(row);
        }

        _scorersHeading.Visible = allowed.Count > 0;
        _scorers.ResumeLayout();
    }

    /// <summary>One of the commands under the phone code: icon, then label, full width.</summary>
    private static Button Command(string text, string iconPath, int iconSize, Action onClick)
    {
        var button = new Button
        {
            Text = text,
            Image = Icons.Render(iconPath, iconSize, Ink),
            TextImageRelation = TextImageRelation.ImageBeforeText,
            ImageAlign = ContentAlignment.MiddleLeft,
            TextAlign = ContentAlignment.MiddleLeft,
            Width = StripWidth,
            Height = 40,
            Margin = new Padding(0, 0, 0, 4),
            Padding = new Padding(6, 0, 0, 0),
            TabStop = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Ink,
            Font = new Font(FontFamily.GenericSansSerif, 10f)
        };

        button.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#d5dde6");
        button.Click += (_, _) => onClick();
        return button;
    }

    private void BuildTabs()
    {
        _tabs.Dock = DockStyle.Fill;

        // Tabs only have to be tappable, so the strip gets a touch-sized row
        // rather than the default sliver.
        _tabs.SizeMode = TabSizeMode.Fixed;
        _tabs.ItemSize = new Size(150, 42);
        _tabs.Padding = new Point(12, 8);
        _tabs.Font = new Font(FontFamily.GenericSansSerif, 11f);

        _settingsPage = Page("Match settings", BuildSettingsTab());
        _matchesPage = Page("Matches", WithSummary(_matches, _matchesSummary));
        _leaderboardPage = Page("Player stats", BuildStatsTab());

        // The last two only mean anything in a round robin; SyncTabs takes
        // them away for a one-off match rather than showing empty tables.
        _tabs.TabPages.Add(_settingsPage);
        _tabs.TabPages.Add(_matchesPage);
        _tabs.TabPages.Add(_leaderboardPage);

        _leaders.Columns.Add("Player", 250);
        _leaders.Columns.Add("Wins", 100);
        _leaders.Columns.Add("Possible", 110);
        _leaders.Columns.Add("Games", 110);

        _history.Columns.Add("#", 45);
        _history.Columns.Add("Finished", 90);
        _history.Columns.Add("Side A", 200);
        _history.Columns.Add("Score", 70);
        _history.Columns.Add("Side B", 200);
        _history.Columns.Add("Time", 75);

        // Narrow enough that Time still fits beside the phone strip at the
        // window's opening size, without a sideways scroll to find it.
        _matches.Columns.Add("Set", 45);
        _matches.Columns.Add("Round", 60);
        _matches.Columns.Add("Home", 180);
        _matches.Columns.Add("Score", 70);
        _matches.Columns.Add("Away", 180);
        _matches.Columns.Add("Sitting", 100);
        _matches.Columns.Add("Status", 85);
        _matches.Columns.Add("Time", 75);
    }

    /// <summary>
    /// The player stats over, in singles and doubles, the races already
    /// played tonight. A round robin has its schedule on the Matches tab, so
    /// there the history half is folded away and the stats get the lot.
    /// </summary>
    private Control BuildStatsTab()
    {
        var clear = new Button
        {
            Text = "Clear history",
            Dock = DockStyle.Right,
            Width = 130,
            TabStop = false,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Ink,
            Font = new Font(FontFamily.GenericSansSerif, 10f)
        };
        clear.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#c4ccd6");
        clear.Click += (_, _) => ClearHistory();

        var heading = Heading("History");
        heading.Dock = DockStyle.Fill;
        heading.AutoSize = false;
        heading.TextAlign = ContentAlignment.MiddleLeft;

        var bar = new Panel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(0, 4, 0, 4) };
        bar.Controls.Add(heading);
        bar.Controls.Add(clear);

        _history.Dock = DockStyle.Fill;
        _leaders.Dock = DockStyle.Fill;

        _statsSplit.Panel1.Controls.Add(_leaders);
        _statsSplit.Panel2.Controls.Add(_history);
        _statsSplit.Panel2.Controls.Add(_historySummary);
        _statsSplit.Panel2.Controls.Add(bar);
        _statsSplit.SizeChanged += (_, _) => KeepStatsSplit();
        return _statsSplit;
    }

    private static Label SummaryLine() => new()
    {
        Dock = DockStyle.Top,
        Height = 30,
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true,
        ForeColor = Ink,
        Font = new Font(FontFamily.GenericSansSerif, 10.5f)
    };

    private static Control WithSummary(Control list, Label summary)
    {
        var panel = new Panel();
        list.Dock = DockStyle.Fill;
        panel.Controls.Add(list);
        panel.Controls.Add(summary);
        return panel;
    }

    /// <summary>
    /// A match's games under it, one a row: the running score, a tick on the
    /// side that won that game, and how long it took. Laid out in whichever
    /// columns the list has for the two sides, the score and the time.
    /// </summary>
    private static IEnumerable<ListViewItem> GameRows(
        IReadOnlyList<GameTime> games, int columns, int homeColumn, int scoreColumn, int awayColumn, int timeColumn)
    {
        var home = 0;
        var away = 0;

        for (var i = 0; i < games.Count; i++)
        {
            var game = games[i];
            if (game.Winner == Side.Home) home++;
            else away++;

            var cells = Enumerable.Repeat(string.Empty, columns).ToArray();
            cells[homeColumn] = $"      Game {i + 1}" + (game.Winner == Side.Home ? "   ✓" : string.Empty);
            cells[scoreColumn] = $"{home} - {away}";
            cells[awayColumn] = game.Winner == Side.Away ? "  ✓" : string.Empty;
            cells[timeColumn] = game.Duration is { } length ? Timing.Clock(length) : "-";

            yield return new ListViewItem(cells) { ForeColor = GameRow };
        }
    }

    /// <summary>Stats over history about 40/60, whatever the window size.</summary>
    private void KeepStatsSplit()
    {
        var height = _statsSplit.Height;
        if (height < 120 || _statsSplit.Panel2Collapsed) return;
        _statsSplit.SplitterDistance = Math.Max(60, (int)(height * 0.4));
    }

    private void ClearHistory()
    {
        var answer = MessageBox.Show(this,
            $"Clear the {_session.Config.Label} history?\n\nThe match on the board is kept.",
            "Pool Score", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (answer == DialogResult.Yes) _session.ClearHistory();
    }

    /// <summary>Format, race, house rules, who plays where, and the phone code.</summary>
    private Control BuildSettingsTab()
    {
        var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 6, 0, 0) };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));

        // Each column is a softly tinted panel, so the white controls in it
        // stand out from the page rather than floating on it.
        var left = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = SettingsPanel,
            Padding = new Padding(14, 4, 8, 10),
            Margin = new Padding(0, 0, 4, 0)
        };

        _modeBox.DisplayMember = nameof(ModeConfig.Label);
        foreach (var config in Modes.All.Values) _modeBox.Items.Add(config);
        _modeBox.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading && _modeBox.SelectedItem is ModeConfig config) _session.SetMode(config.Key);
        };

        _breakBox.Items.AddRange(["Alternate break", "Winner breaks"]);
        _breakBox.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading) _session.SetBreakRule(_breakBox.SelectedIndex == 1 ? BreakRule.Winner : BreakRule.Alternate);
        };

        _nameBox.Items.AddRange(["First name", "Full name"]);
        _nameBox.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading) _session.SetNameStyle(_nameBox.SelectedIndex == 1 ? NameStyle.Full : NameStyle.First);
        };

        _raceHome.ValueChanged += (_, _) => { if (!_loading) _session.SetTarget(Side.Home, _raceHome.Value); };
        _raceAway.ValueChanged += (_, _) => { if (!_loading) _session.SetTarget(Side.Away, _raceAway.Value); };

        left.Controls.Add(Heading("Format"));
        left.Controls.Add(_modeBox);
        left.Controls.Add(_raceHomeLabel);
        left.Controls.Add(_raceHome);
        left.Controls.Add(_raceAwayLabel);
        left.Controls.Add(_raceAway);
        left.Controls.Add(Heading("Break"));
        left.Controls.Add(_breakBox);
        left.Controls.Add(Heading("Names"));
        left.Controls.Add(_nameBox);

        var right = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = SettingsPanel,
            Padding = new Padding(14, 4, 8, 10),
            Margin = new Padding(4, 0, 0, 0)
        };

        right.Controls.Add(Heading("Line-up"));
        right.Controls.Add(_playersButton);
        right.Controls.Add(_lineup);

        // The cards drawn at the start of the night: deals the players into
        // a random order, while the match is being set up.
        _shuffle.Click += (_, _) => _session.ShuffleLineup();
        right.Controls.Add(_shuffle);
        right.Controls.Add(_shuffleNote);

        split.Controls.Add(left, 0, 0);
        split.Controls.Add(right, 1, 0);

        // The whole form is switched off while the match is in play, with a
        // line above it saying why and how to get it back.
        _settings = split;
        split.Dock = DockStyle.Fill;
        _lockBar.Controls.Add(_lockNote);
        _lockBar.Controls.Add(_edit);

        var page = new Panel();
        page.Controls.Add(split);
        page.Controls.Add(_lockBar);
        return page;
    }

    private static Label Heading(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Font = new Font(FontFamily.GenericSansSerif, 11.5f, FontStyle.Bold),
        ForeColor = Ink,
        Margin = new Padding(0, 10, 0, 4)
    };

    private static TabPage Page(string text, Control content)
    {
        var page = new TabPage(text) { Padding = new Padding(6), BackColor = Color.White };
        content.Dock = DockStyle.Fill;
        page.Controls.Add(content);
        return page;
    }

    private static ListView NewList() => new()
    {
        View = View.Details,
        FullRowSelect = true,
        GridLines = false,
        HeaderStyle = ColumnHeaderStyle.Nonclickable,
        BorderStyle = BorderStyle.None,
        Font = new Font(FontFamily.GenericSansSerif, 11.5f)
    };

    // -------------------------------------------------------- roster edits

    /// <summary>
    /// Clears this format's scores. Destructive and one tap away from the
    /// scoring buttons, so it always asks first.
    /// </summary>
    private void ResetScores()
    {
        var question = _session.IsRoundRobin
            ? $"Reset all {_session.Config.Label} scores?\n\nPlayers and the line-up are kept."
            : "Clear the scores back to 0 - 0?\n\nThe players and the race are kept.";

        var answer = MessageBox.Show(this,
            question,
            "Pool Score", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (answer == DialogResult.Yes) _session.ResetScores();
    }

    // ------------------------------------------------------------- refresh

    private void Sync()
    {
        _loading = true;
        try
        {
            var session = _session;
            _scoring.State = BuildScoringState(session);
            if (_banner is not null) _banner.State = BuildBannerState(session);

            SyncCommands(session);
            SyncTabs(session);
            SyncSetup(session);
            FillLeaders(session);
            FillMatches(session);
            SyncPace(session);
        }
        finally
        {
            _loading = false;
        }
    }

    /// <summary>
    /// The match clock on the scoreboard and in the Matches row, and the pace
    /// line under the scoreboard: the average match and when the last one
    /// should finish. Run every second as well as on every change.
    /// </summary>
    private void SyncPace(Session session)
    {
        var pace = session.Pace();
        var clock = pace.Current is { } current ? Timing.Clock(current) : string.Empty;

        _scoring.Clock = clock;
        _scoring.GameClock = pace.Game is { } game ? Timing.Clock(game) : string.Empty;
        if (_playingRow is not null && _playingRow.SubItems[TimeColumn].Text != clock)
        {
            _playingRow.SubItems[TimeColumn].Text = clock;
        }

        if (!session.IsRoundRobin)
        {
            // No schedule, so nothing to project - but a night of several
            // races still has an average worth knowing.
            var played = session.Match.History.Count;
            _pace.Visible = !_small && played > 0;
            if (played == 0) return;

            var line = played == 1 ? "1 match played" : $"{played} matches played";
            var usualRace = pace.Average is { } length ? Timing.Clock(length) : "—";
            var summary = $"{line}    ·    Average match {usualRace}";
            if (_pace.Text != summary) _pace.Text = summary;
            return;
        }

        _pace.Visible = !_small;

        var total = session.Config.Schedule.Length;
        var average = pace.Average is { } usual ? Timing.Clock(usual) : "—";

        string text;
        if (pace.SetsLeft == 0)
        {
            text = $"All {total} matches played    ·    Average match {average}";
        }
        else
        {
            var finish = pace.Finish is { } at ? Timing.TimeOfDay(at) : "—";
            var left = pace.SetsLeft == 1 ? "1 match left" : $"{pace.SetsLeft} matches left";
            text = $"Average match {average}    ·    {left}    ·    Projected finish {finish}";
        }

        if (_pace.Text != text) _pace.Text = text;
    }

    private void SyncCommands(Session session)
    {
        var roundRobin = session.IsRoundRobin;

        // Going back a match only makes sense in a round robin, once one has
        // been played, and while the current one is untouched - otherwise it
        // would throw away a score in progress.
        var current = session.CurrentSet();
        _undo.Visible = roundRobin
            && session.RoundRobin.Scores.Any(score => score.Committed)
            && (current is not { } playing || (playing.Score.Home == 0 && playing.Score.Away == 0));

        // The centre button says what actually happens next: Start before a
        // match, Next match or New match once it is won, nothing in between.
        _scoring.ActionText = session.CentreAction() ?? string.Empty;

        // A round robin's reset starts the whole evening again; a one-off
        // match only has the one score to clear, so say that.
        _reset.Text = roundRobin ? "Reset" : "Clear scores";

        // Edit match while in play; Start - the same as the scoreboard's -
        // while setting up.
        var editing = session.Editing;
        _edit.Text = editing ? "Start" : "Edit match";
        _edit.BackColor = editing ? ColorTranslator.FromHtml("#d9a441") : Color.White;
        _edit.ForeColor = Ink;
        _scoring.Locked = editing;

        // The roster cannot change mid-match, so an open players window goes.
        if (!editing && _players is { IsDisposed: false }) _players.Close();
    }

    /// <summary>
    /// The centre button: Start puts the match on the clock; once it is won,
    /// a round robin records the set and moves on, and a one-off match clears
    /// the board for another race.
    /// </summary>
    private void PressCentre() => _session.PressCentre();

    /// <summary>The roster, in its own window rather than a tab nobody needs open.</summary>
    private void ShowPlayers()
    {
        if (_players is not null && !_players.IsDisposed)
        {
            _players.BringToFront();
            _players.Focus();
            return;
        }

        _players = new PlayersDialog(_session) { Owner = this };
        _players.FormClosed += (_, _) => _players = null;
        _players.Show();
    }

    /// <summary>
    /// A schedule only exists in a round robin, so the Matches tab comes and
    /// goes with the format. Player stats stays: in singles and doubles it is
    /// worked out from the races played tonight, with their history under it.
    /// </summary>
    private void SyncTabs(Session session)
    {
        var roundRobin = session.IsRoundRobin;

        if (roundRobin != _tabs.TabPages.Contains(_matchesPage))
        {
            if (roundRobin) _tabs.TabPages.Insert(1, _matchesPage);
            else _tabs.TabPages.Remove(_matchesPage);
        }

        // Possible is just Wins when there is no schedule left to play.
        _leaders.Columns[2].Width = roundRobin ? 110 : 0;

        if (_statsSplit.Panel2Collapsed != roundRobin)
        {
            _statsSplit.Panel2Collapsed = roundRobin;
            KeepStatsSplit();
        }
    }

    private void SyncSetup(Session session)
    {
        var editing = session.Editing;
        _settings.Enabled = editing;
        _lockNote.Text = editing
            ? "Setting up the match. Press Start when the players are ready - scoring is off until then."
            : "Locked while the match is in play. Press Edit match to change anything here.";
        _lockBar.BackColor = ColorTranslator.FromHtml(editing ? "#fbf0d9" : "#e6ebf1");

        var problem = session.ShuffleProblem();
        _shuffle.Enabled = editing && problem is null;
        _shuffleNote.Text = editing ? problem ?? string.Empty : string.Empty;
        _shuffleNote.Visible = _shuffleNote.Text.Length > 0;

        _modeBox.SelectedItem = session.Config;
        _breakBox.SelectedIndex = session.BreakRule == BreakRule.Winner ? 1 : 0;
        _nameBox.SelectedIndex = session.NameStyle == NameStyle.Full ? 1 : 0;

        // A round-robin races to one number; a match gives each side its own,
        // which is the whole mechanism behind a handicap.
        var split = !session.IsRoundRobin;
        _raceHomeLabel.Text = split ? "Home races to" : "Race to";
        _raceHome.Value = session.TargetFor(Side.Home);
        _raceAwayLabel.Visible = split;
        _raceAway.Visible = split;
        if (split) _raceAway.Value = session.TargetFor(Side.Away);
        _raceAwayLabel.Text = "Away races to";

        SyncLineup(session);
    }

    private void SyncLineup(Session session)
    {
        // Only rebuild the pickers when the shape changes; otherwise just move
        // the selections, so a dropdown does not vanish under the user.
        var signature = session.ModeKey + "|" + string.Join(",", session.Roster.Select(p => p.Id + ":" + p.Name));

        if (signature != _lineupSignature)
        {
            _lineupSignature = signature;
            RebuildLineup(session);
        }

        for (var slot = 0; slot < _slots.Count; slot++)
        {
            var id = session.Current.Lineup.ElementAtOrDefault(slot);
            _slots[slot].SelectedItem = _slots[slot].Items
                .Cast<SlotChoice>()
                .FirstOrDefault(choice => choice.Id == id);
        }
    }

    private void RebuildLineup(Session session)
    {
        _lineup.Controls.Clear();
        _slots.Clear();

        var choices = new List<SlotChoice> { new(null, "—") };
        choices.AddRange(session.Roster.Select(player => new SlotChoice(player.Id, player.Name)));

        for (var slot = 0; slot < session.Current.Lineup.Count; slot++)
        {
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 4) };

            row.Controls.Add(new Label
            {
                Text = session.SlotLabel(slot),
                AutoSize = false,
                Width = 96,
                Height = 26,
                TextAlign = ContentAlignment.MiddleLeft
            });

            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
            box.Items.AddRange([.. choices.Cast<object>()]);

            var index = slot;
            box.SelectedIndexChanged += (_, _) =>
            {
                if (_loading) return;
                if (box.SelectedItem is SlotChoice choice) _session.SetLineupSlot(index, choice.Id);
            };

            row.Controls.Add(box);
            _slots.Add(box);
            _lineup.Controls.Add(row);
        }
    }

    private static string[] Upper(IEnumerable<string> names) =>
        [.. names.Select(name => name.ToUpperInvariant())];

    private static ScoringState BuildScoringState(Session session)
    {
        var view = session.View();
        return new ScoringState(
            Upper(view.HomeNames), Upper(view.AwayNames),
            view.HomeScore, view.AwayScore,
            view.HomeTarget, view.AwayTarget,
            view.Breaking);
    }

    private static BannerState BuildBannerState(Session session)
    {
        var view = session.View();

        return new BannerState(
            Upper(view.HomeNames), Upper(view.AwayNames),
            view.HomeScore, view.AwayScore,
            view.HomeTarget, view.AwayTarget,
            view.Breaking,
            Waiting: session.Editing);
    }

    private void FillLeaders(Session session)
    {
        _leaders.BeginUpdate();
        _leaders.Items.Clear();

        foreach (var row in session.Standings())
        {
            _leaders.Items.Add(new ListViewItem([
                row.Name, $"{row.Wins}/{row.Played}", row.Possible.ToString(), $"{row.RacksWon}-{row.RacksLost}"
            ]));
        }

        _leaders.EndUpdate();
        FillHistory(session);
    }

    /// <summary>Tonight's singles or doubles races, newest first, the winner marked.</summary>
    private void FillHistory(Session session)
    {
        _history.BeginUpdate();
        _history.Items.Clear();

        if (!session.IsRoundRobin)
        {
            var history = session.Match.History;
            for (var i = history.Count - 1; i >= 0; i--)
            {
                var played = history[i];
                var home = (played.Winner == Side.Home ? "• " : "  ") + string.Join(" / ", played.HomeNames);
                var away = (played.Winner == Side.Away ? "• " : "  ") + string.Join(" / ", played.AwayNames);

                _history.Items.Add(new ListViewItem([
                    (i + 1).ToString(),
                    Timing.TimeOfDay(played.FinishedAt),
                    home,
                    $"{played.Home} - {played.Away}",
                    away,
                    played.Duration is { } length ? Timing.Clock(length) : "-"
                ]));

                foreach (var row in GameRows(played.Games, 6, 2, 3, 4, 5)) _history.Items.Add(row);
            }

            _historySummary.Text = session.Games().Describe();
        }

        _history.EndUpdate();
    }

    private void FillMatches(Session session)
    {
        _matches.BeginUpdate();
        _matches.Items.Clear();
        _playingRow = null;

        // The tab itself is gone in a one-off match, so there is nothing to fill.
        if (!session.IsRoundRobin)
        {
            _matches.EndUpdate();
            return;
        }

        var now = DateTimeOffset.Now;

        foreach (var match in session.Config.Schedule)
        {
            var score = session.RoundRobin.Scores.First(item => item.Set == match.Set);
            var isCurrent = session.RoundRobin.CurrentSet == match.Set;

            var status = score.Committed ? "Played" : isCurrent ? "Current" : "Waiting";
            var line = score.Committed || score.RacksPlayed > 0 ? $"{score.Home} - {score.Away}" : "-";

            // The dot marks the side breaking first, as the schedule does on the page.
            var first = Breaks.FirstBreakSide(score.BreakSwapped);
            var home = (first == Side.Home ? "• " : "  ") + Names.TeamName(match.Home, session.NameFor);
            var away = (first == Side.Away ? "• " : "  ") + Names.TeamName(match.Away, session.NameFor);

            var time = score.Duration(now) is { } length ? Timing.Clock(length) : string.Empty;

            var item = new ListViewItem([
                match.Set.ToString(), match.Round.ToString(), home, line, away,
                match.Sitting is null ? "-" : session.NameFor(match.Sitting), status, time
            ]);

            if (isCurrent)
            {
                item.BackColor = ColorTranslator.FromHtml("#eef2f7");
                _playingRow = item;
            }

            _matches.Items.Add(item);
            foreach (var row in GameRows(score.Games.Played, 8, 2, 3, 4, TimeColumn)) _matches.Items.Add(row);
        }

        _matchesSummary.Text = session.Games().Describe();
        _matches.EndUpdate();
    }

    private void ToggleBanner()
    {
        if (_banner is not null)
        {
            _banner.Close();
            _banner = null;
            ShowBannerOpen(false);
            return;
        }

        _banner = new BannerForm { Owner = this, State = BuildBannerState(_session) };
        _banner.Scored += (_, shortcut) => Score(shortcut.Side, shortcut.Delta);
        _banner.FormClosed += (_, _) =>
        {
            _banner = null;
            ShowBannerOpen(false);
        };
        ShowBannerOpen(true);
        _banner.Location = new Point(Left, Math.Max(0, Top - _banner.Height - 8));
        _banner.Show();
    }

    /// <summary>The Banner button stays lit while the banner is open.</summary>
    private void ShowBannerOpen(bool open) =>
        _bannerButton.BackColor = open ? ColorTranslator.FromHtml("#d6e6f5") : Color.White;
}
