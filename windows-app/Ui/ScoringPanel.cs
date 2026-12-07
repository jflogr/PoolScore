using System.ComponentModel;
using System.Drawing.Drawing2D;
using PoolScoreTracker.Domain;

namespace PoolScoreTracker.Ui;

/// <summary>What the scoring area shows. Names arrive ready to display, one per line.</summary>
public sealed record ScoringState(
    string[] HomeNames,
    string[] AwayNames,
    int HomeScore,
    int AwayScore,
    int HomeTarget,
    int AwayTarget,
    Side? Breaking)
{
    public static readonly ScoringState Blank = new([], [], 0, 0, 3, 3, null);

    public bool HomeWon => HomeScore >= HomeTarget;
    public bool AwayWon => AwayScore >= AwayTarget;

    /// <summary>
    /// Exactly one side is over the line. Both being over it is a tie nobody
    /// has won, which can happen if the scores are nudged past the race.
    /// </summary>
    public bool Decided => HomeWon ^ AwayWon;

    /// <summary>One rack away from taking it.</summary>
    public bool HomeOnHill => !HomeWon && HomeScore == HomeTarget - 1;
    public bool AwayOnHill => !AwayWon && AwayScore == AwayTarget - 1;
}

/// <summary>
/// The scoring area, filling the top half of the window. Everything here is
/// sized to be read from across the room: the names, then the score under them
/// as large as the space allows, with the two race bars running the full height
/// down the middle.
///
/// The bars are always the same height and sit side by side, so what you compare
/// is how full each one is. That stays honest when the sides race to different
/// totals on a handicap - a race to 3 gets three tall boxes, a race to 5 gets
/// five shorter ones, and the fuller bar really is the closer side.
/// </summary>
public sealed class ScoringPanel : Control
{
    private static readonly Color Ink = ColorTranslator.FromHtml("#2b3846");
    private static readonly Color Paper = Color.White;
    private static readonly Color Unwon = ColorTranslator.FromHtml("#3d4c5c");

    /// <summary>Halfway from white to gold: nearly there, but not there.</summary>
    private static readonly Color Hill = ColorTranslator.FromHtml("#ecd2a0");

    private static readonly Color Won = ColorTranslator.FromHtml("#d9a441");
    private static readonly Color ButtonFace = ColorTranslator.FromHtml("#3d4c5c");
    private static readonly Color ButtonHover = ColorTranslator.FromHtml("#4d5f73");
    private static readonly Color Hint = ColorTranslator.FromHtml("#8ea0b4");

    // Plus and minus while the match is being set up: there, but plainly off.
    private static readonly Color LockedFace = ColorTranslator.FromHtml("#334250");
    private static readonly Color LockedInk = ColorTranslator.FromHtml("#5b6b7d");
    private static readonly Color ActionHover = ColorTranslator.FromHtml("#e8bd67");
    private static readonly Color NoticeFace = ColorTranslator.FromHtml("#fbf0d9");

    private ScoringState _state = ScoringState.Blank;
    private string _actionText = "Next match";
    private string _clock = string.Empty;
    private string _gameClock = string.Empty;
    private string _notice = string.Empty;
    private bool _locked;
    private bool _compact;
    private Rectangle _homeMinus, _homePlus, _awayMinus, _awayPlus, _action;
    private Rectangle? _hot;

    public event EventHandler<int>? HomeDelta;
    public event EventHandler<int>? AwayDelta;

    /// <summary>The centre button, shown only once a side has won.</summary>
    public event EventHandler? ActionClicked;

    public ScoringPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Ink;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ScoringState State
    {
        get => _state;
        set
        {
            if (_state == value) return;
            _state = value;
            Invalidate();
        }
    }

    /// <summary>
    /// What the centre button says - Start before a match, Next match or New
    /// match once it is won - or empty while there is nothing to press.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ActionText
    {
        get => _actionText;
        set
        {
            if (_actionText == value) return;
            _actionText = value;
            Invalidate();
        }
    }

    /// <summary>How long this match has been going, over the bars. Empty before it starts.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Clock
    {
        get => _clock;
        set
        {
            if (_clock == value) return;
            _clock = value;
            Invalidate();
        }
    }

