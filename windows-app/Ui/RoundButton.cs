using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace PoolScoreTracker.Ui;

public static class Shapes
{
    public static GraphicsPath RoundedRect(RectangleF r, float radius)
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
}

/// <summary>
/// A button with rounded corners: its icon, if it has one, then its label.
/// Never a tab stop, so a click does not leave it holding focus for the next
/// Space or Enter meant for something else.
/// </summary>
public class RoundButton : Button
{
    protected static readonly Color Ink = ColorTranslator.FromHtml("#2b3846");
    protected static readonly Color Faded = ColorTranslator.FromHtml("#a3aebb");

    private bool _hover;
    private bool _down;

    public RoundButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
        BackColor = Color.White;
        ForeColor = Ink;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Edge { get; set; } = ColorTranslator.FromHtml("#c4ccd6");

    protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { _hover = _down = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; base.OnMouseDown(e); Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; base.OnMouseUp(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Color.White);

        var box = new RectangleF(1, 1, Width - 3, Height - 3);
        using (var path = Shapes.RoundedRect(box, 9f))
        using (var face = new SolidBrush(!Enabled ? BackColor : _down ? Darker(0.12f) : _hover ? Darker(0.05f) : BackColor))
        using (var edge = new Pen(Edge, EdgeWidth))
        {
            g.FillPath(face, path);
            g.DrawPath(edge, path);
        }

        PaintContent(g);
    }

    protected virtual float EdgeWidth => 1f;

    protected virtual void PaintContent(Graphics g)
    {
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                                      | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        var colour = Enabled ? ForeColor : Faded;

        if (Image is not { } icon)
        {
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, colour, flags | TextFormatFlags.HorizontalCenter);
            return;
        }

        // Lined up on the left, so a column of these reads as a list; centred
        // where the button says so.
        var text = TextRenderer.MeasureText(g, Text, Font, Size, flags);
        var left = TextAlign == ContentAlignment.MiddleCenter
            ? Math.Max(8, (Width - icon.Width - 6 - text.Width) / 2)
            : 10;

        g.DrawImage(icon, left, (Height - icon.Height) / 2, icon.Width, icon.Height);
        left += icon.Width + 6;
        TextRenderer.DrawText(g, Text, Font, new Rectangle(left, 0, Width - left - 4, Height), colour, flags);
    }

    private Color Darker(float by) => Color.FromArgb(
        (int)(BackColor.R * (1 - by)), (int)(BackColor.G * (1 - by)), (int)(BackColor.B * (1 - by)));
}

/// <summary>
/// A tile that opens one of the windows: a small picture of it over its name,
/// lit while the window is open.
/// </summary>
public sealed class WindowTile : RoundButton
{
    private static readonly Color Screen = ColorTranslator.FromHtml("#2b3846");
    private static readonly Color Mark = ColorTranslator.FromHtml("#8ea0b4");
    private static readonly Color Gold = ColorTranslator.FromHtml("#d9a441");

    private readonly string _key;
    private bool _lit;

    public WindowTile(string key, string name)
    {
        _key = key;
        Text = name;
        Dock = DockStyle.Fill;
        Margin = new Padding(3);
        Font = new Font(FontFamily.GenericSansSerif, 10f, FontStyle.Bold);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Lit
    {
        get => _lit;
        set
        {
            _lit = value;
            BackColor = ColorTranslator.FromHtml(value ? "#d6e6f5" : "#ffffff");
            Edge = ColorTranslator.FromHtml(value ? "#5b8fc0" : "#c4ccd6");
            Invalidate();
        }
    }

    protected override float EdgeWidth => _lit ? 2f : 1f;

    protected override void PaintContent(Graphics g)
    {
        var label = Font.Height + 10;
        var height = Height - label - 12;
        var width = Math.Min(height * 1.7f, Width - 20);
        if (height > 10) PaintPicture(g, new RectangleF((Width - width) / 2f, 10, width, height));

        TextRenderer.DrawText(g, Text, Font, new Rectangle(2, Height - label, Width - 4, label - 4),
            Enabled ? ForeColor : Faded,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    private void PaintPicture(Graphics g, RectangleF at)
    {
        var mark = Enabled ? Mark : Color.White;
        var strong = Enabled ? Color.White : Color.White;
        var gold = Enabled ? Gold : Color.White;

        // Everything in tenths of the picture.
        void Fill(Color colour, float x, float y, float w, float h, float radius = 1.5f)
        {
            using var path = Shapes.RoundedRect(new RectangleF(
                at.X + at.Width * x / 10, at.Y + at.Height * y / 10, at.Width * w / 10, at.Height * h / 10), radius);
            using var brush = new SolidBrush(colour);
            g.FillPath(brush, path);
        }

        void Number(string text, Color colour, float centre)
        {
            using var font = new Font(FontFamily.GenericSansSerif, at.Height * 0.62f, FontStyle.Bold, GraphicsUnit.Pixel);
            var size = g.MeasureString(text, font);
            using var brush = new SolidBrush(colour);
            g.DrawString(text, font, brush, at.X + at.Width * centre / 10 - size.Width / 2, at.Y + at.Height * 0.56f - size.Height / 2);
        }

        var screen = Enabled ? Screen : Faded;

        if (_key == BannerForm.Key)
        {
            Fill(screen, 0, 3.2f, 10, 3.6f, 4f);
            Fill(mark, 0.8f, 4.5f, 2.2f, 1f);
            Fill(gold, 4.2f, 4.2f, 1.6f, 1.6f);
            Fill(mark, 7f, 4.5f, 2.2f, 1f);
            return;
        }

        Fill(screen, 0, 0, 10, 10, 4f);

        switch (_key)
        {
            case ScorePad.Key:
                Fill(mark, 0.8f, 1.3f, 8.4f, 0.9f);
                Fill(gold, 0.8f, 3.2f, 4f, 3.8f, 2.5f);
                Fill(gold, 5.2f, 3.2f, 4f, 3.8f, 2.5f);
                Fill(mark, 1.8f, 7.9f, 2f, 1.1f);
                Fill(mark, 6.2f, 7.9f, 2f, 1.1f);
                break;

            case ScoreboardForm.Key:
                Fill(mark, 1.2f, 1.2f, 2.6f, 1f);
                Fill(mark, 6.2f, 1.2f, 2.6f, 1f);
                Number("5", gold, 2.5f);
                Number("3", strong, 7.5f);
                break;

            case TableForm.StandingsKey:
                Fill(gold, 1, 1.5f, 8, 1.3f);
                Fill(mark, 1, 3.6f, 6.4f, 1.3f);
                Fill(mark, 1, 5.7f, 4.8f, 1.3f);
                Fill(mark, 1, 7.8f, 3.2f, 1.3f);
                break;

            default:
                for (var row = 0; row < 4; row++)
                {
                    var colour = row == 1 ? gold : mark;
                    Fill(colour, 1, 1.5f + row * 2.1f, 3.4f, 1.3f);
                    Fill(colour, 5.6f, 1.5f + row * 2.1f, 3.4f, 1.3f);
                }

                break;
        }
    }
}
