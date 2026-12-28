using System.ComponentModel;
using System.Drawing.Drawing2D;
using PoolScoreTracker.Domain;

namespace PoolScoreTracker.Ui;

/// <summary>
/// The score to be read at a distance: names, two very large numbers and the
/// race. Everything scales with the window, from a small tile to full screen.
/// </summary>
public sealed class ScoreboardForm : PopOut
{
    public const string Key = "scoreboard";

    private static readonly Color Ink = ColorTranslator.FromHtml("#16202b");
    private static readonly Color Paper = Color.White;
    private static readonly Color Muted = ColorTranslator.FromHtml("#8ea0b4");
    private static readonly Color Empty = ColorTranslator.FromHtml("#33445a");
    private static readonly Color Hill = ColorTranslator.FromHtml("#d9a441");

    private BannerState _state = BannerState.Blank;

    public ScoreboardForm() : base(Key, "Pool Score Scoreboard", new Size(640, 360), new Size(240, 150))
    {
        BackColor = Ink;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public BannerState State
    {
        get => _state;
        set
        {
            _state = value;
            Invalidate();
        }
    }

    // ------------------------------------------------------------- drawing

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        g.Clear(Ink);

        float width = ClientSize.Width;
        float height = ClientSize.Height;
        if (width < 100 || height < 100) return;

        // No names left means every match of a round robin has been played.
        if (_state.Waiting || _state.HomeNames.Length == 0)
        {
            var all = new RectangleF(width * 0.05f, 0, width * 0.9f, height);
            DrawText(g, _state.Waiting ? "WAITING FOR MATCH" : "ALL MATCHES PLAYED", all, height * 0.2f, Paper);
            return;
        }

        var pad = Math.Min(width, height) * 0.03f;
        var half = width / 2f;
        var home = new RectangleF(pad, pad, half - pad * 2, height - pad * 2);
        var away = new RectangleF(half + pad, pad, half - pad * 2, height - pad * 2);

        // Shared sizes, so neither side looks more important than the other.
        var nameBox = new SizeF(home.Width, home.Height * 0.27f);
        var nameSize = Math.Min(
            MeasureNames(g, _state.HomeNames, nameBox),
            MeasureNames(g, _state.AwayNames, nameBox));

        var numberBox = new SizeF(home.Width, home.Height * 0.56f);
        var numberSize = Math.Min(
            NumberSize(g, _state.HomeScore, numberBox),
            NumberSize(g, _state.AwayScore, numberBox));

        DrawSide(g, home, nameBox, nameSize, numberSize, _state.HomeNames, _state.HomeScore, _state.HomeTarget,
                 _state.HomeOnHill || _state.HomeWon, _state.Breaking == Side.Home);
        DrawSide(g, away, nameBox, nameSize, numberSize, _state.AwayNames, _state.AwayScore, _state.AwayTarget,
                 _state.AwayOnHill || _state.AwayWon, _state.Breaking == Side.Away);

        using var line = new SolidBrush(Empty);
        var thick = Math.Max(2f, width * 0.002f);
        g.FillRectangle(line, half - thick / 2f, pad * 2, thick, height - pad * 4);
    }

    /// <summary>Names, then the score, then the race - with the break dot beside the race.</summary>
    private static void DrawSide(Graphics g, RectangleF area, SizeF nameBox, float nameSize, float numberSize,
                                 string[] names, int score, int target, bool lit, bool breaking)
    {
        using (var block = NameLayout.At(g, names, null, nameSize, nameBox.Width, FontStyle.Bold))
        {
            NameLayout.Draw(g, block, new RectangleF(area.Location, nameBox), NameAlign.Centre, Paper);
        }

        var numbers = new RectangleF(area.Left, area.Top + nameBox.Height, area.Width, area.Height * 0.56f);
        DrawDigits(g, score, numberSize, numbers, lit ? Hill : Paper);

        var foot = new RectangleF(area.Left, numbers.Bottom, area.Width, area.Bottom - numbers.Bottom);
        var text = $"RACE TO {target}";
        using var font = new Font(FontFamily.GenericSansSerif, foot.Height * 0.42f, FontStyle.Bold, GraphicsUnit.Pixel);
        var size = g.MeasureString(text, font);
        var left = foot.Left + (foot.Width - size.Width) / 2f;
        var middle = foot.Top + foot.Height / 2f;

        using var muted = new SolidBrush(Muted);
        g.DrawString(text, font, muted, left, middle - size.Height / 2f);

        if (!breaking) return;

        using var gold = new SolidBrush(Hill);
        var dot = foot.Height * 0.36f;
        g.FillEllipse(gold, left - dot * 1.3f, middle - dot / 2f, dot, dot);
    }

    private static float MeasureNames(Graphics g, string[] names, SizeF box)
    {
        using var block = NameLayout.Fit(g, names, null, box.Height * 0.62f, 12f, box, FontStyle.Bold);
        return block.Font.Size;
    }

    /// <summary>
    /// The digits as an outline. A font's line height leaves a lot of air above
    /// and below a number, and here that air is what would have made it bigger.
    /// </summary>
    private static GraphicsPath Digits(int score, float size)
    {
        var path = new GraphicsPath();
        path.AddString(score.ToString(), FontFamily.GenericSansSerif, (int)FontStyle.Bold, size,
                       PointF.Empty, StringFormat.GenericTypographic);
        return path;
    }

    /// <summary>Largest size at which this score fills the box. Always sized as if by an 8, so a 1 is no bigger.</summary>
    private static float NumberSize(Graphics g, int score, SizeF box)
    {
        const float probe = 100f;
        var widest = score < 10 ? 8 : 88;
        using var path = Digits(widest, probe);
        var bounds = path.GetBounds();
        return probe * Math.Min(box.Width * 0.9f / bounds.Width, box.Height * 0.92f / bounds.Height);
    }

    private static void DrawDigits(Graphics g, int score, float size, RectangleF box, Color colour)
    {
        using var path = Digits(score, size);
        var bounds = path.GetBounds();
        using var move = new Matrix();
        move.Translate(
            box.Left + (box.Width - bounds.Width) / 2f - bounds.Left,
            box.Top + (box.Height - bounds.Height) / 2f - bounds.Top);
        path.Transform(move);

        using var brush = new SolidBrush(colour);
        g.FillPath(brush, path);
    }

    private static void DrawText(Graphics g, string text, RectangleF box, float preferred, Color colour)
    {
        using var block = NameLayout.Fit(g, [text], null, preferred, 12f, box.Size, FontStyle.Bold);
        NameLayout.Draw(g, block, box, NameAlign.Centre, colour);
    }
}
