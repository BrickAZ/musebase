using System.Text;
using System.Text.RegularExpressions;

namespace Musebase.Core.Search;

public enum MatchIssue { None, Title, Artist, Version, Duration, Uncertain }
public readonly record struct LyricsMatch(double Score, MatchIssue Issue = MatchIssue.None, bool Normalized = false);

/// <summary>Opt-in matching for Chinese releases. The original playback metadata, not
/// a shortened provider query, is the authority for auto-selection.</summary>
public sealed partial class LyricsMatchPolicy(Func<string, string> simplify)
{
    private readonly Dictionary<string, string> _aliases = new(StringComparer.Ordinal);

    public void AddArtistAlias(string alias, string artist)
    {
        var key = Fold(Normalize(alias));
        var name = Fold(Normalize(artist));
        if (key.Length > 0 && name.Length > 0) _aliases[key] = name;
    }

    public static bool AppliesTo(string title, string artist, Lyrics? candidate = null)
    {
        if (title.Any(IsKanaOrHangul) || artist.Any(IsKanaOrHangul)) return false;
        if (title.Any(IsHan)) return true;
        if (!artist.Any(IsHan)) return false;

        // A Latin title and a kanji-only artist can be a romanized Japanese release.
        if (candidate is null) return true;
        return candidate.IdTags.GetValueOrDefault(Lyrics.TagTitle)?.Any(IsKanaOrHangul) != true
            && !candidate.Lines.Any(line => line.Enabled && line.Content.Any(IsKanaOrHangul));
    }

    private static bool IsHan(char c) => c is >= '\u3400' and <= '\u9fff' or >= '\uf900' and <= '\ufaff';
    private static bool IsKanaOrHangul(char c) => char.IsLetter(c) &&
        c is >= '\u3040' and <= '\u30ff' or >= '\uff66' and <= '\uff9f' or >= '\uac00' and <= '\ud7af';

    private string Normalize(string value) => simplify(value.Normalize(NormalizationForm.FormKC)).Trim();

