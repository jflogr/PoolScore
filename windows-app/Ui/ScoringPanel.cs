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
/// The scoring area, for somebody close enough to touch it: the plus buttons
/// take most of the space, and the names, scores and clocks share one strip
/// above them, no bigger than a title. The scoreboard and the banner are what
/// everybody else reads.
/// </summary>
public sealed class ScoringPanel : Control
{
    private static readonly Color Ink = ColorTranslator.FromHtml("#2b3846");
    private static readonly Color Paper = Color.White;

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

    /// <summary>How long this match has been going. Empty before it starts.</summary>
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
        if (w < 200 || h < 90) return;

        var pad = Dpi(8);

        // A plus fills each half; the minus is only there to take back a wrong
        // press, so it is small and out of the way at the bottom.
        // The text grows a little with the pad and then stops: everything
        // after that goes to the buttons.
        var strip = Math.Clamp((int)(h * 0.18f), Dpi(30), Dpi(60));
        var middle = Math.Clamp((int)(w * 0.17f), Dpi(56), Dpi(130));
        var half = (w - middle) / 2;

        DrawHeader(g, isHome: true, new Rectangle(pad, pad, half - pad, strip));
        DrawHeader(g, isHome: false, new Rectangle(w - half, pad, half - pad, strip));

        DrawClock(g, new Rectangle(half, pad, middle, (int)(strip * 0.6f)));
        DrawGameClock(g, new Rectangle(half, pad + (int)(strip * 0.6f), middle, (int)(strip * 0.4f)));

        var top = pad * 2 + strip;
        var height = h - top - pad;
        var minus = Math.Min(Math.Clamp((int)(height * 0.18f), Dpi(32), Dpi(52)), (int)(height * 0.35f));
        var plus = height - minus - pad;
        var width = (w - pad * 3) / 2;

        _homePlus = new Rectangle(pad, top, width, plus);
        _awayPlus = new Rectangle(_homePlus.Right + pad, top, width, plus);
        _homeMinus = new Rectangle(_homePlus.Left + width / 4, _homePlus.Bottom + pad, width / 2, minus);
        _awayMinus = new Rectangle(_awayPlus.Left + width / 4, _awayPlus.Bottom + pad, width / 2, minus);

        DrawButton(g, _homeMinus, "−");
        // The centre button covers most of each plus sign, so they go rather
        // than stick out from behind it.
        var sign = _actionText.Length > 0 ? string.Empty : "+";
        DrawButton(g, _homePlus, sign);
        DrawButton(g, _awayPlus, sign);
        DrawButton(g, _awayMinus, "−");

