using System.Text;
using System.Text.Json;
using Musebase.Core.Search;

namespace Musebase.Core.Translation;

/// <summary>Google 번역의 비공식 웹 엔드포인트를 사용하는 무키 번역기.</summary>
public sealed class GoogleWebTranslator : ITranslator
{
    private const string Endpoint = "https://translate.googleapis.com/translate_a/single";
    private const int MaxLinesPerRequest = 24;
    private const int MaxEscapedQueryLength = 4000;
    private const string Separator = "%0A";

    private readonly HttpClient _http;

    public GoogleWebTranslator(HttpClient? http = null)
    {
        _http = http ?? LyricsHttp.Client;
    }

    public async Task<IReadOnlyList<string?>> TranslateAsync(
        IReadOnlyList<string> texts, string targetLang, CancellationToken ct = default)
    {
        var target = Uri.EscapeDataString(GoogleTranslateTranslator.ToGoogleLanguage(targetLang));
        var results = new string?[texts.Count];
        var batch = new List<(int Index, string Text, string Escaped)>(MaxLinesPerRequest);
        for (var offset = 0; offset < texts.Count;)
        {
            ct.ThrowIfCancellationRequested();
            batch.Clear();
            var queryLength = 0;
            while (offset < texts.Count && batch.Count < MaxLinesPerRequest)
            {
                var source = texts[offset].ReplaceLineEndings(" ").Trim();
                var escaped = Uri.EscapeDataString(source);
                if (escaped.Length is 0 or > MaxEscapedQueryLength)
                {
                    offset++;
                    continue;
                }

                var addedLength = escaped.Length + (batch.Count == 0 ? 0 : Separator.Length);
                if (queryLength + addedLength > MaxEscapedQueryLength) break;
                batch.Add((offset++, source, escaped));
                queryLength += addedLength;
            }

            if (batch.Count == 0) continue;
            var query = string.Join(Separator, batch.Select(row => row.Escaped));
            var url = $"{Endpoint}?client=gtx&sl=auto&tl={target}&dt=t&q={query}";
            (string[] Source, string[] Translation)? translated;
            try
            {
                using var response = await _http.GetAsync(url, ct).ConfigureAwait(false);
                // Preserve the status for the fallback chain, including 429. No retry.
                response.EnsureSuccessStatusCode();
                using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);
                translated = ReadLines(json.RootElement);
            }
            catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
            {
                // HttpClient's own timeout is a failed provider, not cancellation of playback.
                throw new HttpRequestException("Google Translate (Web) timed out.", ex);
            }

            if (translated is not { } lines || lines.Source.Length != batch.Count
                || lines.Translation.Length != batch.Count)
                continue;

            // Google returns sentence segments, which need not correspond one-to-one with lyric lines.
            // Discard ambiguous batches rather than put translated text on the wrong line.
            if (batch.Where((row, i) => !string.Equals(row.Text, lines.Source[i].Trim(), StringComparison.Ordinal)).Any())
                continue;

            for (var i = 0; i < batch.Count; i++)
            {
                var value = lines.Translation[i].Trim();
                if (value.Length > 0) results[batch[i].Index] = value;
            }
        }

        return results;
    }

    private static (string[] Source, string[] Translation)? ReadLines(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Array || body.GetArrayLength() == 0
            || body[0].ValueKind != JsonValueKind.Array)
            return null;

        var source = new StringBuilder();
        var translation = new StringBuilder();
        foreach (var sentence in body[0].EnumerateArray())
        {
            if (sentence.ValueKind != JsonValueKind.Array || sentence.GetArrayLength() < 2
                || sentence[0].ValueKind != JsonValueKind.String || sentence[1].ValueKind != JsonValueKind.String)
                return null;

            translation.Append(sentence[0].GetString());
            source.Append(sentence[1].GetString());
        }

        return (source.ToString().ReplaceLineEndings("\n").Split('\n'),
            translation.ToString().ReplaceLineEndings("\n").Split('\n'));
    }
}
