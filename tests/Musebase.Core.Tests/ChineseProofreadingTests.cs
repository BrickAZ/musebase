using Musebase.Core.Search;
using Musebase.Windows.Services;
using Xunit;

namespace Musebase.Core.Tests;

public class ChineseProofreadingTests
{
    private static readonly LyricsMatchPolicy Policy = new(OpenCcSimplifier.Convert);

    private static Lyrics Text(string provider, string line)
    {
        var result = new Lyrics([new LyricsLine(line, 16.93)]);
        result.Metadata.ServiceName = provider;
        return result;
    }

    [Theory]
    [InlineData("  象那座孤單的小橋", "像那座孤单的小桥", "  像那座孤單的小橋")]
    [InlineData("🎧窗外，好象又下雨了！", "窗外好像又下雨了", "🎧窗外，好像又下雨了！")]
    [InlineData("那一天的傍晚時侯", "那一天的傍晚时候", "那一天的傍晚時候")]
    [InlineData("我己經等了好久", "我已经等了好久", "我已經等了好久")]
    [InlineData("我要找到从前的自已", "我要找到從前的自己", "我要找到从前的自己")]
    public void OnlyTheProvenCharacterChanges(string raw, string corroboration, string expected)
    {
        var primary = Text("LRCLIB", raw);
        var other = Text("NetEase", corroboration);
        Assert.Equal(1, Policy.ProofreadChinese(primary, [primary, other]));
        Assert.Equal(expected, primary.Lines[0].Content);
        Assert.Equal(raw.Length, primary.Lines[0].Content.Length);
        Assert.Equal(corroboration, other.Lines[0].Content);
        Assert.Equal(0, Policy.ProofreadChinese(primary, [primary, other]));
    }

    [Theory]
    [InlineData("草地上的大象那么高", "草地上的大像那么高")]
    [InlineData("想象那天的黄昏", "想像那天的黄昏")]
    [InlineData("这种现象很奇怪", "这种现像很奇怪")]
    [InlineData("这是一种好象征", "这是一种好像征")]
    [InlineData("就像窗外的星光", "就象窗外的星光")]
    [InlineData("我好象", "我好像")]
    [InlineData("夜空好象一片海", "夜空好像一片云")]
    [InlineData("夜空好象一片海", "夜空好向一片海")]
    [InlineData("好象窗外の月亮", "好像窗外の月亮")]
    [InlineData("我好象見過她的畫像", "我好像見過他的畫像")]
    [InlineData("我自己经过那座桥", "我自已经过那座桥")]
    public void KeepsNounsAmbiguityAndDifferentLines(string raw, string alternative)
    {
        var primary = Text("Kugou", raw);
        Assert.Equal(0, Policy.ProofreadChinese(primary, [primary, Text("NetEase", alternative), Text("QQMusic", alternative)]));
        Assert.Equal(raw, primary.Lines[0].Content);
    }

    [Fact]
    public void NoCorrectionFromDuplicateSourcesDisagreementOrAttachments()
    {
        const string raw = "就象窗外的星光";
        const string correct = "就像窗外的星光";
        var primary = Text("Kugou", raw);
        var other = Text("QQMusic", correct);
        Assert.Equal(0, Policy.ProofreadChinese(primary, [primary]));
        Assert.Equal(0, Policy.ProofreadChinese(primary, [primary, Text("kugou", correct)]));
        Assert.Equal(0, Policy.ProofreadChinese(primary, [primary, other, other, Text("NetEase", raw)]));
        Assert.Equal(0, Policy.ProofreadChinese(primary, [primary, other, Text("NetEase", "就向窗外的星光")]));
        var unrelated = Text("NetEase", "是完全不同的句子");
        unrelated.Lines[0].Attachments["tr:zh"] = correct;
        Assert.Equal(0, Policy.ProofreadChinese(primary, [primary, unrelated]));
        other.Lines.Add(new LyricsLine(raw, 28));
        Assert.Equal(0, Policy.ProofreadChinese(primary, [primary, other]));
        Assert.Equal(raw, primary.Lines[0].Content);
    }

    [Fact]
    public void RespectsEditsManualSelectionsAndDisabledLinesOnEitherSide()
    {
        foreach (var protectPrimary in new[] { true, false })
        {
            var primary = Text("Kugou", "就象窗外的星光");
            var other = Text("QQMusic", "就像窗外的星光");
            var item = protectPrimary ? primary : other;
            item.Metadata.IsManualSelection = true;
            Assert.Equal(0, Policy.ProofreadChinese(primary, [primary, other]));
            item.Metadata.IsManualSelection = false;
            item.Lines[0].Enabled = false;
            Assert.Equal(0, Policy.ProofreadChinese(primary, [primary, other]));
            item.Lines[0].Enabled = true;
            item.Metadata.ServiceName = HttpRemoteLyricsCache.EditedServiceName;
            Assert.Equal(0, Policy.ProofreadChinese(primary, [primary, other]));
            Assert.Equal("就象窗外的星光", primary.Lines[0].Content);
        }
    }
}
