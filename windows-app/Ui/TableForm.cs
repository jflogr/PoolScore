using PoolScoreTracker.Server;

namespace PoolScoreTracker.Ui;

public enum RowTone
{
    Normal,

    /// <summary>The match being played.</summary>
    Current,

    /// <summary>Not played yet.</summary>
    Waiting
}

/// <summary>A column's heading, its share of the width, and which way its text leans.</summary>
public sealed record TableColumn(string Title, float Share, StringAlignment Align);

public sealed record TableRow(string[] Cells, RowTone Tone = RowTone.Normal);

/// <summary>Everything a table window shows. An empty table says <see cref="Nothing"/> instead.</summary>
public sealed record TableContent(
    string Title, string Subtitle, TableColumn[] Columns, TableRow[] Rows, string Nothing = "");

/// <summary>
/// The standings or the matches in a window of their own, the text sized to
/// the window so it is as big as the space allows. Shows the same figures as
/// the phones and the OBS views, from the same snapshot.
/// </summary>
public sealed class TableForm : PopOut
{
    public const string StandingsKey = "standings";
    public const string MatchesKey = "matches";

    private static readonly Color Ink = ColorTranslator.FromHtml("#2b3846");
    private static readonly Color Block = ColorTranslator.FromHtml("#16202b");
    private static readonly Color Line = ColorTranslator.FromHtml("#33445a");
    private static readonly Color Muted = ColorTranslator.FromHtml("#8ea0b4");
    private static readonly Color Gold = ColorTranslator.FromHtml("#d9a441");

    private TableContent _content = new(string.Empty, string.Empty, [], []);

    public TableForm(string key, string title, Size size) : base(key, title, size, new Size(260, 160))
    {
        BackColor = Ink;
    }

    public void Show(TableContent content)
    {
        _content = content;
        Invalidate();
    }

    // -------------------------------------------------------------- content

    // Both are about a round robin: who is ahead in it, and who plays whom.
    // Singles and doubles have nothing planned, and their history belongs on
    // the Player stats tab.

    public static TableContent Standings(Snapshot snapshot)
    {
        if (snapshot.Upcoming.Length == 0) return RoundRobinOnly("Standings", snapshot);

        return new TableContent("Standings", snapshot.Heading,
        [
            new("Player", 4f, StringAlignment.Near),
            new("Wins", 1.7f, StringAlignment.Center),
            new("Games", 1.9f, StringAlignment.Center),
            new("Possible", 2f, StringAlignment.Center)
        ],
        [
            .. snapshot.Leaders.Select(row => new TableRow(
                [row.Name, $"{row.Wins}/{row.Played}", $"{row.RacksWon}-{row.RacksLost}", $"{row.Possible}"]))
        ], "No players yet");
    }

    public static TableContent Matches(Snapshot snapshot)
    {
        if (snapshot.Upcoming.Length == 0) return RoundRobinOnly("Matches", snapshot);

        return new TableContent("Matches", snapshot.Heading,
        [
            new("#", 1f, StringAlignment.Center),
            new("Home", 4f, StringAlignment.Far),
            new("Score", 1.8f, StringAlignment.Center),
            new("Away", 4f, StringAlignment.Near)
        ],
        [
            .. snapshot.Upcoming.Select(match => new TableRow(
                [match.Set.ToString(), match.Home, match.Score ?? "v", match.Away],
                match.Status switch
                {
                    "current" => RowTone.Current,
                    "waiting" => RowTone.Waiting,
                    _ => RowTone.Normal
                }))
        ]);
    }

    private static TableContent RoundRobinOnly(string title, Snapshot snapshot) =>
        new(title, snapshot.Heading, [new(string.Empty, 1f, StringAlignment.Near)], [], "For round robins only");

    // -------------------------------------------------------------- drawing

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        g.Clear(Ink);

        float width = ClientSize.Width;
        float height = ClientSize.Height;
        if (width < 60 || height < 40 || _content.Columns.Length == 0) return;

        // The title is worth two rows and the headings one. Rows stop growing
        // when the text would be too wide for its column.
        var rows = Math.Max(_content.Rows.Length, 3);
        var rowHeight = Math.Min(height / (rows + 2.8f), width / 11f);
        var pad = width * 0.02f;

        using var bold = new Font(FontFamily.GenericSansSerif, rowHeight * 0.56f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var small = new Font(FontFamily.GenericSansSerif, rowHeight * 0.40f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var title = new Font(FontFamily.GenericSansSerif, rowHeight * 0.78f, FontStyle.Bold, GraphicsUnit.Pixel);

        var top = DrawTitle(g, title, small, width, rowHeight, pad);

        if (_content.Rows.Length == 0)
        {
            DrawCell(g, _content.Nothing, bold, Muted, new RectangleF(pad, top, width - pad * 2, rowHeight * 2), StringAlignment.Center);
            return;
        }

        var share = (width - pad * 2) / _content.Columns.Sum(column => column.Share);

        var x = pad;
        foreach (var column in _content.Columns)
        {
            DrawCell(g, column.Title, small, Muted, new RectangleF(x, top, column.Share * share, rowHeight), column.Align);
            x += column.Share * share;
        }

        top += rowHeight;

        using var line = new SolidBrush(Line);
        using var block = new SolidBrush(Block);

        foreach (var row in _content.Rows)
        {
            if (row.Tone == RowTone.Current) g.FillRectangle(block, 0, top, width, rowHeight);
            g.FillRectangle(line, 0, top, width, 1);

            var colour = row.Tone switch { RowTone.Current => Gold, RowTone.Waiting => Muted, _ => Color.White };

            x = pad;
            for (var i = 0; i < _content.Columns.Length; i++)
            {
                var column = _content.Columns[i];
                DrawCell(g, row.Cells[i], bold, colour, new RectangleF(x, top, column.Share * share, rowHeight), column.Align);
                x += column.Share * share;
            }

            top += rowHeight;
        }
    }

    private float DrawTitle(Graphics g, Font title, Font small, float width, float rowHeight, float pad)
    {
        var height = rowHeight * 1.8f;
        using var block = new SolidBrush(Block);
        g.FillRectangle(block, 0, 0, width, height);

        DrawCell(g, _content.Title, title, Color.White,
            new RectangleF(pad, rowHeight * 0.1f, width - pad * 2, rowHeight), StringAlignment.Near);
        DrawCell(g, _content.Subtitle, small, Muted,
            new RectangleF(pad, rowHeight * 1.08f, width - pad * 2, rowHeight * 0.6f), StringAlignment.Near);
        return height;
    }

    /// <summary>One line in a box, cut short with dots if it has to be.</summary>
    private static void DrawCell(Graphics g, string text, Font font, Color colour, RectangleF box, StringAlignment align)
    {
        using var format = new StringFormat(StringFormatFlags.NoWrap)
        {
            Alignment = align,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter
        };
        using var brush = new SolidBrush(colour);
        g.DrawString(text, font, brush, box, format);
    }
}