        var actionWidth = (int)(w * 0.36f);
        var actionHeight = Math.Clamp((int)(plus * 0.5f), Dpi(40), Dpi(130));
        DrawAction(g, new Rectangle((w - actionWidth) / 2, top + (plus - actionHeight) / 2, actionWidth, actionHeight));
        DrawNotice(g, w, h);
    }

    /// <summary>One side of the pad's strip: the names on the outside, the score and its race by the middle.</summary>
    private void DrawHeader(Graphics g, bool isHome, Rectangle area)
    {
        var names = isHome ? _state.HomeNames : _state.AwayNames;
        var score = (isHome ? _state.HomeScore : _state.AwayScore).ToString();
        var target = isHome ? _state.HomeTarget : _state.AwayTarget;
        var shade = Shade(isHome ? _state.HomeWon : _state.AwayWon, isHome ? _state.HomeOnHill : _state.AwayOnHill);
        if (names.Length == 0) return;

        using var scoreFont = new Font(FontFamily.GenericSansSerif, area.Height * 0.80f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var raceFont = new Font(FontFamily.GenericSansSerif, area.Height * 0.36f, FontStyle.Bold, GraphicsUnit.Pixel);
        var race = $"/{target}";
        var scoreSize = g.MeasureString(score, scoreFont);
        var raceSize = g.MeasureString(race, raceFont);
        var tally = scoreSize.Width + raceSize.Width * 0.7f;
        var left = isHome ? area.Right - tally : area.Left;

        using (var ink = new SolidBrush(shade))
        {
            g.DrawString(score, scoreFont, ink, left, area.Top + (area.Height - scoreSize.Height) / 2f);
        }

        using (var muted = new SolidBrush(Hint))
        {
            g.DrawString(race, raceFont, muted, left + scoreSize.Width - raceSize.Width * 0.3f, area.Bottom - raceSize.Height * 1.05f);
        }

        // Room is kept for the break dot whether or not it is showing, so the
        // names do not shift when the break moves.
        var dot = area.Height * 0.26f;
        var room = dot * 1.4f;
        var box = new RectangleF(
            isHome ? area.Left + room : area.Left + tally, area.Top, area.Width - tally - room, area.Height);
        if (box.Width < 20) return;

        using var block = NameLayout.Fit(g, names, " & ", area.Height * 0.52f, 9f, box.Size, FontStyle.Bold);
        NameLayout.Draw(g, block, box, isHome ? NameAlign.Left : NameAlign.Right, Paper);

        if (_state.Breaking != (isHome ? Side.Home : Side.Away)) return;

        using var gold = new SolidBrush(Won);
        g.FillEllipse(gold, isHome ? area.Left : area.Right - dot, area.Top + (area.Height - dot) / 2f, dot, dot);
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

        using var path = Shapes.RoundedRect(box, box.Height * 0.3f);
        using var face = new SolidBrush(NoticeFace);
        g.FillPath(face, path);

        using var ink = new SolidBrush(Ink);
        using var centred = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString(_notice, font, ink,
            new RectangleF(box.Left + padX, box.Top + padY, box.Width - padX * 2, text.Height + 2), centred);
    }

    /// <summary>
    /// The one button that matters before a match and once it is over, put
    /// where the eye already is - between the two scores.
    /// </summary>
    private void DrawAction(Graphics g, Rectangle area)
    {
        if (_actionText.Length == 0)
        {
            _action = Rectangle.Empty;
            return;
        }

        _action = area;
        var height = Math.Min(area.Height, (int)(area.Width * 0.42f));

        // A gap punched out of the background first, so it stands clear of the
        // plus buttons it sits over.
        var halo = Rectangle.Inflate(_action, (int)(height * 0.16f), (int)(height * 0.16f));
        using (var gap = Shapes.RoundedRect(halo, height * 0.30f))
        using (var background = new SolidBrush(Ink))
        {
            g.FillPath(background, gap);
        }

        using var path = Shapes.RoundedRect(_action, height * 0.22f);
        using var face = new SolidBrush(_hot == _action ? ActionHover : Won);
        g.FillPath(face, path);

        using var font = new Font(FontFamily.GenericSansSerif, height * 0.36f, FontStyle.Bold, GraphicsUnit.Pixel);
        var size = g.MeasureString(_actionText, font);
        using var ink = new SolidBrush(Ink);
        g.DrawString(_actionText, font, ink,
            _action.Left + (_action.Width - size.Width) / 2f,
            _action.Top + (_action.Height - size.Height) / 2f);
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

    private void DrawButton(Graphics g, Rectangle area, string glyph)
    {
        var hot = _hot == area;
        var updating = _updating is { } press && ButtonFor(press.Side, press.Delta) == area;
        using var path = Shapes.RoundedRect(area, Math.Min(area.Height, area.Width) * 0.18f);
        using var face = new SolidBrush(updating ? Hint : _locked ? LockedFace : hot ? ButtonHover : ButtonFace);
        g.FillPath(face, path);

        // Dots in place of the sign while it updates.
        if (updating) glyph = "•••";

        var glyphHeight = Math.Min(area.Height * 0.7f, area.Width * (updating ? 0.35f : 0.6f));
        using var glyphFont = new Font(FontFamily.GenericSansSerif, glyphHeight, FontStyle.Bold, GraphicsUnit.Pixel);
        var glyphSize = g.MeasureString(glyph, glyphFont);
        using var ink = new SolidBrush(updating ? Ink : _locked ? LockedInk : Paper);
        g.DrawString(glyph, glyphFont, ink,
            area.Left + (area.Width - glyphSize.Width) / 2f,
            area.Top + (area.Height - glyphSize.Height) / 2f);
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

        // Checked first: it sits over the plus buttons.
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
