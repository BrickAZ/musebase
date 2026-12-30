using System.Threading;
using Windows.Media.Control;
using Musebase.Engine;

using SessionManager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;

namespace Musebase.Windows.Services;

/// <summary>
/// SMTC(GlobalSystemMediaTransportControls) 래퍼 — <see cref="INowPlayingSource"/>의 Windows 구현.
/// 트랙/재생상태 변경 이벤트와 보간된 재생 위치를 제공한다.
/// 이벤트는 임의 스레드에서 발생하므로 구독자가 UI 마샬링을 책임진다.
/// (TrackInfo/PlaybackControls 계약은 Musebase.Engine에 있다)
/// </summary>
public sealed partial class NowPlayingService : INowPlayingSource, IDisposable
{
    private SessionManager? _manager;
    private Session? _session;
    private readonly object _lock = new();
    private Timer? _pollTimer;
    private Session? _metadataSession;
    private long _metadataVersion;
    private long _lastMetadataRead;
    private bool _metadataPending;
    private bool _polling;

    // 재생 소스 선택: "auto" = 자동 감지, 그 외 = 특정 SourceAppUserModelId로 고정.
    private string _sourceMode = "auto";
    // 자동 모드에서 브라우저(Firefox/Chrome 등)를 음악 소스로 포함할지. 기본 제외.
    private bool _includeBrowsers;

    /// <summary>SourceAppUserModelId에 포함되면 브라우저로 간주할 토큰(소문자).</summary>
    private static readonly string[] BrowserTokens =
    {
        "firefox", "mozilla", "chrome", "chromium", "msedge", "microsoftedge",
        "opera", "brave", "vivaldi", "iexplore", "internetexplorer", "waterfox", "librewolf",
    };

    /// <summary>
    /// 영상·팟캐스트로 간주해 자동 모드에서 제외할 토큰(소문자). 브라우저와 같은 이유 —
    /// 영상·팟캐스트에 엉뚱한 곡의 가사가 뜨는 것을 막는다(Android의 VideoAppTokens와 대칭).
    /// </summary>
    private static readonly string[] NonMusicTokens =
    {
        "youtube", "netflix", "disneyplus", "primevideo", "twitch", "vlc", "potplayer",
        "kmplayer", "gomplayer", "mpc-hc", "kodi", "plex", "wavve", "tving", "coupangplay",
        "openai.codex_", "nvidia broadcast",
        "podcast", "pocketcasts", "overcast", "castbox", "audible", "spreaker", "stitcher",
    };

    /// <summary>
    /// 선호 음악 앱(SourceAppUserModelId). 하나라도 지정되면 자동 모드에서 이 앱들만 후보가 된다.
    /// 비어 있으면(기본) 종전대로 브라우저·영상 앱 제외 규칙만 적용한다.
    /// </summary>
    private string[] _preferredSources = Array.Empty<string>();

    /// <summary>자동 소스 감지 모드 여부.</summary>
    private bool IsAuto => string.Equals(_sourceMode, "auto", StringComparison.OrdinalIgnoreCase);

