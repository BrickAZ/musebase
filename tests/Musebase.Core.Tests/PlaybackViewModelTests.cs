using Musebase.Core;
using Musebase.Engine;
using Xunit;

namespace Musebase.Core.Tests;

/// <summary>소스 → 코디네이터 → 표시 상태 → VM(INotifyPropertyChanged) 종단 배선.</summary>
public class PlaybackViewModelTests
{
    private sealed class FakeSource : INowPlayingSource
    {
        public TrackInfo? CurrentTrack { get; set; }
        public bool IsPlaying { get; set; }
#pragma warning disable CS0067 // 인터페이스 구현상 필요하지만 이 테스트 페이크에서는 발화하지 않는다
        public event Action<TrackInfo?>? TrackChanged;
#pragma warning restore CS0067
        public event Action<bool>? IsPlayingChanged;
        public TimeSpan? GetEstimatedPosition() => TimeSpan.Zero;
        public PlaybackControls GetControls() => new(true, true, true);
        public Task<bool> TogglePlayPauseAsync() => Task.FromResult(true);
        public Task<bool> SkipNextAsync() => Task.FromResult(true);
        public Task<bool> SkipPreviousAsync() => Task.FromResult(true);

        public void RaisePlaying(bool playing) { IsPlaying = playing; IsPlayingChanged?.Invoke(playing); }
    }

    // Post/타이머를 즉시(인라인) 실행 — 테스트 동기화용
    private sealed class InlineDispatcher : IEngineDispatcher
    {
        public void Post(Action action) => action();
        public Action Tick { get; private set; } = null!;
        public IEngineTimer CreateTimer(TimeSpan interval, Action tick)
        {
            Tick = tick;
            return new NoopTimer();
        }
        private sealed class NoopTimer : IEngineTimer { public void Start() { } public void Stop() { } }
    }

    [Theory]
    [InlineData("ZH", true, null, "tr:zh-hans", "简体测试", "简体测试")]
    [InlineData("ZH", true, null, "tr:zh-hant", "繁體測試", "繁體測試")]
    [InlineData("zh-Hans", true, null, "tr:zh-tw", "測試", "測試")]
    [InlineData("ZH", true, "来源译文", "tr:zh", "备用译文", "来源译文")]
    [InlineData("ZH", true, "テスト", "tr:zh-cn", "中文测试", "中文测试")]
    [InlineData("ZH", true, "テスト", "tr:ko", "테스트", null)]
    [InlineData("KO", true, "来源译文", "tr:zh", "中文测试", null)]
    [InlineData("KO", false, "来源译文", "tr:zh", "中文测试", "来源译文")]
    [InlineData("KO", false, "来源译文", "tr:ko", "테스트", "테스트")]
    public async Task CandidateTranslation_MatchesPlaybackAfterManualSelection(
        string target, bool onlyTarget, string? provider, string tag, string value, string? expected)
    {
        var dispatcher = new InlineDispatcher();
        using var coordinator = new LyricsCoordinator(new FakeSource(), dispatcher)
        {
            TargetLanguage = target,
            ShowOnlyTargetTranslation = onlyTarget,
        };
        var line = new LyricsLine("Sample", 0);
        line.Attachments["tr"] = provider;
        line.Attachments[tag] = value;
        var candidate = new Lyrics([line]);

        var preview = coordinator.ResolveDisplayTranslation(line.Attachments);
        Assert.Equal(expected, preview);
        Assert.Null(coordinator.CurrentLyrics);

        await coordinator.UseLyricsAsync(candidate);
        dispatcher.Tick();
        Assert.Equal(line.Content, coordinator.CurrentState.LineContent);
        Assert.Equal(preview, coordinator.CurrentState.LineTranslation);
    }

    [Fact]
    public void ViewModel_ReflectsState_AndRaisesPropertyChanged_OnPlayingChange()
    {
        var source = new FakeSource { CurrentTrack = new TrackInfo("Title", "Artist", "", null, "app"), IsPlaying = false };
        using var coordinator = new LyricsCoordinator(source, new InlineDispatcher());
        using var vm = new PlaybackViewModel(coordinator);

        var raised = 0;
        vm.PropertyChanged += (_, _) => raised++;

        source.RaisePlaying(true);

        Assert.True(vm.State.IsPlaying);
        Assert.Equal("Title", vm.State.TrackTitle);
        Assert.True(vm.State.CanNext); // FakeSource.GetControls()
        Assert.True(raised > 0);
    }
}
