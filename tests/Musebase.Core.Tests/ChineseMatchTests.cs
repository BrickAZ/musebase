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

    [Theory]
    [InlineData("Never see me again", "Anakin", "Never see me again（Explicit）", "TheFloridaMan", MatchIssue.Artist)]
    [InlineData("First", "Anakin", "Second", "Anakin", MatchIssue.Title)]
    [InlineData("Dancin - Krono Remix", "Aaron Smith", "Dancin (remix：Krono)", "Aaron Smith", MatchIssue.None)]
    [InlineData("Em Oi Cu Vui", "Touliver", "EM ƠI CỨ VUI", "Touliver", MatchIssue.None)]
    [InlineData("Example - From Movie", "Artist", "Example", "Artist", MatchIssue.None)]
    [InlineData("Example", "Artist", "Example", "Artist", MatchIssue.None)]
    [InlineData("Golden Hour", "JVKE", "Golden Hour (Orchestral Version)", "JVKE", MatchIssue.Version)]
    [InlineData("Example", "Artist", "Example (DJ Remix)", "Artist", MatchIssue.Version)]
    [InlineData("Example (A Remix)", "Artist", "Example (B Remix)", "Artist", MatchIssue.Version)]
    [InlineData("Example", "Artist", "Example (Acoustic)", "Artist", MatchIssue.Version)]
    [InlineData("Example", "Artist", "Example - Live", "Artist", MatchIssue.Version)]
    [InlineData("Example - Live", "Artist", "Example", "Artist", MatchIssue.Version)]
    [InlineData("Example - Live at Hall A", "Artist", "Example (Live at Hall B)", "Artist", MatchIssue.Version)]
    [InlineData("Example - Live at Hall A", "Artist", "Example (Live at Hall A)", "Artist", MatchIssue.None)]
    [InlineData("Example", "Artist", "Example (Explicit)", "Artist", MatchIssue.None)]
    [InlineData("Mañana", "Música", "Mañana", "Música", MatchIssue.None)]
    [InlineData("星の歌", "アキ", "星の歌", "別人", MatchIssue.Artist)]
    [InlineData("오늘", "가수", "내일", "가수", MatchIssue.Title)]
    [InlineData("Same", "A, Guest", "Same", "B, Guest", MatchIssue.Artist)]
    public void AllLanguagesUseIdentityChecks(string title, string artist, string actual, string singer, MatchIssue issue)
    {
        Assert.Equal(issue, Policy.Evaluate(Song(actual, singer), title, artist, 180, "").Issue);
    }

    [Fact]
    public void SongAliasesAreBidirectionalButScopedToTheArtist()
    {
        var policy = new LyricsMatchPolicy(OpenCcSimplifier.Convert);
        policy.AddArtistAlias("kakizaki yuta", "柿崎ユウタ");
        policy.AddTitleAlias("柿崎ユウタ", "Lepido", "レピド");
        Assert.Equal(MatchIssue.None, policy.Evaluate(Song("レピド", "柿崎ユウタ"), "Lepido", "kakizaki yuta", null, "").Issue);
        Assert.Equal(MatchIssue.None, policy.Evaluate(Song("Lepido", "kakizaki yuta"), "レピド", "柿崎ユウタ", null, "").Issue);
        Assert.Equal(MatchIssue.Title, policy.Evaluate(Song("レピド", "Other"), "Lepido", "Other", null, "").Issue);
        Assert.Equal(MatchIssue.Artist, policy.Evaluate(Song("レピド", "Other"), "Lepido", "kakizaki yuta", null, "").Issue);
        Assert.Equal(MatchIssue.Duration, policy.Evaluate(Song("レピド", "柿崎ユウタ"), "Lepido", "kakizaki yuta", 600, "").Issue);
        Assert.Equal(new SearchTerm("レピド", "柿崎ユウタ"), policy.Alternate(new SearchTerm("Lepido", "kakizaki yuta")));
        Assert.Equal(new SearchTerm("Lepido", "kakizaki yuta"), policy.Alternate(new SearchTerm("レピド", "柿崎ユウタ")));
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
        Assert.Equal("飞车（粤语版）", cache.GetByKey(engine.RecordingKey(track))!.IdTags["ti"]);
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

    [Fact]
    public async Task AliasSearchRetainsSimplifiedQueryAndChecksTheOriginalRequest()
    {
        var policy = new LyricsMatchPolicy(OpenCcSimplifier.Convert);
        policy.AddArtistAlias("Luo Dayou", "罗大佑");
        var provider = new Provider(Song("火车", "罗大佑"));
        var service = new LyricsSearchService(provider) { MatchPolicy = policy };
        Assert.Null(await service.SearchBestAsync(LyricsSearchRequest.ByInfo("飛車", "羅大佑", 180)));
        Assert.Contains(new SearchTerm("飞车", "罗大佑"), provider.Requests);
        Assert.Contains(new SearchTerm("飞车", "Luo Dayou"), provider.Requests);
        Assert.Equal(provider.Requests.Count, provider.Requests.Distinct().Count());
    }

    [Fact]
    public async Task LegacyAndServerSelectionFromAnotherAlbumCannotOverrideNewRecording()
    {
        using var cache = new LyricsCacheStore(":memory:");
        var track = new TrackInfo("Song", "Artist", "B", TimeSpan.FromSeconds(180), "Spotify.exe");
        var old = Song("Song", "Artist", "A");
        old.Metadata.IsManualSelection = true;
        cache.Set(track.Title, track.Artist, old);
        var provider = new Provider(Song("Song", "Artist", "B"));
        using var engine = Make(track, cache, provider);
        engine.RemoteCache = new Remote(Song("Song", "Artist", "A"));
        engine.Start();
        await provider.Saved.Task.WaitAsync(TimeSpan.FromSeconds(4));
        Assert.Equal("B", engine.CurrentLyrics!.IdTags["al"]);
        Assert.Equal("A", cache.Get(track.Title, track.Artist)!.IdTags["al"]);
    }

    [Fact]
    public async Task ForeignLanguageCacheAndRemoteAreBothChecked()
    {
        var track = new TrackInfo("Never see me again", "Anakin", "Single", TimeSpan.FromSeconds(205), "Spotify.exe");
        var wrong = Song("Never see me again (Explicit)", "TheFloridaMan", duration: 601);
        var right = Song(track.Title, track.Artist, track.Album, duration: 205);
        using var cache = new LyricsCacheStore(":memory:");
        cache.Set(track.Title, track.Artist, wrong);
        var provider = new Provider(wrong, right);
        using var engine = Make(track, cache, provider);
        engine.RemoteCache = new Remote(wrong);
        var seen = new List<string>();
        engine.StatusChanged += _ => { if (engine.CurrentLyrics is { } l) seen.Add(l.IdTags["ar"]); };
        engine.Start();
        await provider.Saved.Task.WaitAsync(TimeSpan.FromSeconds(4));
        Assert.NotEmpty(seen);
        Assert.All(seen, artist => Assert.Equal("Anakin", artist));
        Assert.Equal("Anakin", cache.GetByKey(engine.RecordingKey(track))!.IdTags["ar"]);
        Assert.Equal("TheFloridaMan", cache.Get(track.Title, track.Artist)!.IdTags["ar"]);
    }

    [Fact]
    public void ScriptFoldingDoesNotCollapseSeparateSpotifyIds()
    {
        var policy = new LyricsMatchPolicy(OpenCcSimplifier.Convert);
        policy.AddSpotifyTrack("0123456789012345678901", "风吹丹顶鹤", "葛东琪", "第二街区", 304.313);
        policy.AddSpotifyTrack("0123456789012345678902", "風吹丹頂鶴", "葛東琪", "第二街區", 304.313);
        var a = policy.RecordingKey("风吹丹顶鹤", "葛东琪", "第二街区", 304, true);
        var b = policy.RecordingKey("風吹丹頂鶴", "葛東琪", "第二街區", 304, true);
        Assert.Equal("v2:spotify:0123456789012345678901", a);
        Assert.Equal("v2:spotify:0123456789012345678902", b);
    }

    [Fact]
    public void SpotifyRequiresUniqueExactReleaseMetadata()
    {
        var policy = new LyricsMatchPolicy(OpenCcSimplifier.Convert);
        const string first = "0123456789012345678901", second = "0123456789012345678902";
        policy.AddSpotifyTrack(first, "Golden Hour", "JVKE", "Studio", 209.259);
        policy.AddSpotifyTrack(second, "Golden Hour", "JVKE", "Alternate", 209.259);
        string Key(string album, double? seconds, bool spotify = true) =>
            policy.RecordingKey("golden hour", "JVKE", album, seconds, spotify);
        Assert.Equal("v2:spotify:" + first, Key("Studio", 209));
        Assert.Equal("v2:spotify:" + second, Key("Alternate", 209));
        Assert.DoesNotContain("spotify:", Key("", 209));
        Assert.DoesNotContain("spotify:", Key("Studio", null));
        Assert.DoesNotContain("spotify:", Key("Studio", 270));
        Assert.DoesNotContain("spotify:", Key("Studio", 209, false));
        Assert.NotEqual(Key("Live", 180), Key("Live", 240));
        Assert.NotEqual(Key("Live", 180), Key("Other", 180));
        policy.AddSpotifyTrack(second, "Golden Hour", "JVKE", "Studio", 209);
        Assert.DoesNotContain("spotify:", Key("Studio", 209));
    }

    [Fact]
    public async Task SelectionsEditsAndSuppressionAreIsolatedByRecording()
    {
        using var cache = new LyricsCacheStore(":memory:");
        var a = new TrackInfo("Song", "Artist", "A", TimeSpan.FromSeconds(180), "Spotify.exe");
        var b = a with { Album = "B" };
        var c = b with { Duration = TimeSpan.FromSeconds(290) };
        var source = new Source(a);
        using var engine = new LyricsCoordinator(source, new Dispatcher(), new LyricsSearchService(new Provider()))
            { Cache = cache, MatchPolicy = Policy, TargetLanguage = "ZH" };
        engine.Start();
        await engine.UseLyricsAsync(Song("Choice A", "Singer"));
        source.Update(b);
        Assert.Null(engine.CurrentLyrics);
        await engine.UseLyricsAsync(Song("Choice B", "Singer"));
        source.Update(c);
        Assert.Null(engine.CurrentLyrics);
        engine.SetCurrentInstrumental(true);
        source.Update(a);
        Assert.Equal("Choice A", engine.CurrentLyrics!.IdTags["ti"]);
        engine.SaveEditedLyrics(b, Song("Edit B", "Singer"));
        Assert.Equal("Choice A", engine.CurrentLyrics!.IdTags["ti"]);
        engine.MarkWrongLyrics();
        source.Update(b);
        Assert.Equal("Edit B", engine.CurrentLyrics!.IdTags["ti"]);
        source.Update(c);
        Assert.Equal(LyricsStatusKind.Instrumental, engine.CurrentStatus!.Kind);
        source.Update(a);
        Assert.Equal(LyricsStatusKind.HiddenByUser, engine.CurrentStatus!.Kind);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task IndependentSourceCanFixTextButNeverSuppliesTheClock(bool primaryFirst)
    {
        var track = new TrackInfo("测试歌", "测试歌手", "原版", TimeSpan.FromSeconds(180), "Spotify.exe");
        var primary = Lyrics.Parse("""
            [ti:测试歌]
            [ar:测试歌手]
            [al:原版]
            [length:180]
            [offset:175]
            [00:16.930] 象那座孤單的小橋
            [00:16.930][tr:en]A lonely bridge
            [00:16.930][tt]<0,0><910,3><2000,9>
            [00:33.030]就象清晨，飘来的云
            """)!;
        primary.Metadata.ServiceName = "LRCLIB";
        var other = Lyrics.Parse("""
            [ti:測試歌]
            [ar:測試歌手]
            [length:181]
            [00:15.800]像那座孤单的
            [00:17.900]小桥
            [00:31.990]就像清晨飄來的雲
            """)!;
        other.Metadata.ServiceName = "Kugou";
        var provider = primaryFirst ? new Provider(primary, other) : new Provider(other, primary);
        var expected = primary.ToString().Replace("象那", "像那").Replace("就象", "就像");
        using var cache = new LyricsCacheStore(":memory:");
        using var engine = Make(track, cache, provider);
        engine.Start();
        await provider.Saved.Task.WaitAsync(TimeSpan.FromSeconds(4));
        Assert.Equal(expected, engine.CurrentLyrics!.ToString());
        var saved = cache.GetByKey(engine.RecordingKey(track))!;
        Assert.Equal("LRCLIB", saved.Metadata.ServiceName);
        Assert.Equal(expected, saved.ToString());
        Assert.Equal(16.93, saved.Lines[0].Position, 3);
        Assert.Equal(33.03, saved.Lines[1].Position, 3);
        Assert.Equal(175, saved.Offset);
        Assert.Equal(3, other.Lines.Count);
    }

    [Fact]
    public async Task BadArtistVersionOrTimingCannotVote()
    {
        var track = new TrackInfo("测试歌", "歌手", "原版", TimeSpan.FromSeconds(180), "Spotify.exe");
        var primary = Song(track.Title, track.Artist, track.Album);
        primary.Lines[0].Content = "就象雨后的天空";
        var wrong = new[] { Song("测试歌", "别人"), Song("测试歌 - Live", "歌手"), Song("测试歌", "歌手", duration: 230) };
        foreach (var item in wrong)
        {
            item.Metadata.ServiceName = "NetEase";
            item.Lines[0].Content = "就像雨后的天空";
        }
        using var cache = new LyricsCacheStore(":memory:");
        var provider = new Provider([primary, .. wrong]);
        using var engine = Make(track, cache, provider);
        engine.Start();
        await provider.Saved.Task.WaitAsync(TimeSpan.FromSeconds(4));
        Assert.Equal("就象雨后的天空", engine.CurrentLyrics!.Lines[0].Content);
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
