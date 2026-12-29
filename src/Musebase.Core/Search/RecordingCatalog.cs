using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Musebase.Core.Search;

public sealed partial class LyricsMatchPolicy
{
    // Loaded once, before the first search. Song aliases never apply across artists.
    private readonly Dictionary<string, string> _artists = new();
    private readonly Dictionary<string, string> _otherArtist = new();
    private readonly Dictionary<(string Artist, string Title), string> _titles = new();
    private readonly Dictionary<(string Artist, string Title), string> _otherTitle = new();
    private readonly Dictionary<(string Title, string Artist, string Album), List<(string Id, double Seconds)>> _spotify = new();

    public void AddArtistAlias(string alias, string artist)
    {
        if (string.IsNullOrWhiteSpace(alias) || string.IsNullOrWhiteSpace(artist)) return;
        var key = Fold(Normalize(alias));
        var name = Fold(Normalize(artist));
        if (key.Length == 0 || name.Length == 0 || key == name) return;
        _artists[key] = name;
        _otherArtist[key] = artist;
        _otherArtist.TryAdd(name, alias);
    }

    private string ArtistKey(string name) => _artists.GetValueOrDefault(name, name);

    private string[] Artists(string value)
    {
        var cleaned = SearchTermCleaner.CleanArtist(value.EndsWith(" - Topic", StringComparison.OrdinalIgnoreCase)
            ? value[..^8] : value);
        if (_artists.TryGetValue(Fold(cleaned), out var known)) return [known];
        return cleaned.Split([',', '、', '/', '&', ';', '(', ')'], StringSplitOptions.RemoveEmptyEntries)
            .Select(Fold).Where(s => s.Length > 0).Select(ArtistKey).ToArray();
    }

    public void AddTitleAlias(string artist, string title, string alias)
    {
        if (string.IsNullOrWhiteSpace(artist) || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(alias)) return;
        var lead = Artists(Normalize(artist)).FirstOrDefault();
        var canonical = Fold(BaseTitle(Normalize(title)));
        var other = Fold(BaseTitle(Normalize(alias)));
        if (lead is null || canonical.Length == 0 || other.Length == 0 || canonical == other) return;
        _titles[(lead, other)] = canonical;
        _otherTitle[(lead, other)] = title;
        _otherTitle.TryAdd((lead, canonical), alias);
    }

    private string TitleKey(string artist, string title)
    {
        var key = Fold(BaseTitle(title));
        return _titles.GetValueOrDefault((artist, key), key);
    }

    public IEnumerable<SearchTerm> Variants(SearchTerm term)
    {
        if (term.Title is null || term.Artist is null) yield break;
        // An English alias must not displace the simplified Chinese query.
        if (!term.Title.Any(IsKanaOrHangul) && !term.Artist.Any(IsKanaOrHangul))
        {
            var title = BaseTitle(Normalize(term.Title));
            var artist = SearchTermCleaner.CleanArtist(Normalize(term.Artist));
            if (title.Length > 0 && (title != term.Title || artist != term.Artist))
                yield return new SearchTerm(title, artist);
        }
        if (Alternate(term) is { } other) yield return other;
    }

    public SearchTerm? Alternate(SearchTerm term)
    {
        if (term.Title is null || term.Artist is null) return null;
        var artist = SearchTermCleaner.CleanArtist(Normalize(term.Artist));
        var lead = Artists(artist).FirstOrDefault() ?? "";
        var title = BaseTitle(Normalize(term.Title));
        var otherTitle = _otherTitle.GetValueOrDefault((lead, Fold(title)), title);
        var otherArtist = _otherArtist.GetValueOrDefault(Fold(artist),
            term.Title.Any(IsKanaOrHangul) ? term.Artist : artist);
        if (otherTitle.Length == 0 || (otherTitle.Equals(term.Title, StringComparison.OrdinalIgnoreCase) &&
            otherArtist.Equals(term.Artist, StringComparison.OrdinalIgnoreCase))) return null;
        return new SearchTerm(otherTitle, otherArtist);
    }