    /// <summary>How long the game on the table has been going, under the match clock. Empty for none.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string GameClock
    {
        get => _gameClock;
        set
        {
            if (_gameClock == value) return;
            _gameClock = value;
            Invalidate();
        }
    }

    /// <summary>
    /// The match is being set up, so nothing can be scored yet: the plus and
    /// minus are drawn faded. A press still comes through, so whoever tried
    /// can be told to press Start.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Locked
    {
        get => _locked;
        set
        {
            if (_locked == value) return;
            _locked = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Small mode: names at a fixed 18pt on one line, the score about half
    /// its usual size and smaller buttons, laid out for a window only a
    /// couple of hundred pixels high.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Compact
    {
        get => _compact;
        set
        {
            if (_compact == value) return;
            _compact = value;
            Invalidate();
        }
    }

    /// <summary>The 18pt the names are set at in small mode, in pixels on this display.</summary>
    private float CompactNamePixels => 18f * DeviceDpi / 72f;

    private int Dpi(int pixels) => (int)Math.Round(pixels * DeviceDpi / 96f);

    /// <summary>A short word across the middle - a rack turned away, say. Empty for none.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Notice
    {
        get => _notice;
        set
        {
            if (_notice == value) return;
            _notice = value;
            Invalidate();
        }
    }

    /// <summary>White, part-gold on the hill, gold once it is won.</summary>
    private static Color Shade(bool won, bool onHill) => won ? Won : onHill ? Hill : Paper;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Grey anti-aliasing rather than ClearType: subpixel rendering puts
        // colour fringes on the edges, which at this size reads as a ragged,
        // pixelated glyph instead of a crisp one.
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        g.Clear(Ink);

        var w = ClientSize.Width;
        var h = ClientSize.Height;
        if (w < 200 || h < (_compact ? 90 : 150)) return;

        // The bars are narrow now, so the two sides get almost the whole width
        // for their names and scores.
        var barArea = (int)(w * 0.11);
        var columnWidth = (w - barArea) / 2;

        int pad, buttonHeight, buttonTop, nameHeight, numberTop, numberHeight, raceHeight, clockHeight, gameHeight;

        if (_compact)
        {
            // Fixed sizes rather than shares of the height: one line of 18pt
            // names, buttons still comfortable to click, and the score takes
            // what is left - about half what it gets at full size.
            pad = Dpi(8);
            buttonHeight = Dpi(42);
            buttonTop = h - pad - buttonHeight;
            nameHeight = (int)(CompactNamePixels * 1.5f);
            numberTop = pad + nameHeight;
            raceHeight = Dpi(14);
            numberHeight = buttonTop - numberTop - pad / 2 - raceHeight;
            clockHeight = Dpi(20);
            gameHeight = Dpi(12);
        }
        else
        {
            pad = (int)(h * 0.05);

            // The buttons only have to be easy to tap on a laptop touchscreen, not
            // readable from across the room.
            buttonHeight = Math.Clamp((int)(h * 0.20), 54, 84);
            buttonTop = h - pad - buttonHeight;

            nameHeight = (int)(h * 0.26);
            numberTop = pad + nameHeight;
            numberHeight = buttonTop - numberTop - pad / 2;

            // A line of its own under each score for the race. Taken out of the
            // number's share rather than the buttons', which have to stay big
            // enough to tap on a laptop touchscreen.
            raceHeight = Math.Clamp((int)(numberHeight * 0.14f), 13, 30);
            numberHeight -= raceHeight;

            clockHeight = Math.Clamp((int)(h * 0.07), 14, 34);
            gameHeight = Math.Clamp((int)(h * 0.04), 10, 20);
        }

        DrawSide(g, isHome: true,
            column: new Rectangle(pad, pad, columnWidth - pad * 2, nameHeight),
            number: new Rectangle(pad, numberTop, columnWidth - pad * 2, numberHeight),
            race: new Rectangle(pad, numberTop + numberHeight, columnWidth - pad * 2, raceHeight),
            buttons: new Rectangle(pad, buttonTop, columnWidth - pad * 2, buttonHeight));

        DrawSide(g, isHome: false,
            column: new Rectangle(w - columnWidth + pad, pad, columnWidth - pad * 2, nameHeight),
            number: new Rectangle(w - columnWidth + pad, numberTop, columnWidth - pad * 2, numberHeight),
            race: new Rectangle(w - columnWidth + pad, numberTop + numberHeight, columnWidth - pad * 2, raceHeight),
            buttons: new Rectangle(w - columnWidth + pad, buttonTop, columnWidth - pad * 2, buttonHeight));

        // The match clock heads the middle column, the game clock smaller
        // under it. Their rows are kept whether or not the clocks are running,
        // so the bars do not jump when one starts.
        DrawClock(g, new Rectangle(columnWidth, pad, barArea, clockHeight));
        DrawGameClock(g, new Rectangle(columnWidth, pad + clockHeight, barArea, gameHeight));

        // Two narrow bars down the middle, running the rest of the height.
        var barGap = Math.Max(4, (int)(w * 0.014));
        var barWidth = (barArea - barGap) / 2;
        var barTop = pad + clockHeight + gameHeight + barGap;
        var barHeight = h - pad - barTop;

        DrawBar(g, new Rectangle(columnWidth, barTop, barWidth, barHeight),
                _state.HomeScore, _state.HomeTarget, _state.HomeWon, _state.HomeOnHill);

        DrawBar(g, new Rectangle(columnWidth + barWidth + barGap, barTop, barWidth, barHeight),
                _state.AwayScore, _state.AwayTarget, _state.AwayWon, _state.AwayOnHill);

        // Drawn last so it sits over the bars it has to overlap.
        DrawAction(g, w, h);
        DrawNotice(g, w, h);
    }

    /// <summary>The match clock, as big as the middle column allows, in the race's grey.</summary>
    private void DrawClock(Graphics g, Rectangle area)
    {
        if (_clock.Length == 0 || area.Width < 20) return;

        using var probe = new Font(FontFamily.GenericSansSerif, 100f, FontStyle.Bold, GraphicsUnit.Pixel);
        var measured = g.MeasureString(_clock, probe);
        var size = Math.Min(area.Height * 0.9f, 100f * area.Width * 0.92f / measured.Width);

        using var font = new Font(FontFamily.GenericSansSerif, size, FontStyle.Bold, GraphicsUnit.Pixel);
        var text = g.MeasureString(_clock, font);
        using var brush = new SolidBrush(Hint);
        g.DrawString(_clock, font, brush,
            area.Left + (area.Width - text.Width) / 2f,
            area.Top + (area.Height - text.Height) / 2f);
    }

    /// <summary>The game on the table's clock, labelled so it is never taken for the match's.</summary>
    private void DrawGameClock(Graphics g, Rectangle area)
    {
        if (_gameClock.Length == 0 || area.Width < 20) return;

        var text = $"GAME {_gameClock}";
        using var probe = new Font(FontFamily.GenericSansSerif, 100f, FontStyle.Bold, GraphicsUnit.Pixel);
        var measured = g.MeasureString(text, probe);
        var size = Math.Min(area.Height * 0.85f, 100f * area.Width * 0.9f / measured.Width);

        using var font = new Font(FontFamily.GenericSansSerif, size, FontStyle.Bold, GraphicsUnit.Pixel);
        var fitted = g.MeasureString(text, font);
        using var brush = new SolidBrush(Hint);
        g.DrawString(text, font, brush,
            area.Left + (area.Width - fitted.Width) / 2f,
            area.Top + (area.Height - fitted.Height) / 2f);
    }

    /// <summary>
    /// A pale pill across the middle, clear of the centre button when that is
    /// showing. Never clickable: it is there to be read, then it goes.
    /// </summary>
    private void DrawNotice(Graphics g, int w, int h)
    {
        if (_notice.Length == 0) return;

        var size = Math.Clamp(h * 0.045f, 13f, 22f);
        using var font = new Font(FontFamily.GenericSansSerif, size, FontStyle.Bold, GraphicsUnit.Pixel);

        var padX = size * 1.1f;
        var padY = size * 0.55f;
        var maxText = w * 0.86f - padX * 2;
        var text = g.MeasureString(_notice, font, (int)maxText);

        var box = new RectangleF(0, 0, text.Width + padX * 2, text.Height + padY * 2);
        box.X = (w - box.Width) / 2f;
        box.Y = _action.IsEmpty
            ? (h - box.Height) / 2f
            : _action.Top - box.Height - _action.Height * 0.4f;

        using var path = RoundedRect(box, box.Height * 0.3f);
        using var face = new SolidBrush(NoticeFace);
        g.FillPath(face, path);

        using var ink = new SolidBrush(Ink);
        using var centred = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString(_notice, font, ink,
            new RectangleF(box.Left + padX, box.Top + padY, box.Width - padX * 2, text.Height + 2), centred);
    }

    private void DrawSide(Graphics g, bool isHome, Rectangle column, Rectangle number, Rectangle race, Rectangle buttons)
    {
        var names = isHome ? _state.HomeNames : _state.AwayNames;
        var breaking = _state.Breaking == (isHome ? Side.Home : Side.Away);
        var score = isHome ? _state.HomeScore : _state.AwayScore;
        var target = isHome ? _state.HomeTarget : _state.AwayTarget;
        var won = isHome ? _state.HomeWon : _state.AwayWon;
        var onHill = isHome ? _state.HomeOnHill : _state.AwayOnHill;

        DrawNames(g, column, names, breaking, isHome, _compact ? CompactNamePixels : null);
        DrawBigNumber(g, number, score, Shade(won, onHill));
        DrawRace(g, race, target);

        var gap = (int)(buttons.Width * 0.05);
        var buttonWidth = (buttons.Width - gap) / 2;
        var minus = new Rectangle(buttons.Left, buttons.Top, buttonWidth, buttons.Height);
        var plus = new Rectangle(buttons.Left + buttonWidth + gap, buttons.Top, buttonWidth, buttons.Height);

        if (isHome)
        {
            _homeMinus = minus;
            _homePlus = plus;
        }
        else
        {
            _awayMinus = minus;
            _awayPlus = plus;
        }

        var key = isHome ? "←" : "→";
        DrawButton(g, minus, "−", $"ALT {key}");
        DrawButton(g, plus, "+", key);
    }

    /// <summary>
    /// The side's names. Stacked and as big as the area allows at full size;
    /// in small mode at a fixed size, sharing a line where they fit.
    /// </summary>
    private static void DrawNames(Graphics g, Rectangle area, string[] names, bool breaking, bool isHome, float? fixedSize)
    {
        if (names.Length == 0) return;

        // A rack marker's worth of room is kept on the outer edge whether or
        // not the dot is showing, so names do not shift when the break moves.
        var dot = (int)Math.Min(area.Width * 0.06f, area.Height * 0.30f);
        var reserved = dot + dot / 2;

        var text = new RectangleF(
            isHome ? area.Left + reserved : area.Left,
            area.Top,
            area.Width - reserved,
            area.Height);

        using var block = NameLayout.Fit(g, names, separator: fixedSize is null ? null : " & ",
            maxSize: fixedSize ?? area.Height * 0.46f, minSize: 11f,
            box: text.Size, style: FontStyle.Bold);

        NameLayout.Draw(g, block, text, isHome ? NameAlign.Left : NameAlign.Right, Paper, NameVAlign.Top);

        if (!breaking) return;

        using var gold = new SolidBrush(Won);
        var firstLine = area.Top + block.LineHeight / 2f;
        var x = isHome ? area.Left : area.Right - dot;
        g.FillEllipse(gold, x, firstLine - dot / 2f, dot, dot);
    }

    /// <summary>
    /// The score, filling its half and centred in it. Built as an outline and
    /// filled rather than drawn as text: at this size a glyph rasterised to a
    /// fixed font size shows its pixel grid, whereas a scaled path stays smooth
    /// however big it gets.
    /// </summary>
    private static void DrawBigNumber(Graphics g, Rectangle area, int score, Color colour)
    {
        if (area.Height < 20 || area.Width < 20) return;

        using var path = new GraphicsPath();
        path.AddString(score.ToString(), FontFamily.GenericSansSerif, (int)FontStyle.Bold,
            100f, new PointF(0, 0), StringFormat.GenericTypographic);

        var bounds = path.GetBounds();
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        var scale = Math.Min(area.Width / bounds.Width, area.Height / bounds.Height);

        using var matrix = new Matrix();
        matrix.Translate(
            area.Left + (area.Width - bounds.Width * scale) / 2f,
            area.Top + (area.Height - bounds.Height * scale) / 2f);
        matrix.Scale(scale, scale);
        matrix.Translate(-bounds.Left, -bounds.Top);
        path.Transform(matrix);

        using var brush = new SolidBrush(colour);
        g.FillPath(brush, path);
    }

    /// <summary>
    /// The race, under the score. Small and muted on purpose: the bar already
    /// says how far along a side is, this says what it is chasing. It is drawn
    /// per side rather than once, because on a handicap the two sides are
    /// chasing different numbers and one figure could only be right for both
    /// by luck.
    /// </summary>
    private static void DrawRace(Graphics g, Rectangle area, int target)
    {
        if (target < 1 || area.Height < 10 || area.Width < 40) return;

        var text = $"RACE TO {target}";
        using var font = new Font(FontFamily.GenericSansSerif, area.Height * 0.74f, FontStyle.Bold, GraphicsUnit.Pixel);

        var size = g.MeasureString(text, font);
        using var brush = new SolidBrush(Hint);
        g.DrawString(text, font, brush,
            area.Left + (area.Width - size.Width) / 2f,
            area.Top + (area.Height - size.Height) / 2f);
    }

    /// <summary>
    /// The one button that matters before a match and once it is over, put
    /// where the eye already is - between the two scores.
    /// </summary>
    private void DrawAction(Graphics g, int w, int h)
    {
        if (_actionText.Length == 0)
        {
            _action = Rectangle.Empty;
            return;
        }

        var width = Math.Min((int)(w * 0.30f), 300);
        var height = _compact ? Dpi(34) : Math.Clamp((int)(h * 0.16f), 46, 74);
        _action = new Rectangle((w - width) / 2, (h - height) / 2, width, height);

        // A gap punched out of the background first: by the time this shows,
        // the winning bar behind it is gold too, and without the gap the two
        // merge into one shape.
        var halo = Rectangle.Inflate(_action, (int)(height * 0.16f), (int)(height * 0.16f));
        using (var gap = RoundedRect(halo, height * 0.30f))
        using (var background = new SolidBrush(Ink))
        {
            g.FillPath(background, gap);
        }

        using var path = RoundedRect(_action, height * 0.22f);
        using var face = new SolidBrush(_hot == _action ? ActionHover : Won);
        g.FillPath(face, path);

        using var font = new Font(FontFamily.GenericSansSerif, height * 0.36f, FontStyle.Bold, GraphicsUnit.Pixel);
        var size = g.MeasureString(_actionText, font);
        using var ink = new SolidBrush(Ink);
        g.DrawString(_actionText, font, ink,
            _action.Left + (_action.Width - size.Width) / 2f,
            _action.Top + (_action.Height - size.Height) / 2f);
    }

    /// <summary>
    /// One box per rack in this side's race, filling from the bottom up.
    /// </summary>
    private static void DrawBar(Graphics g, Rectangle area, int score, int target, bool won, bool onHill)
    {
        if (target < 1) return;

        var gap = Math.Max(3, area.Height / (target * 14));
        var boxHeight = (area.Height - gap * (target - 1)) / (float)target;
        var radius = Math.Min(boxHeight, area.Width) * 0.22f;
        var filled = Shade(won, onHill);

        for (var i = 0; i < target; i++)
        {
            var top = area.Bottom - (i + 1) * boxHeight - i * gap;
            var box = new RectangleF(area.Left, top, area.Width, boxHeight);

            using var path = RoundedRect(box, radius);
            using var brush = new SolidBrush(i < score ? filled : Unwon);
            g.FillPath(brush, path);
        }
    }

    // The button that has just been pressed, shown as updating for the half
    // second a second press from the same place would be a double click.
    private (Side Side, int Delta)? _updating;
    private readonly System.Windows.Forms.Timer _updatingTimer = new() { Interval = 500 };

    /// <summary>
    /// Shows a press on that side's plus or minus - from a click, a key or the
    /// banner - and holds the buttons for half a second, so a double click
    /// cannot get in.
    /// </summary>
    public void Updating(Side side, int delta)
    {
        _updating = (side, delta);
        _updatingTimer.Stop();
        _updatingTimer.Tick -= EndUpdating;
        _updatingTimer.Tick += EndUpdating;
        _updatingTimer.Start();
        Invalidate();
    }

    private void EndUpdating(object? sender, EventArgs e)
    {
        _updatingTimer.Stop();
        _updating = null;
        Invalidate();
    }

    private Rectangle ButtonFor(Side side, int delta) =>
        side == Side.Home
            ? delta < 0 ? _homeMinus : _homePlus
            : delta < 0 ? _awayMinus : _awayPlus;

    private void DrawButton(Graphics g, Rectangle area, string glyph, string shortcut)
    {
        var hot = _hot == area;
        var updating = _updating is { } press && ButtonFor(press.Side, press.Delta) == area;
        using var path = RoundedRect(area, Math.Min(area.Height, area.Width) * 0.18f);
        using var face = new SolidBrush(updating ? Hint : _locked ? LockedFace : hot ? ButtonHover : ButtonFace);
        g.FillPath(face, path);

        // Dots in place of the sign while it updates.
        if (updating) glyph = "•••";

        using var glyphFont = new Font(FontFamily.GenericSansSerif, area.Height * 0.46f, FontStyle.Bold, GraphicsUnit.Pixel);
        var glyphSize = g.MeasureString(glyph, glyphFont);
        using var ink = new SolidBrush(updating ? Ink : _locked ? LockedInk : Paper);
        g.DrawString(glyph, glyphFont, ink,
            area.Left + (area.Width - glyphSize.Width) / 2f,
            area.Top + area.Height * 0.10f);

        // The keyboard shortcut, small, under the glyph.
        using var hintFont = new Font(FontFamily.GenericSansSerif, area.Height * 0.19f, FontStyle.Bold, GraphicsUnit.Pixel);
        var hintSize = g.MeasureString(shortcut, hintFont);
        using var muted = new SolidBrush(Hint);
        g.DrawString(shortcut, hintFont, muted,
            area.Left + (area.Width - hintSize.Width) / 2f,
            area.Bottom - hintSize.Height - area.Height * 0.06f);
    }

    private static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var d = Math.Max(1f, radius * 2);
        var path = new GraphicsPath();
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var was = _hot;
        _hot = Hit(e.Location);
        if (_hot != was) Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hot is null) return;
        _hot = null;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;

        // Checked first: it overlaps the bars and nothing else is under it.
        if (!_action.IsEmpty && _action.Contains(e.Location)) ActionClicked?.Invoke(this, EventArgs.Empty);

        // The plus and minus wait out the half second after a press.
        else if (_updating is not null) return;
        else if (_homeMinus.Contains(e.Location)) HomeDelta?.Invoke(this, -1);
        else if (_homePlus.Contains(e.Location)) HomeDelta?.Invoke(this, +1);
        else if (_awayMinus.Contains(e.Location)) AwayDelta?.Invoke(this, -1);
        else if (_awayPlus.Contains(e.Location)) AwayDelta?.Invoke(this, +1);
    }

    private Rectangle? Hit(Point p)
    {
        if (!_action.IsEmpty && _action.Contains(p)) return _action;
        if (_homeMinus.Contains(p)) return _homeMinus;
        if (_homePlus.Contains(p)) return _homePlus;
        if (_awayMinus.Contains(p)) return _awayMinus;
        if (_awayPlus.Contains(p)) return _awayPlus;
        return null;
    }
}
