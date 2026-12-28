using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using PoolScoreTracker.Domain;

namespace PoolScoreTracker.Ui;

/// <summary>
/// What the stream banner shows. Names arrive ready to display, one entry per
/// player, so the banner can decide whether they share a line or take one each.
/// </summary>
public sealed record BannerState(
    string[] HomeNames,
    string[] AwayNames,
    int HomeScore,
    int AwayScore,
    int HomeTarget,
    int AwayTarget,
    Side? Breaking,
    bool Waiting = false)
{
    public static readonly BannerState Blank = new([], [], 0, 0, 3, 3, null);

    public bool HomeWon => HomeScore >= HomeTarget;
    public bool AwayWon => AwayScore >= AwayTarget;
    public bool HomeOnHill => !HomeWon && HomeScore == HomeTarget - 1;
    public bool AwayOnHill => !AwayWon && AwayScore == AwayTarget - 1;
}

/// <summary>
/// The score line, on nothing: the window is transparent, always the same size,
/// and only the rounded card on it can be seen. The scores stay in the middle
/// and the card reaches out just far enough each side for the names, so short
/// names do not leave a wide empty bar.
///
/// Drag it by the card. It has no title bar, so its tile or a right click
/// closes it.
/// </summary>
public sealed class BannerForm : PopOut
{
    public const string Key = "line";

    /// <summary>
    /// The near-black of the OBS views, but more solid: this one sits over other
    /// windows, whose text would show through and muddle the names.
    /// </summary>
    private static readonly Color Ink = Color.FromArgb(222, 22, 22, 22);

    /// <summary>The scores sit on their own darker block, the way a TV graphic does.</summary>
    private static readonly Color Block = Color.FromArgb(92, 0, 0, 0);

    private static readonly Color Paper = Color.White;
    private static readonly Color Muted = ColorTranslator.FromHtml("#c0c0c0");
    private static readonly Color Empty = Color.FromArgb(51, 255, 255, 255);
    private static readonly Color Hill = ColorTranslator.FromHtml("#d9a441");

    /// <summary>The window's size in pixels, always. What it shows is centred on it.</summary>
    private static readonly Size Canvas = new(1280, 96);

    private BannerState _state = BannerState.Blank;

