using System.Runtime.CompilerServices;
using Musebase.Core.Search;
using Musebase.Engine;
using Musebase.Windows.Services;
using Xunit;

namespace Musebase.Core.Tests;

public class ChineseMatchTests
{
    private static readonly LyricsMatchPolicy Policy = new(OpenCcSimplifier.Convert);

    private static Lyrics Song(string title, string artist, string album = "", int duration = 180)
    {
        var lyrics = new Lyrics([new LyricsLine("test", 0)]);
        lyrics.IdTags[Lyrics.TagTitle] = title;
        lyrics.IdTags[Lyrics.TagArtist] = artist;
        lyrics.IdTags[Lyrics.TagAlbum] = album;
        if (duration > 0) lyrics.IdTags[Lyrics.TagLength] = duration.ToString();
        lyrics.Metadata.ServiceName = "LRCLIB";
        return lyrics;
    }

    [Theory]
    [InlineData("飛車 - 粵語版", "火车", "罗大佑", MatchIssue.Title)]
    [InlineData("新生代", "新生代", "Ghost (王琳凯)", MatchIssue.Artist)]
    [InlineData("新生代", "新生代", "王琳凯", MatchIssue.Artist)]
    [InlineData("隨緣 - 《太極張三豐》電影主題曲", "随缘 (国语版)", "胡伟立", MatchIssue.Artist)]
    [InlineData("船歌", "船歌 - 春龙现场演奏录音版", "罗大佑、春龙交响乐团", MatchIssue.Version)]
    [InlineData("飛車 - 粵語版", "飞车（国语版）", "罗大佑", MatchIssue.Version)]
    [InlineData("青春舞曲2000", "青春舞曲2000(粵語版)", "羅大佑", MatchIssue.Version)]
    [InlineData("戀曲1980", "恋曲1990", "罗大佑", MatchIssue.Title)]
    [InlineData("家(I)", "家(II)", "罗大佑", MatchIssue.Title)]
    [InlineData("童年", "童年(伴奏)", "罗大佑", MatchIssue.Version)]
    [InlineData("新生代", "新生代", "", MatchIssue.Uncertain)]
    [InlineData("隨緣 - 《太極張三豐》電影主題曲", "随缘 (国语版)", "罗大佑", MatchIssue.None)]
    [InlineData("皇后大道東", "皇后大道东", "蒋志光、罗大佑", MatchIssue.None)]
    [InlineData("妳的樣子", "你的样子", "罗大佑", MatchIssue.None)]
    [InlineData("飛車 - 粵語版", "飞车（广东话版）", "罗大佑", MatchIssue.None)]
    public void IdentityBeforeDurationAndBonuses(string expected, string title, string singer, MatchIssue issue)
    {
        var candidate = Song(title, singer);
        candidate.Lines[0].Attachments["tr"] = "译文";
        Assert.Equal(issue, Policy.Evaluate(candidate, expected, "羅大佑", 180, "").Issue);
    }

    [Fact]
    public void AliasesAreExplicitAndWorkInBothDirections()
    {
        var policy = new LyricsMatchPolicy(OpenCcSimplifier.Convert);
        policy.AddArtistAlias("David Tao", "陶喆");
        Assert.Equal(MatchIssue.None, policy.Evaluate(Song("流沙", "David Tao"), "流沙", "陶喆", null, "").Issue);
        Assert.Equal(MatchIssue.None, policy.Evaluate(Song("流沙", "陶喆"), "流沙", "David Tao", null, "").Issue);
        Assert.Equal(MatchIssue.Artist, policy.Evaluate(Song("流沙", "Other"), "流沙", "陶喆", 180, "").Issue);
        Assert.Equal(new SearchTerm("流沙", "陶喆"), policy.Alternate(new SearchTerm("流沙", "David Tao")));
        Assert.Null(policy.Alternate(new SearchTerm("かな", "東京")));
    }

    [Fact]
    public void KanjiArtistDoesNotForceChineseRulesOnRomanizedJapaneseReleases()
    {
        var japanese = Song("ドゥーマー", "東京真中");
        Assert.False(LyricsMatchPolicy.AppliesTo("Doomer", "東京真中", japanese));
        Assert.Equal(MatchIssue.None, Policy.Evaluate(japanese, "Doomer", "東京真中", 180, "").Issue);
        Assert.Equal(MatchIssue.Title, Policy.Evaluate(japanese, "飛車", "羅大佑", 180, "").Issue);
        Assert.True(LyricsMatchPolicy.AppliesTo("Demo", "羅大佑", Song("Demo", "羅大佑")));
    }

