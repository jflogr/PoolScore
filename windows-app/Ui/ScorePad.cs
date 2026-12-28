using PoolScoreTracker.Domain;

namespace PoolScoreTracker.Ui;

/// <summary>
/// The scoring area on its own: names, score, the plus and minus, the clocks
/// and the centre button, for a corner of a touchscreen while the main window
/// is minimised.
///
/// Phones asking to score show up here too. With the main window out of sight
/// its own bar is no use, and the phone would be left waiting.
/// </summary>
public sealed class ScorePad : PopOut
{
    public const string Key = "pad";

    private readonly Panel _askBar;
    private readonly Label _askLabel;

    public ScorePad() : base(Key, "Pool Score Pad", new Size(520, 260), new Size(360, 190))
    {
        BackColor = ColorTranslator.FromHtml("#2b3846");

        _askLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            ForeColor = BackColor,
            Font = new Font(FontFamily.GenericSansSerif, 10.5f)
        };

        var allow = AskButton("Allow", ColorTranslator.FromHtml("#2f7d4a"), Color.White);
        var deny = AskButton("Deny", Color.White, BackColor);
        allow.Click += (_, _) => Allowed?.Invoke(this, EventArgs.Empty);
        deny.Click += (_, _) => Denied?.Invoke(this, EventArgs.Empty);

        _askBar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = (int)(48 * DeviceDpi / 96f),
            BackColor = ColorTranslator.FromHtml("#fbf0d9"),
            Padding = new Padding(8, 4, 4, 4),
            Visible = false
        };
        _askBar.Controls.Add(_askLabel);
        _askBar.Controls.Add(allow);
        _askBar.Controls.Add(deny);

        Scoring.Dock = DockStyle.Fill;
        Controls.Add(Scoring);
        Controls.Add(_askBar);
    }

    public ScoringPanel Scoring { get; } = new();

    public event EventHandler? Allowed;
    public event EventHandler? Denied;

    /// <summary>The phone waiting for an answer, or empty for none.</summary>
    public void ShowAsk(string text)
    {
        _askLabel.Text = text;
        _askBar.Visible = text.Length > 0;
    }

    private static Button AskButton(string text, Color back, Color fore)
    {
        var button = new Button
        {
            Text = text,
            Dock = DockStyle.Right,
            Width = 84,
            TabStop = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = back,
            ForeColor = fore,
            Font = new Font(FontFamily.GenericSansSerif, 10f, FontStyle.Bold)
        };
        button.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#c9b27d");
        return button;
    }
}
