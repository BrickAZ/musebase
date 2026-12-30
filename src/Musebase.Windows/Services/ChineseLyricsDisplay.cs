using System.Runtime.InteropServices;
using System.Text;
using Musebase.Core;
using Musebase.Core.Translation;

namespace Musebase.Windows.Services;

internal sealed class ChineseLyricsDisplay
{
    private Lyrics? _lyrics;
    private bool _isChineseOriginalCandidate;
    private bool _isChineseProviderTranslationCandidate;

    public (string? Content, string? Translation) Apply(
        Lyrics? lyrics, string? trackTitle, string targetLanguage, bool enabled,
        string? content, string? translation)
    {
        if (!enabled || lyrics is null || (content is null && translation is null))
            return (content, translation);

        if (!ReferenceEquals(_lyrics, lyrics))
        {
            _lyrics = lyrics;
            _isChineseOriginalCandidate = !lyrics.Lines.Any(line =>
                line.Enabled && HasKanaOrHangul(line.Content));
            _isChineseProviderTranslationCandidate = !lyrics.Lines.Any(line =>
                line.Enabled && HasKanaOrHangul(line.Attachments[LineAttachments.TagTranslationPrefix]));
        }

        var displayedContent = _isChineseOriginalCandidate && !HasKanaOrHangul(trackTitle)
            ? Simplify(content)
            : content;
        var displayedTranslation = translation is not null && !HasKanaOrHangul(translation)
            && IsChineseTranslationCandidate(lyrics, content, translation, targetLanguage)
                ? Simplify(translation)
                : translation;
        return (displayedContent, displayedTranslation);
    }

    private bool IsChineseTranslationCandidate(Lyrics lyrics, string? content, string translation, string targetLanguage)
    {
        // ResolveDisplayTranslation can select a language-tagged translation or a provider's generic tr.
        // Match the original and displayed text together to distinguish the two sources.
        bool MatchesAttachment(string tag) => lyrics.Lines.Any(line =>
            line.Enabled && line.Content == content && line.Attachments[tag] == translation);

        if (ChineseLyricTranslations.IsChineseTarget(targetLanguage))
            return _isChineseProviderTranslationCandidate || !MatchesAttachment(LineAttachments.TagTranslationPrefix);

        return _isChineseProviderTranslationCandidate
            && MatchesAttachment(LineAttachments.TagTranslationPrefix)
            && !MatchesAttachment(LineAttachments.TranslationTag(targetLanguage.ToLowerInvariant()));
    }

    private static bool HasKanaOrHangul(string? text)
    {
        if (text is null) return false;
        foreach (var rune in text.EnumerateRunes())
        {
            if (!Rune.IsLetter(rune)) continue;
            if (rune.Value is >= 0x3040 and <= 0x30FF or >= 0x31F0 and <= 0x31FF
                or >= 0xFF66 and <= 0xFF9F or >= 0x1AFF0 and <= 0x1B16F
                or >= 0x1100 and <= 0x11FF or >= 0x3130 and <= 0x318F
                or >= 0xA960 and <= 0xA97F or >= 0xAC00 and <= 0xD7FF or >= 0xFFA0 and <= 0xFFDC)
                return true;
        }
        return false;
    }

#if MUSEBASE_PREVIEW || MUSEBASE_ZH
    private static string? Simplify(string? text) =>
        string.IsNullOrEmpty(text) ? text : OpenCcSimplifier.Convert(text);
#else
    private const uint SimplifiedChineseMapping = 0x02000000;

    private static string? Simplify(string? text)
    {
        if (string.IsNullOrEmpty(text)) return text;

        // Karaoke anchors index UTF-16 offsets in the unmodified lyric line.
        var buffer = new char[text.Length];
        var length = LCMapStringEx("zh-CN", SimplifiedChineseMapping, text, text.Length,
            buffer, buffer.Length, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        return length == text.Length && !text.AsSpan().SequenceEqual(buffer) ? new string(buffer) : text;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int LCMapStringEx(string localeName, uint mapFlags, string source, int sourceLength,
        [Out] char[] destination, int destinationLength, IntPtr versionInformation, IntPtr reserved, IntPtr sortHandle);
#endif
}
