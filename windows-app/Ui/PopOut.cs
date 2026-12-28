using System.Runtime.InteropServices;
using System.Text.Json;
using PoolScoreTracker.Domain;

namespace PoolScoreTracker.Ui;

/// <summary>
/// One view of the match in a window of its own, to be put wherever it is
/// wanted: moved, resized, or full screen with F11 or a double click (Escape
/// comes back). Each remembers its place, and the ones left open when the app
/// closes are open again next time.
///
/// None is owned by the main window. An owned window goes down with its owner,
/// and the point of these is to minimise the main one and leave them up.
/// </summary>
public abstract class PopOut : Form
{
    private readonly string _key;
    private readonly bool _fixed;
    private bool _fullScreen;
    private bool _closingWithApp;
    private Rectangle _windowed;

    /// <param name="key">What its place is saved under.</param>
    /// <param name="size">Client size the first time it is opened, at 96 DPI.</param>
    /// <param name="smallest">As small as it may be made, at 96 DPI.</param>
    /// <param name="fixedSize">Exactly that size in pixels, with no frame and no full screen.</param>
    protected PopOut(string key, string title, Size size, Size smallest, bool fixedSize = false)
    {
        _key = key;
        _fixed = fixedSize;
        Text = title;
        DoubleBuffered = true;
        ResizeRedraw = true;
        Icon = Icons.App;

        if (fixedSize)
        {
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            ClientSize = size;
            StartPosition = FormStartPosition.CenterScreen;

            if (Places.Find(key) is { } spot)
            {
                StartPosition = FormStartPosition.Manual;
                Location = spot.Bounds.Location;
            }

            return;
        }

        var scale = DeviceDpi / 96f;
        MinimumSize = new Size((int)(smallest.Width * scale), (int)(smallest.Height * scale));
        ClientSize = new Size((int)(size.Width * scale), (int)(size.Height * scale));
        StartPosition = FormStartPosition.WindowsDefaultLocation;

        if (Places.Find(key) is { } place)
        {
            StartPosition = FormStartPosition.Manual;
            Bounds = place.Bounds;
            if (place.FullScreen) SetFullScreen(true);
        }
    }

    /// <summary>Raised when a scoring key is pressed while this window has focus.</summary>
    public event EventHandler<(Side Side, int Delta)>? Scored;

    /// <summary>Whether this window was open when the app last closed.</summary>
    public static bool WasOpen(string key) => Places.Find(key)?.Open ?? false;

    /// <summary>Closed because the app is, rather than put away: it opens again next time.</summary>
    public void CloseWithApp()
    {
        _closingWithApp = true;
        Close();
    }

    private void SetFullScreen(bool on)
    {
        if (_fixed || on == _fullScreen) return;

        if (on)
        {
            _windowed = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            var screen = Screen.FromRectangle(Bounds);

            // Normal first: a maximised window keeps clear of the taskbar even
            // with its border gone.
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            Bounds = screen.Bounds;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            Bounds = _windowed;
        }

        _fullScreen = on;
    }

    protected override void OnDoubleClick(EventArgs e)
    {
        base.OnDoubleClick(e);
        SetFullScreen(!_fullScreen);
    }

    /// <summary>
    /// The scoring keys work in every window. There is nothing in these to type
    /// into, so anything the scorer recognises is theirs.
    /// </summary>
    protected override bool ProcessCmdKey(ref Message message, Keys keyData)
    {
        if (Shortcuts.Read(keyData) is { } shortcut)
        {
            if (!Shortcuts.IsRepeat(message)) Scored?.Invoke(this, shortcut);
            return true;
        }

        if (keyData == Keys.F11 || (keyData == Keys.Escape && _fullScreen))
        {
            SetFullScreen(!_fullScreen);
            return true;
        }

        return base.ProcessCmdKey(ref message, keyData);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel) return;

        var bounds = _fullScreen ? _windowed
            : WindowState == FormWindowState.Normal ? Bounds
            : RestoreBounds;
        var open = _closingWithApp || e.CloseReason == CloseReason.WindowsShutDown;
        Places.Save(_key, new Place(bounds.X, bounds.Y, bounds.Width, bounds.Height, _fullScreen, open));
    }

    // -------------------------------------------------------- staying awake

    private static int _showing;

    /// <summary>
    /// Scoring from a phone does not count as using the PC, so Windows would
    /// turn the screens off in the middle of a match. Not while one of these
    /// is up for people to read.
    /// </summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_showing++ == 0) SetThreadExecutionState(Continuous | DisplayRequired);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (--_showing == 0) SetThreadExecutionState(Continuous);
        base.OnFormClosed(e);
    }

    private const uint Continuous = 0x80000000;
    private const uint DisplayRequired = 0x00000002;

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    // ----------------------------------------------------- where it was left

    private sealed record Place(int X, int Y, int Width, int Height, bool FullScreen, bool Open)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Rectangle Bounds => new(X, Y, Width, Height);
    }

    /// <summary>
    /// Every window's place on the desktop, kept beside the session but not in
    /// it: where the windows go has nothing to do with the match.
    /// </summary>
    private static class Places
    {
        private static readonly string File =
            Path.Combine(Path.GetDirectoryName(SessionStore.Path)!, "windows.json");

        private static readonly Dictionary<string, Place> All = Load();

        private static Dictionary<string, Place> Load()
        {
            try
            {
                return JsonSerializer.Deserialize<Dictionary<string, Place>>(System.IO.File.ReadAllText(File)) ?? [];
            }
            catch (Exception)
            {
                return []; // no file yet, or not one we can read: place them afresh
            }
        }

        /// <summary>Null if never saved, or if the monitor it was on is no longer there.</summary>
        public static Place? Find(string key)
        {
            if (!All.TryGetValue(key, out var place) || place is null) return null;

            var middle = new Point(place.X + place.Width / 2, place.Y + place.Height / 2);
            return Screen.AllScreens.Any(screen => screen.Bounds.Contains(middle)) ? place : null;
        }

        public static void Save(string key, Place place)
        {
            All[key] = place;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(File)!);
                System.IO.File.WriteAllText(File, JsonSerializer.Serialize(All));
            }
            catch (Exception)
            {
                // It will just open in its usual place next time.
            }
        }
    }
}
