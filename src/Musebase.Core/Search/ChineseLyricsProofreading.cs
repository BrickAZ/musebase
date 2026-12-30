using System.Text;
using Musebase.Core.Translation;

namespace Musebase.Core.Search;

public sealed partial class LyricsMatchPolicy
{
    /// <summary>
    /// Run once on the final automatic match. Only pass candidates that passed the
    /// current track's identity/version checks. A second provider can confirm spelling,
    /// never supply a line, translation, offset or karaoke tag.
    /// </summary>
    public int ProofreadChinese(Lyrics selected, IReadOnlyList<Lyrics> matched)
    {
        static bool Automatic(Lyrics l) => !l.Metadata.IsManualSelection &&
            !string.IsNullOrWhiteSpace(l.Metadata.ServiceName) &&
            l.Metadata.ServiceName != HttpRemoteLyricsCache.EditedServiceName;

        if (!Automatic(selected) || !ChineseLyricTranslations.HasChineseOriginal(selected)) return 0;
        var changes = 0;
        string[]? references = null;
        foreach (var line in selected.Lines)
        {
            if (!line.Enabled || line.Content.Length < 6 ||
                line.Content.AsSpan().IndexOfAny("象侯己已") < 0) continue;
            var raw = line.Content;
            var folded = simplify(raw);
            if (folded.Length != raw.Length) continue;
            var text = new StringBuilder();
            var offsets = new List<int>();
            for (int i = 0; i < folded.Length; i++)
            {
                if (!char.IsLetterOrDigit(folded[i])) continue;
                text.Append(folded[i]);
                offsets.Add(i);
            }
            if (text.Length < 6) continue;

            var normalized = text.ToString();
            char[]? corrected = null;
            for (int i = 0; i < normalized.Length; i++)
            {
                var replacement = SpellingCandidate(normalized, i);
                if (replacement == null || raw[offsets[i]] != normalized[i]) continue;
                references ??= matched.Where(other => Automatic(other) &&
                        !string.Equals(other.Metadata.ServiceName, selected.Metadata.ServiceName, StringComparison.OrdinalIgnoreCase) &&
                        ChineseLyricTranslations.HasChineseOriginal(other))
                    .Select(ReferenceText).ToArray();
                if (references.Length == 0) return 0;
                if (!Confirmed(references, normalized, i, replacement.Value)) continue;
                corrected ??= raw.ToCharArray();
                corrected[offsets[i]] = replacement.Value;
                changes++;
            }
            if (corrected != null) line.Content = new string(corrected);
        }
        return changes;
    }

    // Providers split verses differently. Compare the words, not line numbers.
    // Don't bridge disabled lines or long instrumental gaps.
    private string ReferenceText(Lyrics lyrics)
    {
        var text = new StringBuilder();
        double previous = 0;
        foreach (var line in lyrics.Lines)
        {
            if (!line.Enabled || line.Position - previous > 10) text.Append('|');
            previous = line.Position;
            if (!line.Enabled) continue;
            foreach (var ch in simplify(line.Content))
                if (char.IsLetterOrDigit(ch)) text.Append(ch);
        }
        return text.ToString();
    }

    // Exact surroundings except for this character. All occurrences with that
    // context must agree, even if a provider returns several editions or repeats.
    private static bool Confirmed(string[] references, string line, int index, char correction)
    {
        var left = line.AsSpan(Math.Max(0, index - 8)..index);
        var right = line.AsSpan((index + 1)..Math.Min(index + 9, line.Length));
        var anchor = left.Length >= right.Length ? left : right;
        var anchorOffset = left.Length >= right.Length ? 0 : left.Length + 1;
        bool confirmed = false;
        foreach (var source in references)
        {
            var remaining = source.AsSpan();
            while (remaining.Length > left.Length + right.Length)
            {
                int start = remaining[anchorOffset..].IndexOf(anchor);
                if (start < 0 || start + left.Length + right.Length >= remaining.Length) break;
                var pos = start + left.Length;
                if (remaining[start..].StartsWith(left) && remaining[(pos + 1)..].StartsWith(right) && IsHan(remaining[pos]))
                {
                    if (remaining[pos] != correction) return false;
                    confirmed = true;
                }
                remaining = remaining[(start + 1)..];
            }
        }
        return confirmed;
    }

    // Directional, length-preserving suggestions only. Never infer spelling from
    // frequency alone, or normalize deliberate wording such as 他/她 or 想象/想像.
    private static char? SpellingCandidate(string text, int i)
    {
        char before = i == 0 ? '\0' : text[i - 1];
        char after = i + 1 == text.Length ? '\0' : text[i + 1];
        return text[i] switch
        {
            '象' when "征棋牙形鼻限声皮群".Contains(after) => null,
            '象' when "好就很更真多".Contains(before) => '像',
            '象' when i == 0 && "那这你我他她一是个".Contains(after) => '像',
            '侯' when before is '时' or '等' or '问' => '候',
            '己' when after == '经' && before != '自' => '已',
            '已' when before == '自' && after != '经' => '己',
            _ => null
        };
    }
}
