using Musebase.Engine;
using Windows.Media;

namespace Musebase.Windows.Services;

// Commands belong to the exact session and recording that produced this frame.
// A drag started before a skip must never seek the new track or another app.
internal sealed record PanelPlayback(
    TrackInfo Track, TimeSpan Position, TimeSpan Duration,
    Func<double, Task<bool>>? Seek, bool? Shuffle, Func<Task<bool>>? ToggleShuffle,
    MediaPlaybackAutoRepeatMode? Repeat, Func<Task<bool>>? CycleRepeat);

public sealed partial class NowPlayingService
{
    internal PanelPlayback? ReadPanelPlayback()
    {
        try
        {
            lock (_lock)
            {
                if (_session is not { } session || !ReferenceEquals(session, _metadataSession) ||
                    IsAdvertisement || CurrentTrack is not { } track) return null;

                var info = session.GetPlaybackInfo();
                var controls = info.Controls;
                var timeline = session.GetTimelineProperties();
                var end = timeline.EndTime > TimeSpan.Zero ? timeline.EndTime : track.Duration ?? TimeSpan.Zero;
                var position = _timeline.Estimate(timeline.Position, timeline.LastUpdatedTime, end, DateTimeOffset.UtcNow);
                bool Current()
                {
                    lock (_lock) return ReferenceEquals(session, _session) && !IsAdvertisement && CurrentTrack == track;
                }

                async Task<bool> Seek(double fraction)
                {
                    if (!Current()) return false;
                    var live = session.GetTimelineProperties();
                    var ticks = PanelGeometry.SeekTicks(fraction, end, live.MinSeekTime, live.MaxSeekTime);
                    return ticks.HasValue && await session.TryChangePlaybackPositionAsync(ticks.Value);
                }

                async Task<bool> Shuffle() =>
                    Current() && session.GetPlaybackInfo().IsShuffleActive is bool active &&
                    await session.TryChangeShuffleActiveAsync(!active);

                async Task<bool> Repeat()
                {
                    if (!Current() || session.GetPlaybackInfo().AutoRepeatMode is not { } mode) return false;
                    var next = mode switch
                    {
                        MediaPlaybackAutoRepeatMode.None => MediaPlaybackAutoRepeatMode.List,
                        MediaPlaybackAutoRepeatMode.List => MediaPlaybackAutoRepeatMode.Track,
                        _ => MediaPlaybackAutoRepeatMode.None,
                    };
                    return await session.TryChangeAutoRepeatModeAsync(next);
                }

                return new PanelPlayback(track, position, end,
                    controls.IsPlaybackPositionEnabled && end > TimeSpan.Zero ? Seek : null,
                    info.IsShuffleActive, controls.IsShuffleEnabled && info.IsShuffleActive.HasValue ? Shuffle : null,
                    info.AutoRepeatMode, controls.IsRepeatEnabled && info.AutoRepeatMode.HasValue ? Repeat : null);
            }
        }
        catch (Exception) { return null; } // The player can close between two SMTC calls.
    }
}