    // The title is what OBS finds the window by, so it stays as it was.
    public BannerForm() : base(Key, "Pool Score Banner", Canvas, Size.Empty, fixedSize: true)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Close banner", null, (_, _) => Close());
        _menu = menu;
    }

    private readonly ContextMenuStrip _menu;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public BannerState State
    {
        get => _state;
        set
        {
            if (_state == value) return;
            _state = value;
            Render();
        }
    }

    // ------------------------------------------------- a window class of its own

    /// <summary>
    /// OBS finds its window again by title, class and exe, and when the exact
    /// one is not to be had it falls back to "a window of the same type" - the
    /// same class. Left to WinForms, the banner and the main window share one
    /// class, so OBS could land on the main window instead. Built on a class of
    /// its own, the banner is the only window of its type: OBS can only ever
    /// pick the banner, and with the banner closed it finds nothing at all.
    /// </summary>
    private const string WindowClass = "PoolScoreBanner";

    private static bool? _classReady;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            if (RegisterWindowClass()) parameters.ClassName = WindowClass;
            parameters.ExStyle |= Native.WS_EX_LAYERED;
            return parameters;
        }
    }

    /// <summary>
    /// Registers the class once, as a plain window that WinForms then builds
    /// the banner on (it names the result "WindowsForms10.PoolScoreBanner...").
    /// Global, so WinForms can look it up. If Windows will not have it, the
    /// banner quietly falls back to the shared class rather than failing.
    /// </summary>
    private static bool RegisterWindowClass()
    {
        if (_classReady is { } ready) return ready;

        var user32 = Native.GetModuleHandle("user32.dll");
        var windowClass = new Native.WNDCLASSEX
        {
            cbSize = (uint)Marshal.SizeOf<Native.WNDCLASSEX>(),
            style = Native.CS_GLOBALCLASS | Native.CS_DBLCLKS,
            lpfnWndProc = Native.GetProcAddress(user32, "DefWindowProcW"),
            hInstance = Native.GetModuleHandle(null),
            hCursor = Native.LoadCursor(IntPtr.Zero, Native.IDC_ARROW),
            lpszClassName = WindowClass
        };

        var registered = Native.RegisterClassEx(ref windowClass) != 0
                         || Marshal.GetLastWin32Error() == Native.ERROR_CLASS_ALREADY_EXISTS;

        _classReady = registered && windowClass.lpfnWndProc != IntPtr.Zero;
        return _classReady.Value;
    }

    private static class Native
    {
        public const uint CS_DBLCLKS = 0x0008;
        public const uint CS_GLOBALCLASS = 0x4000;
        public const int IDC_ARROW = 32512;
        public const int ERROR_CLASS_ALREADY_EXISTS = 1410;

        public const int WS_EX_LAYERED = 0x00080000;
        public const int WM_NCHITTEST = 0x0084;
        public const int WM_NCRBUTTONUP = 0x00A5;
        public const int HTCAPTION = 2;
        public const int ULW_ALPHA = 2;
        public const byte AC_SRC_ALPHA = 1;

        [StructLayout(LayoutKind.Sequential)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, IntPtr position, ref Size size,
            IntPtr source, ref Point from, int colourKey, ref BLENDFUNCTION blend, int flags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr window);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr window, IntPtr dc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr dc, IntPtr item);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr item);

        [StructLayout(LayoutKind.Sequential,
            CharSet = CharSet.Unicode)]
        public struct WNDCLASSEX
        {
            public uint cbSize;
            public uint style;
            public IntPtr lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            public string? lpszMenuName;
            public string lpszClassName;
            public IntPtr hIconSm;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern ushort RegisterClassEx(ref WNDCLASSEX windowClass);

        [DllImport("user32.dll")]
        public static extern IntPtr LoadCursor(IntPtr instance, int name);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string? name);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        public static extern IntPtr GetProcAddress(IntPtr module, string name);
    }

    // ------------------------------------------------------------ transparency

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Render();
    }

    /// <summary>
    /// Draws the card and hands it to Windows with its transparency. This is a
    /// layered window: it is never painted, only given a new picture, and that
    /// is what lets the rounded corners fade smoothly into what is behind.
    /// </summary>
    private void Render()
    {
        if (!IsHandleCreated || IsDisposed) return;

        using var picture = new Bitmap(Canvas.Width, Canvas.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(picture)) DrawCard(g);

        var screen = Native.GetDC(IntPtr.Zero);
        var memory = Native.CreateCompatibleDC(screen);
        var handle = picture.GetHbitmap(Color.FromArgb(0));
        var old = Native.SelectObject(memory, handle);

        try
        {
            var size = picture.Size;
            var from = Point.Empty;
            var blend = new Native.BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = Native.AC_SRC_ALPHA };
            Native.UpdateLayeredWindow(Handle, screen, IntPtr.Zero, ref size, memory, ref from, 0, ref blend, Native.ULW_ALPHA);
        }
        finally
        {
            Native.SelectObject(memory, old);
            Native.DeleteObject(handle);
            Native.DeleteDC(memory);
            Native.ReleaseDC(IntPtr.Zero, screen);
        }
    }

    /// <summary>The whole card works as a title bar; a right click, or a long press, offers to close it.</summary>
    protected override void WndProc(ref Message message)
    {
        switch (message.Msg)
        {
            case Native.WM_NCHITTEST:
                message.Result = Native.HTCAPTION;
                return;

            case Native.WM_NCRBUTTONUP:
                _menu.Show(Cursor.Position);
                return;
        }

        base.WndProc(ref message);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _menu.Dispose();
        base.Dispose(disposing);
    }

    private void DrawCard(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

        var width = Canvas.Width;
        var height = Canvas.Height;

        // The score block takes more of the height than it did at 120px, so
        // trimming the banner costs mostly margin rather than the numbers.
        var blockHeight = height * 0.84f;
        var blockTop = (height - blockHeight) / 2f;
        var centre = height / 2f;

        var gap = height * 0.10f;
        var pad = height * 0.16f;
        var barWidth = height * 0.85f;
        var barHeight = height * 0.155f;
        var dot = (int)(height * 0.11);
        var dotSpace = dot + gap / 2f;

        // Being set up: no names that might not be the ones playing, no score -
        // just the block, saying so.
        if (_state.Waiting)
        {
            DrawWaiting(g, width, height, blockTop, blockHeight, pad);
            return;
        }

        using var numberFont = new Font(FontFamily.GenericSansSerif, blockHeight * 0.56f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var raceFont = new Font(FontFamily.GenericSansSerif, blockHeight * 0.26f, FontStyle.Bold, GraphicsUnit.Pixel);

        // Both scores get the same width so the block does not jump about when
        // a single digit becomes two.
        var numberWidth = Math.Max(
            g.MeasureString(_state.HomeScore.ToString(), numberFont).Width,
            g.MeasureString(_state.AwayScore.ToString(), numberFont).Width);
        numberWidth = Math.Max(numberWidth, g.MeasureString("0", numberFont).Width * 1.2f);

        var race = Race(_state.HomeTarget, _state.AwayTarget);
        var raceWidth = race.Length > 0 ? g.MeasureString(race, raceFont).Width : 0f;

        // bar | score | (race) | score | bar
        var parts = race.Length > 0
            ? new[] { barWidth, numberWidth, raceWidth, numberWidth, barWidth }
            : [barWidth, numberWidth, numberWidth, barWidth];

        var blockWidth = pad * 2 + parts.Sum() + gap * (parts.Length - 1);
        var blockLeft = (width - blockWidth) / 2f;

        // Long names go on two lines, a player to each, rather than on one that
        // runs across the picture. Both sides do it together, so they match.
        var sideWidth = Math.Min(LongestLine, blockLeft - gap - dotSpace - pad);
        var separator = TooLong(g, _state.HomeNames, height * 0.38f, sideWidth)
                        || TooLong(g, _state.AwayNames, height * 0.38f, sideWidth) ? null : " | ";
        var nameBox = new SizeF(sideWidth, height - gap);
        var nameSize = Math.Min(
            Measure(g, _state.HomeNames, separator, height * 0.38f, nameBox),
            Measure(g, _state.AwayNames, separator, height * 0.38f, nameBox));

        // The card reaches from the outside of one side's names to the
        // outside of the other's. Room for the break dot is always in it, so
        // it does not change size as the break moves.
        var cardLeft = CardEdge(g, _state.HomeNames, separator, nameSize, sideWidth, blockLeft, gap, dotSpace, pad);
        var cardRight = width - CardEdge(g, _state.AwayNames, separator, nameSize, sideWidth, blockLeft, gap, dotSpace, pad);
        DrawPlate(g, new RectangleF(cardLeft, 0, cardRight - cardLeft, height), height * 0.2f, Ink);

        DrawPlate(g, new RectangleF(blockLeft, blockTop, blockWidth, blockHeight), blockHeight * 0.16f, Block);

        // Laid out first, drawn second: the race has to be placed against where
        // the two scores actually end up, not where its own slot happens to be.
        var x = blockLeft + pad;
        var homeBar = x;
        x += barWidth + gap;

        var homeLeft = x;
        x += numberWidth + gap;

        if (race.Length > 0) x += raceWidth + gap;

        var awayLeft = x;
        x += numberWidth + gap;
        var awayBar = x;

        DrawBar(g, new RectangleF(homeBar, centre - barHeight / 2f, barWidth, barHeight),
                _state.HomeScore, _state.HomeTarget, _state.HomeOnHill || _state.HomeWon);

        DrawNumber(g, _state.HomeScore, numberFont, homeLeft, numberWidth, centre,
                   _state.HomeOnHill || _state.HomeWon);

        DrawNumber(g, _state.AwayScore, numberFont, awayLeft, numberWidth, centre,
                   _state.AwayOnHill || _state.AwayWon);

        DrawBar(g, new RectangleF(awayBar, centre - barHeight / 2f, barWidth, barHeight),
                _state.AwayScore, _state.AwayTarget, _state.AwayOnHill || _state.AwayWon);

        if (race.Length > 0)
        {
            // Dead centre of the gap between the two scores, and on their middle
            // line rather than their baseline - the brackets reach below the
            // line themselves, so matching baselines leaves the smaller text
            // looking like it has slipped.
            var size = g.MeasureString(race, raceFont);
            var middle = (homeLeft + numberWidth + awayLeft) / 2f;

            using var muted = new SolidBrush(Muted);
            g.DrawString(race, raceFont, muted, middle - size.Width / 2f, centre - size.Height / 2f);
        }

        DrawName(g, _state.HomeNames, separator, nameSize, nameBox, blockLeft - gap, centre,
                 rightAligned: true, breaking: _state.Breaking == Side.Home, dot, dotSpace);

        DrawName(g, _state.AwayNames, separator, nameSize, nameBox, blockLeft + blockWidth + gap, centre,
                 rightAligned: false, breaking: _state.Breaking == Side.Away, dot, dotSpace);
    }

    /// <summary>As wide as one side's names may be, in pixels.</summary>
    private const float LongestLine = 290f;

    private static bool TooLong(Graphics g, string[] names, float size, float room)
    {
        if (names.Length < 2) return false;
        using var font = new Font(FontFamily.GenericSansSerif, size, FontStyle.Bold, GraphicsUnit.Pixel);
        return g.MeasureString(string.Join(" | ", names), font).Width > room;
    }

    /// <summary>How far in from the side of the window the card starts.</summary>
    private static float CardEdge(
        Graphics g, string[] names, string? separator, float size, float room, float blockLeft, float gap, float dotSpace, float pad)
    {
        // Nobody picked yet: just a border round the scores.
        if (names.Length == 0) return blockLeft - gap;

        using var block = NameLayout.At(g, names, separator, size, room, FontStyle.Bold);
        var widest = block.Lines.Max(line => g.MeasureString(line, block.Font).Width);
        return Math.Max(0f, blockLeft - gap - dotSpace - widest - pad);
    }

    private static void DrawPlate(Graphics g, RectangleF box, float radius, Color colour)
    {
        using var path = Shapes.RoundedRect(box, radius);
        using var brush = new SolidBrush(colour);
        g.FillPath(brush, path);
    }

    private const string WaitingText = "WAITING FOR MATCH";

    private static void DrawWaiting(Graphics g, int width, int height, float blockTop, float blockHeight, float pad)
    {
        using var font = new Font(FontFamily.GenericSansSerif, blockHeight * 0.34f, FontStyle.Bold, GraphicsUnit.Pixel);
        var text = g.MeasureString(WaitingText, font);
        var blockWidth = text.Width + pad * 4;
        var blockLeft = (width - blockWidth) / 2f;

        var border = blockTop;
        DrawPlate(g, new RectangleF(blockLeft - border, 0, blockWidth + border * 2, height), height * 0.2f, Ink);
        DrawPlate(g, new RectangleF(blockLeft, blockTop, blockWidth, blockHeight), blockHeight * 0.16f, Block);

        using var paper = new SolidBrush(Paper);
        g.DrawString(WaitingText, font, paper,
            (width - text.Width) / 2f,
            blockTop + (blockHeight - text.Height) / 2f);
    }

    /// <summary>
    /// The race, as it sits between the two scores. One number while both sides
    /// are chasing the same total; on a handicap they are chasing different
    /// ones, so both are shown - home first, the way the scores read.
    /// </summary>
    private static string Race(int home, int away)
    {
        if (home < 1 || away < 1) return string.Empty;
        return home == away ? $"({home})" : $"({home}/{away})";
    }

    private static void DrawNumber(Graphics g, int score, Font font, float left, float width, float centre, bool lit)
    {
        var text = score.ToString();
        var size = g.MeasureString(text, font);
        using var brush = new SolidBrush(lit ? Hill : Paper);
        g.DrawString(text, font, brush, left + (width - size.Width) / 2f, centre - size.Height / 2f);
    }

    /// <summary>
    /// One segment per rack in that side's race, filling as they are won. With
    /// a handicap the two bars hold different numbers of segments, so what
    /// reads across is how full each one is.
    /// </summary>
    private static void DrawBar(Graphics g, RectangleF box, int score, int target, bool lit)
    {
        if (target < 1) return;

        var gap = Math.Max(1.5f, box.Width / (target * 14f));
        var segment = (box.Width - gap * (target - 1)) / target;
        var radius = Math.Min(segment, box.Height) * 0.28f;

        for (var i = 0; i < target; i++)
        {
            var cell = new RectangleF(box.Left + i * (segment + gap), box.Top, segment, box.Height);
            using var path = Shapes.RoundedRect(cell, radius);
            using var brush = new SolidBrush(i < score ? lit ? Hill : Paper : Empty);
            g.FillPath(brush, path);
        }
    }

    /// <summary>Largest font size at which this side's names fit the box.</summary>
    private static float Measure(Graphics g, string[] names, string? separator, float preferred, SizeF box)
    {
        using var block = NameLayout.Fit(g, names, separator, preferred, 10f, box, FontStyle.Bold);
        return block.Font.Size;
    }

    private static void DrawName(Graphics g, string[] names, string? separator, float fontSize, SizeF box,
                                 float edge, float centre,
                                 bool rightAligned, bool breaking, int dot, float dotSpace)
    {
        using var block = NameLayout.At(g, names, separator, fontSize, box.Width, FontStyle.Bold);

        var area = new RectangleF(
            rightAligned ? edge - dotSpace - box.Width : edge + dotSpace,
            centre - box.Height / 2f,
            box.Width,
            box.Height);

        NameLayout.Draw(g, block, area, rightAligned ? NameAlign.Right : NameAlign.Left, Paper);

        if (!breaking) return;

        using var gold = new SolidBrush(Hill);
        var dotX = rightAligned ? edge - dot : edge;
        g.FillEllipse(gold, dotX, centre - dot / 2f, dot, dot);
    }
}
