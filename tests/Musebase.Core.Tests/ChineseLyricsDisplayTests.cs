using Musebase.Windows.Services;
using Xunit;

namespace Musebase.Core.Tests;

public class ChineseLyricsDisplayTests
{
    [Theory]
    [InlineData("什麼 怎麽 什麽 什么 抬頭", "什么 怎么 什么 什么 抬头")]
    [InlineData("最後 於是 奇蹟 飛昇 譁然 象徵", "最后 于是 奇迹 飞升 哗然 象征")]
    [InlineData("風乾 乾坤 乾隆 乾淨 乾坤大挪移", "风干 乾坤 乾隆 干净 乾坤大挪移")]
    [InlineData("藉口 假藉 狼藉 浮沈 沈默 沈先生", "借口 假借 狼藉 浮沉 沉默 沈先生")]
    [InlineData("妳看著 著名 原著 顯著 著作 著書", "你看着 著名 原著 显著 著作 著书")]
    [InlineData("彷彿 彷佛 彷徨", "仿佛 仿佛 彷徨")]
    [InlineData("甚麼 甚麽 祇須 神祇", "什么 什么 只须 神祇")]
    [InlineData("A 🎧 風乾，乾坤！\n後", "A 🎧 风干，乾坤！\n后")]
    [InlineData("嗰個🎵奇蹟", "嗰个🎵奇迹")]
    public void SimplifiesInContextWithoutShiftingKaraoke(string raw, string expected)
    {
        var lyrics = new Lyrics([new LyricsLine(raw, 0)]);
        var display = new ChineseLyricsDisplay();
        var result = display.Apply(lyrics, "Test", "ZH", true, raw, null);
        Assert.Equal(expected, result.Content);
        Assert.Equal(raw.Length, result.Content!.Length);
        Assert.Equal(raw, lyrics.Lines[0].Content);
        Assert.Equal(expected, display.Apply(lyrics, "Test", "ZH", true, result.Content, null).Content);
    }

    [Fact]
    public void LeavesEmptyAndAlreadySimplifiedLinesAlone()
    {
        const string simplified = "什么 乾坤 只有 🎧";
        var lyrics = new Lyrics([new LyricsLine(simplified, 0)]);
        var display = new ChineseLyricsDisplay();
        Assert.Same(simplified, display.Apply(lyrics, null, "ZH", true, simplified, null).Content);
        Assert.Equal("", display.Apply(lyrics, null, "ZH", true, "", null).Content);
        Assert.Null(display.Apply(lyrics, null, "ZH", true, null, "以後").Content);
        Assert.Equal("以後", display.Apply(null, null, "ZH", true, "以後", null).Content);
    }

    [Fact]
    public void OriginalAndChineseTranslationUseTheSameRulesAndCanBeSwitchedOff()
    {
        var line = new LyricsLine("風乾以後", 0);
        line.Attachments["tr:zh"] = "风乾以后";
        var lyrics = new Lyrics([line]);
        var display = new ChineseLyricsDisplay();
        var on = display.Apply(lyrics, null, "ZH", true, line.Content, line.Attachments["tr:zh"]);
        Assert.Equal("风干以后", on.Content);
        Assert.Equal(on.Content, on.Translation);
        var off = display.Apply(lyrics, null, "ZH", false, line.Content, line.Attachments["tr:zh"]);
        Assert.Equal("風乾以後", off.Content);
        Assert.Equal("风乾以后", off.Translation);
    }

    [Theory]
    [InlineData("かな")]
    [InlineData("한글")]
    public void ProtectsJapaneseAndKoreanWhileSimplifyingChineseTranslation(string marker)
    {
        var line = new LyricsLine("後", 0);
        line.Attachments["tr:zh"] = "奇蹟";
        var display = new ChineseLyricsDisplay();
        var result = display.Apply(new Lyrics([line, new LyricsLine(marker, 1)]),
            "Test", "zh-CN", true, line.Content, "奇蹟");
        Assert.Equal("後", result.Content);
        Assert.Equal("奇迹", result.Translation);
        var names = display.Apply(new Lyrics([line]), marker, "ZH", true, line.Content, marker + "後");
        Assert.Equal("後", names.Content);
        Assert.Equal(marker + "後", names.Translation);
    }
}
