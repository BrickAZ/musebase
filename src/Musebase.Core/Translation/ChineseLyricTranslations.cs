namespace Musebase.Core.Translation;

public static class ChineseLyricTranslations
{
    private static readonly string[] ChineseTags = ["tr:zh", "tr:zh-cn", "tr:zh-hans", "tr:zh-hant", "tr:zh-tw", "tr:zh-hk"];

    public static bool IsChineseTarget(string language) =>
        language.Equals("zh", StringComparison.OrdinalIgnoreCase) || language.StartsWith("zh-", StringComparison.OrdinalIgnoreCase);

    public static string? Get(LineAttachments attachments, string targetLanguage)
    {
        var provider = attachments[LineAttachments.TagTranslationPrefix];
        if (provider is not null && provider.Any(IsHan) && !provider.Any(IsKanaOrHangul)) return provider;

        var exact = attachments[LineAttachments.TranslationTag(targetLanguage.ToLowerInvariant())];
        if (!string.IsNullOrWhiteSpace(exact)) return exact;

        foreach (var tag in ChineseTags)
        {
            var translation = attachments[tag];
            if (!string.IsNullOrWhiteSpace(translation)) return translation;
        }

        return null;
    }

    public static bool HasChineseOriginal(Lyrics lyrics)
    {
        var han = 0;
        var otherLetters = 0;
        foreach (var line in lyrics.Lines)
        {
            if (line.Content is not { } content) continue;
            foreach (var character in content)
            {
                if (IsKanaOrHangul(character)) return false;
                if (IsHan(character)) han++;
                else if (char.IsLetter(character)) otherLetters++;
            }
        }

        return han > otherLetters;
    }

    public static bool NeedsTranslation(string? original, bool isChineseSong) =>
        original is not null && original.Any(char.IsLetter) && (!isChineseSong || !original.Any(IsHan));

    private static bool IsHan(char character) => character is >= '\u3400' and <= '\u9FFF' or >= '\uF900' and <= '\uFAFF';

    private static bool IsKanaOrHangul(char character) => character is
        >= '\u3040' and <= '\u30FF' or >= '\u31F0' and <= '\u31FF' or >= '\uFF66' and <= '\uFF9F'
        or >= '\u1100' and <= '\u11FF' or >= '\u3130' and <= '\u318F' or >= '\uAC00' and <= '\uD7AF';
}