    private static bool IsBrowserSource(string? appId)
    {
        if (string.IsNullOrEmpty(appId)) return false;
        foreach (var token in BrowserTokens)
            if (appId.Contains(token, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>영상·팟캐스트 앱인지(YouTube Music은 음악이므로 예외).</summary>
    private static bool IsNonMusicSource(string? appId)
    {
        if (string.IsNullOrEmpty(appId)) return false;
        if (appId!.Contains("youtubemusic", StringComparison.OrdinalIgnoreCase)
            || appId.Contains("youtube music", StringComparison.OrdinalIgnoreCase)) return false;
        foreach (var token in NonMusicTokens)
            if (appId.Contains(token, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private PlaybackTimeline _timeline = new();

    public TrackInfo? CurrentTrack { get; private set; }

    /// <summary>
    /// 지금 재생 중인 것이 광고(Spotify 광고 → 필러 MP3 재생 구간)인지. 이때 <see cref="CurrentTrack"/>은 null이다.
    /// </summary>
    public bool IsAdvertisement { get; private set; }

    /// <summary>광고 직전까지 재생하던 곡. 광고 중 미니창이 이 곡을 계속 보여 준다.</summary>
    public TrackInfo? LastTrack { get; private set; }

    public bool IsPlaying { get; private set; }

    public event Action<TrackInfo?>? TrackChanged;
    public event Action<bool>? IsPlayingChanged;
    public event Action<bool>? AdvertisementChanged;

    public static async Task<NowPlayingService> CreateAsync()
    {
        var service = new NowPlayingService();
        service._manager = await SessionManager.RequestAsync();
        service._manager.CurrentSessionChanged += (_, _) => service.SelectBestSession();
        service._manager.SessionsChanged += (_, _) => { service.LogSessions(); service.SelectBestSession(rebind: true); };
        service.LogSessions();
        service.SelectBestSession();

        // SMTC의 PlaybackInfoChanged 이벤트가 앱(예: Spotify)에 따라 지연되어
        // 정지 후에도 가사가 남는 문제 방지 — 재생 상태를 주기적으로 폴링해 즉시 반영.
        // 아울러 매 폴링마다 최적 세션을 재선택한다: Windows 10에서 Spotify가
        // "현재 세션"으로 잡히지 않아(다른 앱이 current) 인식이 안 되던 문제를 해결.
        service._pollTimer = new Timer(
            _ => service.Poll(), null,
            TimeSpan.FromMilliseconds(250), TimeSpan.FromMilliseconds(250));
        return service;
    }

    /// <summary>
    /// 부착할 SMTC 세션을 재선택한다. GetCurrentSession()만 믿지 않고 전체 세션을
    /// 열거해 '재생 중'인 세션을 우선한다(Win10에서 Spotify가 current로 안 잡히는 문제 대응).
    /// 선택이 바뀔 때만 재구독한다.
    /// </summary>
    private void SelectBestSession(bool rebind = false)
    {
        string? pickedId;
        lock (_lock)
        {
            var manager = _manager;
            if (manager is null) return;

            var best = PickBestSession(manager);
            if (ReferenceEquals(best, _session) || (!rebind && SameSession(best, _session))) return;

            if (_session is not null)
            {
                _session.MediaPropertiesChanged -= OnMediaPropertiesChanged;
                _session.PlaybackInfoChanged -= OnPlaybackInfoChanged;
            }
            _metadataVersion++;
            if (!SameSession(best, _session)) _timeline = new PlaybackTimeline();
            _session = best;
            if (_session is not null)
            {
                _session.MediaPropertiesChanged += OnMediaPropertiesChanged;
                _session.PlaybackInfoChanged += OnPlaybackInfoChanged;
            }
            pickedId = best?.SourceAppUserModelId;
        }

        Log.Write($"[smtc] 선택: {pickedId ?? "(없음)"} (모드={_sourceMode}, 브라우저포함={_includeBrowsers})");
        _ = RefreshTrackAsync();
        RefreshPlayback();
    }

    /// <summary>
    /// 부착할 세션을 결정한다.
    /// - 특정 소스로 고정된 경우: 그 SourceAppUserModelId 세션만 사용(없으면 표시 안 함).
    /// - 자동: 일시 정지된 Spotify도 우선하며 종료하면 다른 세션으로 전환한다.
    ///   단, 브라우저 세션은 (옵션이 꺼져 있으면) 후보에서 제외한다 —
    ///   Firefox의 YouTube 영상 등을 음악으로 오인식하지 않도록.
    /// </summary>
    private Session? PickBestSession(SessionManager manager)
    {
        IReadOnlyList<Session> sessions;
        try { sessions = manager.GetSessions(); }
        catch { return _session; }

        // 특정 플레이어로 고정
        if (!IsAuto)
        {
            foreach (var s in sessions)
                if (MediaSessionPolicy.Matches(s.SourceAppUserModelId, _sourceMode) && !IsClosed(s))
                    return s;
            return null; // 지정 플레이어가 실행 중이 아니면 표시하지 않음
        }

        // 선호 앱을 지정했으면 그 앱들만, 아니면 브라우저·영상/팟캐스트 앱 제외.
        bool Eligible(Session s)
        {
            var id = s.SourceAppUserModelId;
            if (MediaSessionPolicy.IsSpotify(id) && IsClosed(s)) return false;
            if (_preferredSources.Length > 0)
            {
                foreach (var preferred in _preferredSources)
                    if (MediaSessionPolicy.Matches(id, preferred)) return true;
                return false;
            }
            if (!_includeBrowsers && IsBrowserSource(id)) return false;
            return _includeBrowsers || !IsNonMusicSource(id);
        }

        Session? current = null;
        try { current = manager.GetCurrentSession(); } catch { /* 레이스 */ }
        return MediaSessionPolicy.Choose(sessions, current, s => s.SourceAppUserModelId, Eligible, IsSessionPlaying);
    }

    private void Poll()
    {
        lock (_lock)
        {
            if (_polling || _manager is null) return;
            _polling = true;
        }
        try
        {
            SelectBestSession();
            RefreshPlayback();
            // Recover from missed MediaPropertiesChanged events without reading metadata every tick.
            lock (_lock)
                if (_session is null || Environment.TickCount64 - _lastMetadataRead < (_metadataPending ? 10_000 : 2_000)) return;
            _ = RefreshTrackAsync();
        }
        catch (Exception e)
        {
            Log.Write($"[smtc] Poll failed: {e.GetType().Name}");
        }
        finally { lock (_lock) _polling = false; }
    }

    /// <summary>SMTC 세션 목록을 로그에 남긴다(Win10 Spotify 미인식 등 진단용).</summary>
    private void LogSessions()
    {
        var manager = _manager;
        if (manager is null) return;
        try
        {
            var items = manager.GetSessions()
                .Select(s => $"{s.SourceAppUserModelId}[{SafeStatus(s)}]");
            Musebase.Windows.Log.Write($"[smtc] 세션 목록: {string.Join(", ", items)}");
        }
        catch (Exception e)
        {
            Musebase.Windows.Log.Write($"[smtc] 세션 목록 조회 실패: {e.Message}");
        }
    }

    private static string SafeStatus(Session s)
    {
        try { return s.GetPlaybackInfo().PlaybackStatus.ToString(); }
        catch { return "?"; }
    }

    // ---- 소스 선택 / 재생 컨트롤 (외부 API) ----

    /// <summary>현재 소스 모드("auto" 또는 특정 SourceAppUserModelId).</summary>
    public string SourceMode { get { lock (_lock) return _sourceMode; } }

    /// <summary>자동 모드에서 브라우저를 포함하는지.</summary>
    public bool IncludeBrowsers { get { lock (_lock) return _includeBrowsers; } }

    /// <summary>재생 소스 선택을 변경하고 즉시 세션을 재선택한다.</summary>
    public void SetSource(string? mode, bool includeBrowsers, IEnumerable<string>? preferredSources = null)
    {
        lock (_lock)
        {
            _sourceMode = string.IsNullOrWhiteSpace(mode) ? "auto" : mode;
            _includeBrowsers = includeBrowsers;
            _preferredSources = preferredSources?
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .ToArray() ?? Array.Empty<string>();
        }
        SelectBestSession();
        RefreshPlayback();
    }

    /// <summary>현재 열려 있는 SMTC 세션들의 SourceAppUserModelId 목록(소스 선택 UI용).</summary>
    public IReadOnlyList<string> GetAvailableSources()
    {
        var manager = _manager;
        if (manager is null) return Array.Empty<string>();
        try
        {
            return manager.GetSessions()
                .Select(s => s.SourceAppUserModelId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    /// <summary>지정 소스가 브라우저인지(자동 모드 판단용 UI 힌트).</summary>
    public static bool IsBrowser(string? appId) => IsBrowserSource(appId);

    /// <summary>현재 세션의 컨트롤 가용 여부.</summary>
    public PlaybackControls GetControls()
    {
        Session? session;
        lock (_lock) session = _session;
        if (session is null) return PlaybackControls.None;
        try
        {
            var c = session.GetPlaybackInfo().Controls;
            return new PlaybackControls(
                c.IsPreviousEnabled,
                c.IsPlayEnabled || c.IsPauseEnabled || c.IsPlayPauseToggleEnabled,
                c.IsNextEnabled);
        }
        catch
        {
            return PlaybackControls.None;
        }
    }

    /// <summary>재생/일시정지 토글.</summary>
    public async Task<bool> TogglePlayPauseAsync()
    {
        Session? session;
        lock (_lock) session = _session;
        if (session is null) return false;
        try { return await session.TryTogglePlayPauseAsync(); }
        catch { return false; }
    }

    /// <summary>다음 곡.</summary>
    public async Task<bool> SkipNextAsync()
    {
        Session? session;
        lock (_lock) session = _session;
        if (session is null) return false;
        try { return await session.TrySkipNextAsync(); }
        catch { return false; }
    }

    /// <summary>이전 곡.</summary>
    public async Task<bool> SkipPreviousAsync()
    {
        Session? session;
        lock (_lock) session = _session;
        if (session is null) return false;
        try { return await session.TrySkipPreviousAsync(); }
        catch { return false; }
    }

    private static bool IsClosed(Session session)
    {
        try { return session.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed; }
        catch { return false; }
    }

    private static bool IsSessionPlaying(Session session)
    {
        try
        {
            return session.GetPlaybackInfo().PlaybackStatus
                == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        }
        catch
        {
            return false;
        }
    }

    private static bool SameSession(Session? a, Session? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        return string.Equals(a.SourceAppUserModelId, b.SourceAppUserModelId, StringComparison.OrdinalIgnoreCase);
    }

    private void OnMediaPropertiesChanged(Session sender, MediaPropertiesChangedEventArgs args) =>
        _ = RefreshTrackAsync();

    private void OnPlaybackInfoChanged(Session sender, PlaybackInfoChangedEventArgs args) =>
        RefreshPlayback();

    /// <summary>
    /// 지금 재생 중인 곡의 앨범 표지를 <b>재생 앱이 준 그대로</b> 가져온다.
    ///
    /// Spotify·Apple Music 등은 SMTC에 표지를 함께 실어 보낸다. 외부 검색(iTunes·Deezer)보다
    /// 이게 나은 이유는 분명하다 — 네트워크도 키도 필요 없고, <b>검색으로 다른 앨범을 집을 일이
    /// 없다</b>(리마스터·싱글 버전 구분, 한국 인디처럼 iTunes에 아예 없는 곡까지 맞는다).
    /// 표지를 안 주는 앱도 있으니 못 받으면 null이고, 그때 서버 쪽 커버로 물러난다.
    /// </summary>
    public async Task<byte[]?> GetThumbnailAsync()
    {
        Session? session;
        lock (_lock) session = _session;
        if (session is null) return null;

        try
        {
            var props = await session.TryGetMediaPropertiesAsync();
            var (artist, album) = ArtistAlbum(session, props.Artist, props.AlbumTitle);
            bool StillCurrent()
            {
                lock (_lock)
                    return ReferenceEquals(session, _session) && CurrentTrack is { } track &&
                        track.Title == props.Title && track.Artist == artist && track.Album == album;
            }
            if (!StillCurrent()) return null;
            if (props.Thumbnail is not { } reference) return null;

            using var stream = await reference.OpenReadAsync();
            if (stream.Size is 0 or > 8 * 1024 * 1024) return null; // 비정상 크기는 건너뛴다

            var bytes = new byte[stream.Size];
            using var reader = new global::Windows.Storage.Streams.DataReader(stream);
            await reader.LoadAsync((uint)stream.Size);
            reader.ReadBytes(bytes);
            return StillCurrent() ? bytes : null;
        }
        catch (Exception)
        {
            return null; // 세션이 사라지는 레이스 등 — 표지 없음으로 처리
        }
    }

    /// <summary>
    /// 애플 뮤직 등은 SMTC 아티스트 칸에 "아티스트 — 앨범"을 한 문자열로 넣는다. 가사 검색이 맞으려면
    /// 아티스트만 남겨야 하므로 구분 기호 뒤를 떼고, 앨범이 비어 있으면 그 자리를 앨범으로 쓴다.
    /// </summary>
    private static (string Artist, string Album) ArtistAlbum(Session session, string? artist, string? album) =>
        MediaSessionPolicy.IsSpotify(session.SourceAppUserModelId)
            ? (artist ?? "", album ?? "")
            : NormalizeArtistAlbum(artist, album);

    private static (string Artist, string Album) NormalizeArtistAlbum(string? artist, string? album)
    {
        artist ??= "";
        album ??= "";

        foreach (var separator in new[] { " — ", " – " })
        {
            var index = artist.IndexOf(separator, StringComparison.Ordinal);
            if (index <= 0) continue;

            var head = artist[..index].Trim();
            var tail = artist[(index + separator.Length)..].Trim();
            return (head, album.Length == 0 ? tail : album);
        }

        return (artist, album);
    }

    private async Task RefreshTrackAsync()
    {
        Session? session;
        long version;
        lock (_lock)
        {
            session = _session;
            version = ++_metadataVersion;
            _lastMetadataRead = Environment.TickCount64;
            _metadataPending = true;
        }

        TrackInfo? track = null;
        var isAd = false;
        if (session is not null)
        {
            try
            {
                var props = await session.TryGetMediaPropertiesAsync();
                TimeSpan? duration = null;
                try
                {
                    var end = session.GetTimelineProperties().EndTime;
                    if (end > TimeSpan.Zero) duration = end;
                }
                catch { /* Metadata can arrive before the first timeline sample. */ }
                var (artist, album) = ArtistAlbum(session, props.Artist, props.AlbumTitle);

                // 광고 구간은 곡이 아니다 — 트랙을 만들지 않아 가사 검색·서버 조회가 아예 돌지 않는다.
                // SMTC에는 광고 플래그·mediaId가 없으므로 실측 검증된 신호 ③(아티스트=Spotify +
                // 앨범 비어 있음)만 본다. 판정 규칙은 Android와 같은 코드(Engine의 AdSignals)다.
                // 제목이 빈 순간(곡 전환)은 광고로 보지 않는다.
                if (!string.IsNullOrEmpty(props.Title))
                {
                    if (AdSignals.LooksLikeAd(artist, album)) isAd = true;
                    else track = new TrackInfo(props.Title, artist, album, duration, session.SourceAppUserModelId);
                }
            }
            catch
            {
                // Do not turn a transient metadata read failure into a track change.
                lock (_lock)
                {
                    if (version != _metadataVersion) return;
                    _metadataPending = false;
                    if (ReferenceEquals(_metadataSession, session)) return;
                }
            }
        }

        bool adChanged, trackChanged;
        lock (_lock)
        {
            // Old requests may finish after a skip or after another app takes over.
            if (version != _metadataVersion || !ReferenceEquals(session, _session)) return;
            _metadataPending = false;
            _metadataSession = session;
            adChanged = isAd != IsAdvertisement;
            trackChanged = !Equals(track, CurrentTrack);
            if (track is not null && LastTrack is { } previous && track.SourceAppId == previous.SourceAppId &&
                (track.Title != previous.Title || (track.Artist != previous.Artist &&
                 track.Artist.Length != 0 && previous.Artist.Length != 0)))
                _timeline.ChangeTrack(DateTimeOffset.UtcNow);
            if (track is not null) LastTrack = track;
            if (session is null) LastTrack = null;
            IsAdvertisement = isAd;
            CurrentTrack = track;
        }
        if (adChanged) AdvertisementChanged?.Invoke(isAd);
        if (trackChanged) TrackChanged?.Invoke(track);
    }

    private void RefreshPlayback()
    {
        bool playing;
        lock (_lock)
        {
            try
            {
                var info = _session?.GetPlaybackInfo();
                playing = info?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                _timeline.SetPlayback(playing, info?.PlaybackRate, DateTimeOffset.UtcNow);
            }
            catch { return; } // A single missed sample is not a pause.
            if (playing == IsPlaying) return;
            IsPlaying = playing;
        }
        IsPlayingChanged?.Invoke(playing);
    }

    public TimeSpan? GetEstimatedPosition()
    {
        Session? session;
        lock (_lock) session = _session;
        if (session is null) return null;
        try
        {
            var timeline = session.GetTimelineProperties();
            lock (_lock)
            {
                if (!ReferenceEquals(session, _session)) return null;
                return _timeline.Estimate(timeline.Position, timeline.LastUpdatedTime,
                    timeline.EndTime, DateTimeOffset.UtcNow);
            }
        }
        catch { return null; }
    }

    public void Dispose()
    {
        _pollTimer?.Dispose();
        _pollTimer = null;
        lock (_lock)
        {
            _manager = null;
            _metadataSession = null;
            _metadataVersion++;
            if (_session is not null)
            {
                _session.MediaPropertiesChanged -= OnMediaPropertiesChanged;
                _session.PlaybackInfoChanged -= OnPlaybackInfoChanged;
                _session = null;
            }
        }
    }
}