    [Fact]
    public void SameLengthDoesNotProveLanguageAndALiveVenueCanBeInTheAlbum()
    {
        Assert.Equal(MatchIssue.Version, Policy.Evaluate(Song("青春舞曲2000", "罗大佑", "原乡"),
            "青春舞曲2000(粵語版)", "羅大佑", 180, "皇后大道東").Issue);
        const string live = "追夢人 - 宜花東鹿現場錄音版";
        Assert.Equal(MatchIssue.None, Policy.Evaluate(Song("追梦人", "罗大佑", "二零二零八月宜花东鹿记"),
            live, "羅大佑", null, "").Issue);
        Assert.Equal(MatchIssue.None, Policy.Evaluate(Song(live, "罗大佑"), live, "羅大佑", null, "").Issue);
    }

    [Fact]
    public void VersionAndAlbumEvidence()
    {
        var concert = Song("船歌 - 春龙现场演奏录音版", "罗大佑、春龙交响乐团", "春龙交响夜2024");
        Assert.Equal(MatchIssue.None, Policy.Evaluate(concert, "船歌", "羅大佑", null, "春龍交響夜2024").Issue);
        var live = Song("穿过你的黑发的我的手", "罗大佑", "青春舞曲 罗大佑演唱会实况精华");
        Assert.Equal(MatchIssue.None, Policy.Evaluate(live, "穿過你的黑髮的我的手 - Live", "羅大佑", null, "").Issue);
        var album = Song("童年", "罗大佑", "之乎者也");
        var compilation = Song("童年", "罗大佑", "精选集");
        Assert.True(Policy.Evaluate(album, "童年", "羅大佑", 180, "之乎者也").Score >
                    Policy.Evaluate(compilation, "童年", "羅大佑", 180, "之乎者也").Score);
        Assert.Equal(MatchIssue.Duration, Policy.Evaluate(album, "童年", "羅大佑", 230, "").Issue);
        Assert.Equal(MatchIssue.Artist, Policy.Evaluate(Song("新生代", "Ghost (王琳凯)", duration: 0),
            "新生代", "羅大佑", null, "").Issue);
    }

    [Fact]
    public async Task RechecksOldCacheAndOnlyShowsAndCachesVerifiedCandidates()
    {
        using var cache = new LyricsCacheStore(":memory:");
        var track = new TrackInfo("飛車 - 粵語版", "羅大佑", "", null, "Spotify.exe");
        var wrong = Song("火车", "罗大佑");
        cache.Set(track.Title, track.Artist, wrong);
        var provider = new Provider(wrong, Song("飞车（粤语版）", "罗大佑"));
        using var engine = Make(track, cache, provider);
        var seen = new List<string>();
        engine.StatusChanged += _ =>
        {
            if (engine.CurrentLyrics is { } l) seen.Add(l.IdTags["ti"]);
        };
        engine.Start();
        await provider.Saved.Task.WaitAsync(TimeSpan.FromSeconds(4));
        Assert.NotEmpty(seen);
        Assert.All(seen, t => Assert.Equal("飞车（粤语版）", t));
        Assert.Contains(new SearchTerm("飞车", "罗大佑"), provider.Requests);
        Assert.Contains(new SearchTerm(track.Title, track.Artist), provider.Requests);
        Assert.Equal("飞车（粤语版）", cache.Get(track.Title, track.Artist)!.IdTags["ti"]);
    }

    [Fact]
    public async Task AllConflictingLeavesOldRowUntouchedAndHonorsFutureManualChoice()
    {
        var track = new TrackInfo("新生代", "羅大佑", "", null, "Spotify.exe");
        var wrong = Song("新生代", "Ghost (王琳凯)", duration: 0);
        using var cache = new LyricsCacheStore(":memory:");
        cache.Set(track.Title, track.Artist, wrong);
        var provider = new Provider(wrong);
        using var engine = Make(track, cache, provider);
        var remote = new Remote(wrong);
        engine.RemoteCache = remote;
        var missing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        engine.StatusChanged += s => { if (s.Kind == LyricsStatusKind.NotFound) missing.TrySetResult(); };
        engine.Start();
        await missing.Task.WaitAsync(TimeSpan.FromSeconds(4));
        Assert.Null(engine.CurrentLyrics);
        Assert.Equal("Ghost (王琳凯)", cache.Get(track.Title, track.Artist)!.IdTags["ar"]);
        await engine.UseLyricsAsync(Song("另一个名字", "自选歌手"));
        Assert.Equal(1, remote.Lookups);
        Assert.Empty(remote.Uploads);
        var next = new Provider(wrong);
        using var replay = Make(track, cache, next);
        replay.Start();
        Assert.Equal("自选歌手", replay.CurrentLyrics!.IdTags["ar"]);
        Assert.Equal("LRCLIB", replay.CurrentLyrics.Metadata.ServiceName);
        Assert.Empty(next.Requests);
    }

