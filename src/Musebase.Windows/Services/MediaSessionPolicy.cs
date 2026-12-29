namespace Musebase.Windows.Services;

// Decisions use the current session list. Windows' "current" session can lag behind it.
internal static class MediaSessionPolicy
{
    public static bool IsSpotify(string? id) =>
        string.Equals(id, "Spotify.exe", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(id, "Spotify", StringComparison.OrdinalIgnoreCase) ||
        (id?.StartsWith("SpotifyAB.SpotifyMusic_", StringComparison.OrdinalIgnoreCase) == true &&
         id.EndsWith("!Spotify", StringComparison.OrdinalIgnoreCase));

    public static bool Matches(string? id, string requested) =>
        string.Equals(id, requested, StringComparison.OrdinalIgnoreCase) || IsSpotify(id) && IsSpotify(requested);

    public static T? Choose<T>(IReadOnlyList<T> sessions, T? current, Func<T, string> id,
        Func<T, bool> eligible, Func<T, bool> playing) where T : class
    {
        T? spotify = null, first = null, firstPlaying = null, active = null;
        foreach (var session in sessions)
        {
            if (!eligible(session)) continue;
            if (IsSpotify(id(session)))
            {
                if (playing(session)) return session;
                spotify ??= session;
                continue;
            }
            first ??= session;
            if (firstPlaying is null && playing(session)) firstPlaying = session;
            if (current is not null && string.Equals(id(session), id(current), StringComparison.OrdinalIgnoreCase))
                active = session;
        }

        // Spotify keeps ownership even when paused, until its session disappears.
        if (spotify is not null) return spotify;
        if (active is not null && playing(active)) return active;
        return firstPlaying ?? active ?? first;
    }
}