    // Keep version suffixes and punctuation in recording identities, including for unseen tracks.
    private static string Identity(string value) =>
        string.Join(' ', value.Normalize(NormalizationForm.FormKC).ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private string Credits(string artist) => string.Join(";", Identity(artist)
        .Split([',', '、', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Select(s =>
        {
            var key = Fold(Normalize(s));
            return _otherArtist.ContainsKey(key) ? ArtistKey(key) : s;
        }));

    // A legacy or shared cache is keyed by title and artist only. Do not silently
    // attach an explicitly different release to the current recording.
    public bool CompatibleRelease(Lyrics lyrics, string album, double? seconds)
    {
        var other = lyrics.IdTags.GetValueOrDefault(Lyrics.TagAlbum);
        if (!string.IsNullOrWhiteSpace(album) && !string.IsNullOrWhiteSpace(other) &&
            !string.Equals(Normalize(album), Normalize(other), StringComparison.OrdinalIgnoreCase)) return false;
        return !(seconds is > 0 && lyrics.Length is > 0 and double length &&
            Math.Abs(length - seconds.Value) >= 10);
    }

    public void AddSpotifyTrack(string id, string title, string artist, string album, double seconds)
    {
        if (id is not { Length: 22 } || !id.All(char.IsAsciiLetterOrDigit) ||
            string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(artist) ||
            string.IsNullOrWhiteSpace(album) || !double.IsFinite(seconds) || seconds <= 0) return;
        var key = (Identity(title), Credits(artist), Identity(album));
        if (!_spotify.TryGetValue(key, out var tracks)) _spotify[key] = tracks = [];
        tracks.Add((id, seconds));
    }

    public string RecordingKey(string title, string artist, string album, double? seconds, bool spotify)
    {
        var names = (Identity(title), Credits(artist), Identity(album));
        if (spotify && seconds is > 0 && _spotify.TryGetValue(names, out var tracks))
        {
            // SMTC exposes metadata, not an ID. Never guess between two releases.
            var matches = tracks.Where(t => Math.Abs(t.Seconds - seconds.Value) <= 2)
                .Select(t => t.Id).Distinct().Take(2).ToArray();
            if (matches.Length == 1) return "v2:spotify:" + matches[0];
        }

        var length = seconds is > 0 ? Math.Round(seconds.Value).ToString(CultureInfo.InvariantCulture) : "?";
        // Legacy keys always contain '|'. Escaping also keeps colons in titles unambiguous.
        return "v2:recording:" + string.Join(":", new[] { names.Item1, names.Item2, names.Item3, length }
            .Select(Uri.EscapeDataString));
    }

    private sealed record SongAlias(string Artist, string Title, string Alias);
    private sealed record Aliases(Dictionary<string, string>? Artists, SongAlias[]? Songs);
    private sealed record SpotifyTrack(string Id, string Title, string Artist, string Album, double Seconds);

    public void LoadProfile(string directory, Action<string>? log = null)
    {
        T? Read<T>(string file) where T : class
        {
            var path = Path.Combine(directory, file);
            try
            {
                return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path)) : null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                log?.Invoke($"[match] {file}: {e.GetType().Name}");
                return null;
            }
        }

        var aliases = Read<Aliases>("RecordingAliases.json");
        foreach (var (alias, name) in aliases?.Artists ?? []) AddArtistAlias(alias, name);
        foreach (var (alias, name) in Read<Dictionary<string, string>>("ArtistAliases.json") ?? []) AddArtistAlias(alias, name);
        foreach (var row in aliases?.Songs ?? [])
            if (row is not null) AddTitleAlias(row.Artist, row.Title, row.Alias);
        foreach (var row in Read<SpotifyTrack[]>("SpotifyTracks.json") ?? [])
            if (row is not null) AddSpotifyTrack(row.Id, row.Title, row.Artist, row.Album, row.Seconds);
    }
}
