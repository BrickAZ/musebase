using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Musebase.Engine;
using Musebase.Windows.Services;
using RepeatMode = Windows.Media.MediaPlaybackAutoRepeatMode;

namespace Musebase.Windows;

internal partial class WidePlayer : UserControl
{
    private readonly MiniWindow _window;
    private readonly MiniWindowActions _actions;
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background);
    private readonly Brush _green;
    private static readonly Brush Muted = new SolidColorBrush(Color.FromRgb(194, 197, 198));
    private readonly GradientStop _tint;
    private PanelPlayback? _frame, _drag;
    private (string? Title, string? Artist, string? Album, string? Source) _track;
    private long _messageUntil;
    private bool _busy;

    internal WidePlayer(MiniWindow window, MiniWindowActions actions, AppSettings settings)
    {
        InitializeComponent();
        _window = window;
        _actions = actions;
        _settings = settings;
        _green = (Brush)Resources["Green"];
        var background = ((RadialGradientBrush)Surface.Background).Clone();
        Surface.Background = background;
        _tint = background.GradientStops[0];
        MuseIcon.Source = window.Icon;
        _timer.Interval = TimeSpan.FromMilliseconds(350);
        _timer.Tick += (_, _) => Refresh();
        IsVisibleChanged += (_, _) => UpdateTimer();
        Unloaded += (_, _) => Stop();
    }

    internal void UpdateTimer()
    {
        if (IsVisible && _window.WindowState == WindowState.Normal && _window.Content == this)
        {
            Refresh();
            _timer.Start();
        }
        else Stop();
    }

    internal void Stop()
    {
        _timer.Stop();
        if (Seek.IsMouseCaptured) Seek.ReleaseMouseCapture();
    }

    private static void Hint(FrameworkElement element, string key)
    {
        var label = Loc.T(key);
        element.ToolTip = label;
        AutomationProperties.SetName(element, label);
    }

    internal void Localize()
    {
        Hint(Options, "mini.more");
        Hint(Minimize, "mini.minimize");
        Hint(Dismiss, "mini.close");
        Hint(Play, "controls.playPause");
        Hint(Previous, "controls.previous");
        Hint(Next, "controls.next");
        Hint(Seek, "mini.seek");
        LyricsLabel.Text = Loc.T("mini.lyricIcon");
        SyncLyrics(_actions.IsOverlayVisible());
        SyncPin();
        SetTrack(_track.Title, _track.Artist, _track.Album, _track.Source);
        SetControls(_actions.GetControls(), _actions.IsPlaying());
        Refresh();
    }

    internal void SetTrack(string? title, string? artist, string? album, string? source)
    {
        if (_track != (title, artist, album, source))
        {
            _track = (title, artist, album, source);
            _messageUntil = 0;
            _frame = null;
            if (Seek.IsMouseCaptured) Seek.ReleaseMouseCapture();
            ShowTime(0, TimeSpan.Zero);
        }
        bool spotify = MediaSessionPolicy.IsSpotify(source);
        Brand.Text = spotify ? "Spotify" : "Musebase Preview";
        SpotifyIcon.Visibility = spotify ? Visibility.Visible : Visibility.Collapsed;
        MuseIcon.Visibility = !spotify && MuseIcon.Source != null ? Visibility.Visible : Visibility.Collapsed;
        Brand.ToolTip = source;
        var text = string.IsNullOrWhiteSpace(title) ? Loc.T("mini.noTrack") : title;
        Song.Text = text;
        Song.ToolTip = title;
        Artist.Text = artist ?? "";
        Artist.ToolTip = string.IsNullOrWhiteSpace(album) ? artist : $"{artist} · {album}";
        var typeface = new Typeface(Song.FontFamily, Song.FontStyle, Song.FontWeight, Song.FontStretch);
        double width = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            typeface, 31, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip).Width;
        Song.FontSize = Math.Clamp(31 * 280 / Math.Max(1, width), 19, 31);
        if (IsVisible) Refresh();
    }

    internal void SetStatus(string text) => Status.ToolTip = text;

    internal void SetControls(PlaybackControls controls, bool playing)
    {
        Previous.IsEnabled = controls.CanPrevious;
        Play.IsEnabled = controls.CanPlayPause;
        Next.IsEnabled = controls.CanNext;
        PlayGlyph.Visibility = playing ? Visibility.Collapsed : Visibility.Visible;
        PauseGlyph.Visibility = playing ? Visibility.Visible : Visibility.Collapsed;
        if (Environment.TickCount64 < _messageUntil) return;
        Status.Text = Loc.T(string.IsNullOrEmpty(_track.Title) ? "mini.waiting" :
            playing ? "mini.playing" : "mini.paused");
        Status.Foreground = playing && _track.Title != null ? _green : Muted;
    }

    internal void SetArt(BitmapSource? image)
    {
        if (ReferenceEquals(image, Art.Source) && image != null) return;
        Art.Source = image;
        Placeholder.Visibility = image == null ? Visibility.Visible : Visibility.Collapsed;
        var color = Color.FromRgb(28, 51, 48);
        if (image != null)
        {
            try { color = AlbumTint(image); }
            catch (Exception) { /* Decoder failure should only affect the decoration. */ }
        }
        _tint.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(color, TimeSpan.FromMilliseconds(420)));
    }

    // Sample small, saturated regions more heavily than flat gray backgrounds.
    private static Color AlbumTint(BitmapSource source)
    {
        var scaled = new TransformedBitmap(source, new ScaleTransform(32d / source.PixelWidth, 32d / source.PixelHeight));
        var pixels = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);
        int stride = pixels.PixelWidth * 4;
        byte[] bytes = new byte[stride * pixels.PixelHeight];
        pixels.CopyPixels(bytes, stride, 0);
        double r = 0, g = 0, b = 0, sum = 0;
        for (int i = 0; i < bytes.Length; i += 4)
        {
            int blue = bytes[i], green = bytes[i + 1], red = bytes[i + 2];
            int hi = Math.Max(red, Math.Max(blue, green));
            int lo = Math.Min(red, Math.Min(blue, green));
            if (hi < 36 || bytes[i + 3] < 128) continue;
            var weight = Math.Pow(hi - lo + 4, 2);
            r += red * weight; g += green * weight; b += blue * weight;
            sum += weight;
        }
        var range = Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b));
        if (sum == 0 || range / sum < 14) return Color.FromRgb(53, 32, 43);
        var mid = (r + g + b) / 3;
        byte Channel(double c) => (byte)Math.Clamp(39 + 36 * (c - mid) / range, 22, 65);
        return Color.FromRgb(Channel(r), Channel(g), Channel(b));
    }

    private void Refresh()
    {
        SetControls(_actions.GetControls(), _actions.IsPlaying());
        var frame = _actions.ReadPanelPlayback?.Invoke();
        if (frame is { Track: var song } && (song.Title, song.Artist, song.Album, song.SourceAppId) != _track)
            frame = null;
        _frame = frame;
        Shuffle.IsEnabled = !_busy && frame?.ToggleShuffle != null;
        Repeat.IsEnabled = !_busy && frame?.CycleRepeat != null;
        Shuffle.Foreground = frame?.Shuffle == true ? _green : Muted;
        Hint(Shuffle, frame?.Shuffle == true ? "mini.shuffleOff" : "mini.shuffleOn");
        var mode = frame?.Repeat ?? RepeatMode.None;
        Repeat.Foreground = mode == RepeatMode.None ? Muted : _green;
        One.Visibility = mode == RepeatMode.Track ? Visibility.Visible : Visibility.Collapsed;
        Hint(Repeat, mode == RepeatMode.None ? "mini.repeatList" :
            mode == RepeatMode.List ? "mini.repeatOne" : "mini.repeatOff");
        Seek.IsEnabled = !_busy && frame?.Seek != null;
        if (_drag != null || _busy) return;
        double fraction = frame != null && frame.Duration > TimeSpan.Zero
            ? frame.Position.TotalSeconds / frame.Duration.TotalSeconds : 0;
        ShowTime(fraction, frame?.Duration ?? TimeSpan.Zero);
    }

    private void ShowTime(double fraction, TimeSpan duration)
    {
        fraction = Math.Clamp(fraction, 0, 1);
        Fill.Width = fraction * 320;
        ThumbPosition.X = Fill.Width - 4;
        Knob.Visibility = duration > TimeSpan.Zero ? Visibility.Visible : Visibility.Collapsed;
        Elapsed.Text = PanelGeometry.TimeLabel(duration * fraction);
        Duration.Text = duration > TimeSpan.Zero ? PanelGeometry.TimeLabel(duration) : "–:––";
    }

    private void Notify(string message)
    {
        _messageUntil = Environment.TickCount64 + 2200;
        Status.Foreground = Brushes.White;
        Status.Text = message;
    }

    private async Task RunAsync(Func<Task<bool>>? action)
    {
        if (_busy || action == null) return;
        var key = _track;
        _busy = true;
        bool accepted = false;
        try
        {
            accepted = await action().WaitAsync(TimeSpan.FromSeconds(4));
            if (accepted) await Task.Delay(180); // Allow the SMTC state to catch up.
        }
        catch (Exception) { /* The owning process can exit during a request. */ }
        finally
        {
            _busy = false;
            if (!accepted && key == _track) Notify(Loc.T("mini.rejected"));
            if (IsVisible) Refresh();
        }
    }

    private double Fraction(MouseEventArgs e) => Math.Clamp(e.GetPosition(Seek).X / Seek.ActualWidth, 0, 1);

    private void BeginSeek(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (_busy || _frame?.Seek == null || !Seek.CaptureMouse()) return;
        Seek.Focus();
        _drag = _frame;
        ShowTime(Fraction(e), _drag.Duration);
    }

    private void MoveSeek(object sender, MouseEventArgs e)
    {
        if (_drag != null) ShowTime(Fraction(e), _drag.Duration);
    }

    private async void EndSeek(object sender, MouseButtonEventArgs e)
    {
        if (_drag?.Seek is not { } seek) return;
        var target = Fraction(e);
        e.Handled = true;
        Seek.ReleaseMouseCapture();
        await RunAsync(() => seek(target));
    }

    private void CancelSeek(object sender, MouseEventArgs e) => _drag = null;

    private async void SeekKey(object sender, KeyEventArgs e)
    {
        if (_frame is not { Seek: { } seek } frame || e.Key is not (Key.Left or Key.Right)) return;
        e.Handled = true;
        var target = (frame.Position.TotalSeconds + (e.Key == Key.Left ? -5 : 5)) / frame.Duration.TotalSeconds;
        await RunAsync(() => seek(target));
    }

    private async void ToggleShuffle(object sender, RoutedEventArgs e) => await RunAsync(_frame?.ToggleShuffle);
    private async void CycleRepeat(object sender, RoutedEventArgs e) => await RunAsync(_frame?.CycleRepeat);
    private void SkipPrevious(object sender, RoutedEventArgs e) => _actions.OnPrevious();
    private void TogglePlay(object sender, RoutedEventArgs e) => _actions.OnPlayPause();
    private void SkipNext(object sender, RoutedEventArgs e) => _actions.OnNext();
    private void MinimizeWindow(object sender, RoutedEventArgs e) => _window.WindowState = WindowState.Minimized;
    private void CloseWindow(object sender, RoutedEventArgs e) => _window.Close();

    private void MoveWindow(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1 && e.LeftButton == MouseButtonState.Pressed) _window.DragMove();
    }

    private void SyncPin()
    {
        Pin.Foreground = _settings.WidePanelPinned ? _green : Muted;
        Hint(Pin, _settings.WidePanelPinned ? "mini.unpin" : "mini.pin");
    }

    private void TogglePin(object sender, RoutedEventArgs e)
    {
        _window.Topmost = _settings.WidePanelPinned = !_settings.WidePanelPinned;
        SyncPin();
        _settings.Save();
    }

    internal void SyncLyrics(bool visible)
    {
        Lyrics.Foreground = visible ? _green : Muted;
        Hint(Lyrics, visible ? "mini.hideOverlay" : "mini.showOverlay");
        Lyrics.ToolTip += "\n" + Loc.T("mini.lyricHint");
    }

    private void ToggleLyrics(object sender, RoutedEventArgs e) => _actions.SetOverlayVisible(!_actions.IsOverlayVisible());
    private void SearchLyrics(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        _actions.OpenSearch();
    }

    private void Adjust(double? delta)
    {
        _actions.AdjustOffset(delta);
        Notify(Loc.T("mini.offset.label", ("value", _actions.GetOffset().ToString("+0.0;-0.0;0"))));
    }

    private void ChangeOffset(object sender, MouseWheelEventArgs e)
    {
        e.Handled = true;
        Adjust(e.Delta > 0 ? 0.5 : -0.5);
    }

    private void OpenMenu(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = Options, Placement = PlacementMode.Bottom };
        void Add(string key, Action action, bool enabled = true)
        {
            var item = new MenuItem { Header = Loc.T(key), IsEnabled = enabled };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
        Add("mini.settings", _actions.OpenSettings);
        menu.Items.Add(new Separator());
        Add("mini.search", _actions.OpenSearch);
        Add("mini.openLyrics", _actions.OpenLyricsEditor, _actions.HasLyrics());
        Add("mini.wrong", _actions.MarkWrong, _actions.HasLyrics());
        if (_actions.ToggleInstrumental is { } toggle && _actions.InstrumentalState?.Invoke() is bool instrumental)
            Add(instrumental ? "mini.instrumental.undo" : "mini.instrumental", toggle);
        menu.Items.Add(new Separator());
        Add("tray.offset.slower", () => Adjust(-0.5));
        Add("tray.offset.faster", () => Adjust(0.5));
        Add("tray.offset.reset", () => Adjust(null));
        menu.Items.Add(new Separator());
        Add("mini.exit", _actions.Exit);
        menu.IsOpen = true;
    }
}