    [Fact]
    public async Task RechecksWhenSpotifyProvidesTheDurationLate()
    {
        var track = new TrackInfo("童年", "羅大佑", "", null, "Spotify.exe");
        var source = new Source(track);
        using var cache = new LyricsCacheStore(":memory:");
        cache.Set(track.Title, track.Artist, Song("童年", "罗大佑"));
        using var engine = new LyricsCoordinator(source, new Dispatcher(), new LyricsSearchService(new Provider()))
            { Cache = cache, MatchPolicy = Policy, TargetLanguage = "ZH" };
        var missing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        engine.StatusChanged += s => { if (s.Kind == LyricsStatusKind.NotFound) missing.TrySetResult(); };
        engine.Start();
        Assert.NotNull(engine.CurrentLyrics);
        source.Update(track with { Duration = TimeSpan.FromSeconds(245) });
        await missing.Task.WaitAsync(TimeSpan.FromSeconds(4));
        Assert.Null(engine.CurrentLyrics);
    }

    [Fact]
    public void ProtectsUserEditsEvenIfTheyDoNotMatch()
    {
        using var cache = new LyricsCacheStore(":memory:");
        var track = new TrackInfo("童年", "羅大佑", "", null, "Spotify.exe");
        var edited = Song("自定标题", "自定歌手");
        edited.Metadata.ServiceName = HttpRemoteLyricsCache.EditedServiceName;
        cache.Set(track.Title, track.Artist, edited);
        var provider = new Provider();
        using var engine = Make(track, cache, provider);
        engine.Start();
        Assert.Equal("自定标题", engine.CurrentLyrics!.IdTags["ti"]);
        Assert.Empty(provider.Requests);
    }

    private static LyricsCoordinator Make(TrackInfo track, LyricsCacheStore cache, Provider provider) =>
        new(new Source(track), new Dispatcher(), new LyricsSearchService(provider))
        {
            Cache = cache, MatchPolicy = Policy, TargetLanguage = "ZH",
            Log = message => { if (message.StartsWith("[cache]")) provider.Saved.TrySetResult(); }
        };

    private sealed class Provider(params Lyrics[] candidates) : ILyricsProvider
    {
        public readonly TaskCompletionSource Saved = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly List<SearchTerm> Requests = [];
        public string ServiceName => "LRCLIB";
        public async IAsyncEnumerable<Lyrics> GetLyricsAsync(LyricsSearchRequest request,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            Requests.Add(request.Term);
            await Task.Yield();
            foreach (var item in candidates)
            {
                ct.ThrowIfCancellationRequested();
                yield return item;
            }
        }
    }

    private sealed class Remote(Lyrics cached) : IRemoteLyricsCache
    {
        public int Lookups;
        public List<(string Title, string Artist)> Uploads { get; } = [];

        public Task<RemoteLyricsResult> GetAsync(string title, string artist, CancellationToken ct = default)
        {
            Interlocked.Increment(ref Lookups);
            return Task.FromResult(new RemoteLyricsResult(cached, false, 0, []));
        }

        public Task SetAsync(string title, string artist, Lyrics lyrics, CancellationToken ct = default)
        {
            lock (Uploads) Uploads.Add((title, artist));
            return Task.CompletedTask;
        }

        public Task<SongMeaningView?> GetMeaningAsync(string title, string artist, CancellationToken ct = default) =>
            Task.FromResult<SongMeaningView?>(null);

        public Task<MeaningRequestResult> RequestMeaningAsync(
            string title, string artist, bool force = false, CancellationToken ct = default) =>
            Task.FromResult(MeaningRequestResult.Of(MeaningRequestStatus.Unavailable));

        public Task<SongExtrasResult> GetExtrasAsync(string title, string artist, CancellationToken ct = default) =>
            Task.FromResult(SongExtrasResult.NotFound);

        public Task<SongExtras?> RefreshCoverAsync(string title, string artist, CancellationToken ct = default) =>
            Task.FromResult<SongExtras?>(null);

        public Task<SongExtras?> SetLovedAsync(string title, string artist, bool loved, CancellationToken ct = default) =>
            Task.FromResult<SongExtras?>(null);
    }

    private sealed class Source(TrackInfo track) : INowPlayingSource
    {
        public TrackInfo? CurrentTrack { get; private set; } = track;
        public void Update(TrackInfo value)
        {
            CurrentTrack = value;
            TrackChanged?.Invoke(value);
        }
        public bool IsPlaying => false;
        public event Action<TrackInfo?>? TrackChanged;
        public event Action<bool>? IsPlayingChanged { add { } remove { } }
        public TimeSpan? GetEstimatedPosition() => null;
        public PlaybackControls GetControls() => PlaybackControls.None;
        public Task<bool> TogglePlayPauseAsync() => Task.FromResult(false);
        public Task<bool> SkipNextAsync() => Task.FromResult(false);
        public Task<bool> SkipPreviousAsync() => Task.FromResult(false);
    }

    private sealed class Dispatcher : IEngineDispatcher, IEngineTimer
    {
        public void Post(Action action) => action();
        public IEngineTimer CreateTimer(TimeSpan period, Action tick) => this;
        public void Start() { }
        public void Stop() { }
    }
}