    private static string Fold(string value) =>
        new(value.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    // Strip only descriptors after a separator, preserving e.g. 家(I), 家(II) and song years.
    [GeneratedRegex(@"(?:\s+[-–—]\s+|\s*[\[(])(?:[^)\]\n]*(?:现场|演唱会|实况|主题曲|片头曲|片尾曲|插曲|守护曲|伴奏|纯音乐|重置版|男声版|女声版)[^)\]\n]*|(?:粤语|广东话|国语|普通话|华语|闽南语|台语|日语|英语)(?:版本?)?)[)\]]?\s*$")]
    private static partial Regex Descriptor();

    [GeneratedRegex(@"(?:^|\s+[-–—]\s+|[\[(])\s*(粤语|广东话|国语|普通话|华语|闽南语|台语|日语|英语)(?:版本?)?\s*(?:[)\]]|$)")]
    private static partial Regex LanguageTag();

    [GeneratedRegex(@"现场|演唱会|实况|(?:^|[\s(\[])(?:live)(?:\b|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LiveTag();

    private static string Language(string title) => LanguageTag().Match(title).Groups[1].Value switch
    {
        "广东话" => "粤语",
        "普通话" or "华语" => "国语",
        "台语" => "闽南语",
        var other => other
    };

    private static string BaseTitle(string title)
    {
        var cleaned = SearchTermCleaner.CleanTitle(title);
        // A movie credit and a version suffix can both follow a title.
        for (int i = 0; i < 2; i++)
            cleaned = Descriptor().Replace(cleaned, "").Trim();
        return cleaned.Length == 0 ? title : cleaned;
    }

    private IEnumerable<string> Artists(string value) =>
        SearchTermCleaner.CleanArtist(value.EndsWith(" - Topic", StringComparison.OrdinalIgnoreCase) ? value[..^8] : value)
            .Split([',', '、', '/', '&', ';', '+', '(', ')'], StringSplitOptions.RemoveEmptyEntries)
            .Select(Fold).Where(s => s.Length > 0).Select(s => _aliases.GetValueOrDefault(s, s));

    public SearchTerm? Alternate(SearchTerm term)
    {
        if (term.IsKeyword || !AppliesTo(term.Title!, term.Artist!)) return null;
        var artist = SearchTermCleaner.CleanArtist(Normalize(term.Artist!));
        var title = BaseTitle(Normalize(term.Title!));
        return title.Length == 0 ? null : new SearchTerm(title, _aliases.GetValueOrDefault(Fold(artist), artist));
    }

    public LyricsMatch Evaluate(Lyrics lyrics, string title, string artist, double? duration, string? album)
    {
        if (lyrics.Metadata.ServiceName == HttpRemoteLyricsCache.EditedServiceName) return new(1);
        var rawTitle = lyrics.IdTags.GetValueOrDefault(Lyrics.TagTitle) ?? "";
        var rawArtist = lyrics.IdTags.GetValueOrDefault(Lyrics.TagArtist) ?? "";
        if (!AppliesTo(title, artist, lyrics))
            return new(lyrics.Quality(), lyrics.ConflictsWithTrack(title, artist, duration)
                ? MatchIssue.Uncertain : MatchIssue.None);

        var wanted = Normalize(title);
        var found = Normalize(rawTitle);
        var singer = Normalize(rawArtist);
        var wantedArtist = Normalize(artist);
        var target = Fold(BaseTitle(wanted));
        var candidate = Fold(BaseTitle(found));
        if (target.Length == 0 || candidate.Length == 0) return new(0, MatchIssue.Uncertain);
        if (target != candidate)
        {
            // Some bilingual listings append the other title in parentheses. Never discard
            // qualifiers such as (I), (II) or a release year as if they were subtitles.
            var bilingual = Regex.Match(wanted, @"^(.+?)\s*\(([^()]+)\)$");
            if (!bilingual.Success || !bilingual.Groups[2].Value.Any(IsHan) ||
                bilingual.Groups[1].Value.Any(IsHan) || Fold(bilingual.Groups[1].Value) != candidate)
                return new(0, MatchIssue.Title);
        }

        var sameArtist = Artists(wantedArtist).Intersect(Artists(singer)).Any();
        if (wantedArtist.Length > 0 && !sameArtist)
            return new(0, singer.Length == 0 ? MatchIssue.Uncertain : MatchIssue.Artist);

        var wantedAlbum = Normalize(album ?? "");
        var foundAlbum = Normalize(lyrics.IdTags.GetValueOrDefault(Lyrics.TagAlbum) ?? "");
        bool sameAlbum = Fold(wantedAlbum) is { Length: > 0 } albumKey && albumKey == Fold(foundAlbum);
        bool wantedLive = LiveTag().IsMatch(wanted) || LiveTag().IsMatch(wantedAlbum);
        // Some live releases only credit the event in the album tag.
        var eventName = Regex.Match(wanted, @"(?:\s[-–—]\s|\()([^()]+?)现场").Groups[1].Value.Trim();
        bool eventMatches = eventName.Length >= 2 && (foundAlbum.Contains(eventName, StringComparison.Ordinal)
            || found.Contains(eventName, StringComparison.Ordinal));
        bool foundLive = eventMatches || LiveTag().IsMatch(found) || LiveTag().IsMatch(foundAlbum);
        var language = Language(wanted);
        var otherLanguage = Language(found);
        double? gap = duration is > 0 && lyrics.Length is > 0 and double seconds
            ? Math.Abs(duration.Value - seconds) : null;

        if (InstrumentalTitle.Looks(wanted) != InstrumentalTitle.Looks(found) ||
            (!sameAlbum && wantedLive != foundLive && (foundLive || gap is not <= 2)) ||
            (eventName.Length >= 2 && !eventMatches && !sameAlbum && gap is not <= 2) ||
            (wanted.Contains("男声版") && found.Contains("女声版")) ||
            (wanted.Contains("女声版") && found.Contains("男声版")) ||
            (language.Length > 0 && otherLanguage.Length > 0 && language != otherLanguage) ||
            (language.Length == 0 && otherLanguage is not ("" or "国语") && !sameAlbum) ||
            (language.Length > 0 && otherLanguage.Length == 0 && !sameAlbum))
            return new(0, MatchIssue.Version);

        if (gap >= 10) return new(0, MatchIssue.Duration);
        if (!sameArtist && !sameAlbum && gap is not <= 2) return new(0, MatchIssue.Uncertain);

        // A translation or karaoke bonus must not outweigh a different recording.
        var score = 0.79 + (sameAlbum ? 0.06 : 0)
            + (lyrics.Metadata.AttachmentTags.Contains(LineAttachments.TagTimeTag) ? 0.01 : 0)
            + (gap is double delta ? 0.10 * (1 - delta / 10) : 0.04)
            + (language == otherLanguage && wantedLive == foundLive ? 0.04 : 0);
        return new(score, Normalized: true);
    }
}
