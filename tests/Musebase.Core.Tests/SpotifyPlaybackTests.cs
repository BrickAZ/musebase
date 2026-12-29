using Musebase.Windows.Services;
using Xunit;

namespace Musebase.Core.Tests;

public class SpotifyPlaybackTests
{
    private sealed record Player(string Id, bool Playing);
    private const string Store = "SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify";
    private static readonly Player Other = new("Player", true);
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch;
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    private static Player? Choose(Player[] sessions, Player? current, string? preferred = null) =>
        MediaSessionPolicy.Choose(sessions, current, p => p.Id,
            p => preferred is null || MediaSessionPolicy.Matches(p.Id, preferred), p => p.Playing);

    [Theory]
    [InlineData(Store, false)]
    [InlineData(Store, true)]
    [InlineData("Spotify.exe", false)]
    [InlineData("SPOTIFY.EXE", true)]
    public void SpotifyRetainsOwnershipUntilItsSessionDisappears(string id, bool playing)
    {
        var spotify = new Player(id, playing);
        Assert.Same(spotify, Choose([Other, spotify], Other));
        Assert.Same(spotify, Choose([Other, spotify], Other, "Spotify.exe"));
        Assert.Same(Other, Choose([Other, spotify], spotify, Other.Id));
        Assert.Same(Other, Choose([Other], spotify));
        Assert.Null(Choose([], spotify));
        Assert.Null(Choose([Other], spotify, "Spotify.exe"));
    }

    [Fact]
    public void PreferPlayingInstanceAndDoNotConfuseOtherAppsWithSpotify()
    {
        var paused = new Player(Store, false);
        var active = new Player("Spotify.exe", true);
        Assert.Same(active, Choose([paused, Other, active], Other));
        Assert.Same(Other, Choose([new("NotSpotify.exe", false), Other], Other));
        Assert.Same(Other, Choose([new("Another", true), Other], Other));
    }

    [Fact]
    public void PauseAndResumeWithoutNewTimelineDoesNotAdvanceThroughPause()
    {
        var clock = new PlaybackTimeline();
        clock.SetPlayback(true, 1, Start);
        Assert.Equal(S(13), clock.Estimate(S(10), Start, S(180), Start + S(3)));
        clock.SetPlayback(false, null, Start + S(4));
        Assert.Equal(S(14), clock.Estimate(S(10), Start, S(180), Start + S(34)));
        clock.SetPlayback(true, 1, Start + S(34));
        Assert.Equal(S(16), clock.Estimate(S(10), Start, S(180), Start + S(36)));
    }

    [Fact]
    public void PositionReportedDuringPauseIsAnchoredToResume()
    {
        var clock = new PlaybackTimeline();
        clock.SetPlayback(true, 1, Start);
        clock.Estimate(S(30), Start, S(180), Start);
        clock.SetPlayback(false, 0, Start + S(4));
        clock.SetPlayback(true, 1, Start + S(50));
        Assert.Equal(S(35), clock.Estimate(S(34), Start + S(4), S(180), Start + S(51)));
    }

    [Fact]
    public void SeekRateAndDurationAreRespected()
    {
        var clock = new PlaybackTimeline();
        clock.SetPlayback(true, 1.5, Start);
        Assert.Equal(S(13), clock.Estimate(S(10), Start, S(90), Start + S(2)));
        var seek = Start + S(2);
        Assert.Equal(S(12.5), clock.Estimate(S(12.5), seek, S(90), seek));
        Assert.Equal(S(90), clock.Estimate(S(12.5), seek, S(90), seek + S(100)));
    }

    [Fact]
    public void OldTimelineDoesNotCarryOverToNextTitle()
    {
        var clock = new PlaybackTimeline();
        clock.SetPlayback(true, 1, Start);
        Assert.Equal(S(130), clock.Estimate(S(100), Start, S(180), Start + S(30)));
        clock.ChangeTrack(Start + S(31));
        Assert.Equal(S(1), clock.Estimate(S(100), Start, S(180), Start + S(32)));
        Assert.Equal(S(5), clock.Estimate(S(5), Start + S(33), S(180), Start + S(33)));
    }
}
