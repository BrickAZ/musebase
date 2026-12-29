using System.Text;
using System.Text.RegularExpressions;

namespace Musebase.Core.Search;

public enum MatchIssue { None, Title, Artist, Version, Duration, Uncertain }
public readonly record struct LyricsMatch(double Score, MatchIssue Issue = MatchIssue.None, bool Normalized = false);

/// <summary>Opt-in matching for all releases. The original playback metadata, not
/// a shortened provider query, is the authority for auto-selection.</summary>
public sealed partial class LyricsMatchPolicy(Func<string, string> simplify)
{
    private static bool IsHan(char c) => c is >= '\u3400' and <= '\u9fff' or >= '\uf900' and <= '\ufaff';
    private static bool IsKanaOrHangul(char c) => char.IsLetter(c) &&
        c is >= '\u3040' and <= '\u30ff' or >= '\uff66' and <= '\uff9f' or >= '\uac00' and <= '\ud7af';

    private string Normalize(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormKC).Trim();
        return normalized.Any(IsKanaOrHangul) ? normalized : simplify(normalized);
    }

    private static string Fold(string value)
    {
        // Compare Latin accents independently of spelling. Keep voicing marks in Japanese.
        var text = new StringBuilder(value.Length);
        foreach (var c in value.ToLowerInvariant())
        {
            if (!char.IsLetterOrDigit(c)) continue;
            if (c is >= '\u00c0' and <= '\u024f' or >= '\u1e00' and <= '\u1eff')
                text.Append(c.ToString().Normalize(NormalizationForm.FormD)[0]);
            else text.Append(c);
        }
        return text.ToString();
    }

    // Strip only descriptors after a separator, preserving e.g. 家(I), 家(II) and song years.
    [GeneratedRegex(@"(?:\s+[-–—]\s+|\s*[\[(])(?:[^)\]\n]*(?:现场|演唱会|实况|主题曲|片头曲|片尾曲|插曲|守护曲|伴奏|纯音乐|重置版|男声版|女声版)[^)\]\n]*|(?:粤语|广东话|国语|普通话|华语|闽南语|台语|日语|英语)(?:版本?)?)[)\]]?\s*$")]
    private static partial Regex Descriptor();

    [GeneratedRegex(@"(?:^|\s+[-–—]\s+|[\[(])\s*(粤语|广东话|国语|普通话|华语|闽南语|台语|日语|英语)(?:版本?)?\s*(?:[)\]]|$)")]
    private static partial Regex LanguageTag();

    [GeneratedRegex(@"现场|演唱会|实况|(?:^|[\s(\[])(?:live)(?:\b|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LiveTag();

    [GeneratedRegex(@"(?:^|\s+[-–—]\s+|[\[(])live (?:at|in|from)\s+([^)\]\n]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LiveVenue();

    private static string Language(string title) => LanguageTag().Match(title).Groups[1].Value switch
    {
        "广东话" => "粤语",
        "普通话" or "华语" => "国语",
        "台语" => "闽南语",
        var other => other
    };

    [GeneratedRegex(@"(?:\s+[-–—]\s+|\s*[\[(])(?:explicit|clean|original(?: mix)?|album ver(?:sion|\.)?|single version|radio version)[)\]]?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Label();

    [GeneratedRegex(@"(?:\s+[-–—]\s+|\s*[\[(])(?<edition>[^)\]\n]*(?:\b(?:orchestral|acoustic|demo|remix|rework|radio edit|extended mix|cover|karaoke|nightcore|slowed|sped up|unplugged)\b|翻唱|管弦乐版|混音版|加速版|降速版|伴唱|the first take)[^)\]\n]*)[)\]]?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Edition();

    private static string Version(string title)
    {
        var label = Edition().Match(title).Groups["edition"].Value;
        // "(Remix: Artist)" and "(Artist Remix)" have the same mixer.
        label = Regex.Replace(label, @"^remix\s*:\s*(.+)$", "$1 remix", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return Fold(Regex.Replace(label, @"\bversion\b", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
    }

    private static string BaseTitle(string title)
    {
        var cleaned = SearchTermCleaner.CleanTitle(Edition().Replace(Label().Replace(title, ""), ""));
        cleaned = Regex.Replace(cleaned, @"(?:\s+[-–—]\s+(?:from\s+|studio recording from\s+)|\s*[\[(]feat\.\s+).+$",
            "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // A movie credit and a version suffix can both follow a title.
        for (int i = 0; i < 2; i++)
            cleaned = Descriptor().Replace(cleaned, "").Trim();
        return cleaned.Length == 0 ? title : cleaned;
    }

    public LyricsMatch Evaluate(Lyrics lyrics, string title, string artist, double? duration, string? album)
    {
        if (lyrics.Metadata.ServiceName == HttpRemoteLyricsCache.EditedServiceName) return new(1);
        var rawTitle = lyrics.IdTags.GetValueOrDefault(Lyrics.TagTitle) ?? "";
        var rawArtist = lyrics.IdTags.GetValueOrDefault(Lyrics.TagArtist) ?? "";
        var wanted = Normalize(title);
        var found = Normalize(rawTitle);
        var singer = Normalize(rawArtist);
        var wantedArtist = Normalize(artist);
        var requestedArtists = Artists(wantedArtist);
        var candidateArtists = Artists(singer);
        var lead = requestedArtists.FirstOrDefault() ?? "";
        var target = TitleKey(lead, wanted);
        var candidate = TitleKey(lead, found);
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

        // An unrelated song sharing only a guest appearance is not the same recording.
        var sameArtist = lead.Length > 0 && (candidateArtists.Contains(lead) ||
            (requestedArtists.Length > 1 && string.Concat(requestedArtists) == Fold(singer)));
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
        static string Venue(string track, string record)
        {
            var match = LiveVenue().Match(track);
            return Fold((match.Success ? match : LiveVenue().Match(record)).Groups[1].Value);
        }
        var wantedVenue = Venue(wanted, wantedAlbum);
        var foundVenue = Venue(found, foundAlbum);
        var language = Language(wanted);
        var otherLanguage = Language(found);
        double? gap = duration is > 0 && lyrics.Length is > 0 and double seconds
            ? Math.Abs(duration.Value - seconds) : null;

        var expectedVersion = Version(wanted);
        var actualVersion = Version(found);
        // Compilations often omit the radio-edit label. Require close timing to accept one.
        bool unlabelledEdit = expectedVersion == "radioedit" && actualVersion == "" && gap is <= 1;
        if ((expectedVersion != actualVersion && !unlabelledEdit) ||
            InstrumentalTitle.Looks(wanted) != InstrumentalTitle.Looks(found) ||
            (!sameAlbum && wantedLive != foundLive) ||
            (wantedVenue.Length > 0 && foundVenue.Length > 0 && wantedVenue != foundVenue) ||
            (eventName.Length >= 2 && !eventMatches && !sameAlbum) ||
            (wanted.Contains("男声版") && found.Contains("女声版")) ||
            (wanted.Contains("女声版") && found.Contains("男声版")) ||
            (language.Length > 0 && otherLanguage.Length > 0 && language != otherLanguage) ||
            (language.Length == 0 && otherLanguage is not ("" or "国语") && !sameAlbum) ||
            (language.Length > 0 && otherLanguage.Length == 0 && !sameAlbum))
            return new(0, MatchIssue.Version);

        if (gap >= 10) return new(0, MatchIssue.Duration);
        if (!sameArtist && (!sameAlbum || gap is not <= 2)) return new(0, MatchIssue.Uncertain);

        // A translation or karaoke bonus must not outweigh a different recording.
        var score = 0.79 + (sameAlbum ? 0.06 : 0)
            + (lyrics.Metadata.AttachmentTags.Contains(LineAttachments.TagTimeTag) ? 0.01 : 0)
            + (gap is double delta ? 0.10 * (1 - delta / 10) : 0.04)
            + (language == otherLanguage && wantedLive == foundLive && expectedVersion == actualVersion ? 0.04 : 0);
        return new(score, Normalized: true);
    }
}
