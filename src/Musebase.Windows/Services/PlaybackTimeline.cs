namespace Musebase.Windows.Services;

/// Tracks one SMTC timeline. A pause or speed change can arrive without a fresh position.
internal sealed class PlaybackTimeline
{
    private (TimeSpan Position, DateTimeOffset Updated)? _sample;
    private DateTimeOffset _anchor;
    private TimeSpan _position;
    private double _rate;
    private DateTimeOffset? _resumedAt;
    private bool _wasPaused;

    public void SetPlayback(bool playing, double? speed, DateTimeOffset now)
    {
        double rate = playing ? (speed is > 0 and <= 16 ? speed.Value : 1) : 0;
        if (playing && _wasPaused) _resumedAt = now;
        _wasPaused = !playing;
        if (_rate == rate) return;
        if (_sample is not null) _position = Advance(now);
        _anchor = now;
        _rate = rate;
    }

    public void ChangeTrack(DateTimeOffset now)
    {
        // Metadata can precede the new timeline. Do not start a new song at the
        // previous song's last position. Keep a recently reset timeline intact.
        if (_sample is not { } old) return;
        if (old.Position < TimeSpan.FromSeconds(2) && now - old.Updated < TimeSpan.FromSeconds(2)) return;
        _anchor = now;
        _position = TimeSpan.Zero;
    }

    public TimeSpan Estimate(TimeSpan position, DateTimeOffset updated, TimeSpan end, DateTimeOffset now)
    {
        if (_sample != (position, updated))
        {
            _sample = (position, updated);
            _position = position;
            _anchor = updated <= now && now - updated < TimeSpan.FromMinutes(30) ? updated : now;
            // A sample recorded while paused may first be observed after resuming.
            if (_resumedAt is { } resume && _anchor < resume) _anchor = resume;
        }

        var estimate = Advance(now);
        if (estimate < TimeSpan.Zero) return TimeSpan.Zero;
        return end > TimeSpan.Zero && estimate > end ? end : estimate;
    }

    private TimeSpan Advance(DateTimeOffset now) =>
        _rate == 0 || now <= _anchor ? _position : _position + (now - _anchor) * _rate;
}
