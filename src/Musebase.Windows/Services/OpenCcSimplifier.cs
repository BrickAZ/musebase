using System.IO;

namespace Musebase.Windows.Services;

/// <summary>OpenCC t2s using its embedded text dictionaries, followed by lyric-specific variants.</summary>
internal static class OpenCcSimplifier
{
    private readonly record struct Rule(string Source, string Target);

    private static readonly Dictionary<char, Rule[]> Traditional = Load("TSPhrases", "TSCharacters");
    private static readonly Dictionary<char, Rule[]> Variants = Load("LyricsVariants");

    public static string Convert(string text) => Apply(Apply(text, Traditional), Variants);

    private static Dictionary<char, Rule[]> Load(params string[] dictionaries)
    {
        var rules = new List<Rule>();
        foreach (var name in dictionaries)
        {
            using var stream = typeof(OpenCcSimplifier).Assembly.GetManifestResourceStream($"OpenCC.{name}.txt")
                ?? throw new InvalidDataException($"Missing OpenCC dictionary: {name}");
            using var reader = new StreamReader(stream);
            while (reader.ReadLine() is { } line)
            {
                if (line.Length == 0 || line[0] == '#') continue;
                // OpenCC uses a tab before the candidates and a space between alternatives.
                var fields = line.Split(['\t', ' '], 3);
                var source = fields[0];
                var target = fields[1];
                // Karaoke offsets refer to the unmodified UTF-16 line. Skip only a width-changing
                // mapping (e.g. a rare supplementary ideograph), never the rest of the line.
                if (source.Length == target.Length) rules.Add(new Rule(source, target));
            }
        }

        return rules.GroupBy(rule => rule.Source[0]).ToDictionary(group => group.Key,
            group => group.OrderByDescending(rule => rule.Source.Length).ToArray());
    }

    private static string Apply(string text, Dictionary<char, Rule[]> rules)
    {
        char[]? output = null;
        for (int i = 0; i < text.Length; i++)
        {
            if (!rules.TryGetValue(text[i], out var candidates)) continue;
            foreach (var rule in candidates)
            {
                if (!text.AsSpan(i).StartsWith(rule.Source, StringComparison.Ordinal)) continue;
                // Identity phrases such as 乾坤 must consume their entire match before 乾 → 干.
                if (rule.Source != rule.Target)
                {
                    output ??= text.ToCharArray();
                    rule.Target.CopyTo(0, output, i, rule.Target.Length);
                }
                i += rule.Source.Length - 1;
                break;
            }
        }

        return output is null ? text : new string(output);
    }
}
