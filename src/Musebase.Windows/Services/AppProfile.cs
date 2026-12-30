using System.IO;

namespace Musebase.Windows.Services;

/// <summary>Each distribution has its own data, IPC namespace and optional browser display port.</summary>
internal static class AppProfile
{
#if MUSEBASE_PORTABLE
    public const string Id = "Musebase.ZH.Portable";
#elif MUSEBASE_ZH
    public const string Id = "Musebase.ZH";
#elif MUSEBASE_PREVIEW
    public const string Id = "Musebase.Preview";
#else
    public const string Id = "Musebase";
#endif
    public static bool IsPreview => Id == "Musebase.Preview";
    public static bool IsPortable => Id == "Musebase.ZH.Portable";
    public static bool IsChineseEdition => Id == "Musebase.ZH" || IsPortable;
    public static bool Enhanced => IsPreview || IsChineseEdition;
    public static bool Standalone => IsPreview || IsPortable;
    public static int BrowserPort => IsPortable ? 5126 : IsChineseEdition ? 5125 : IsPreview ? 5124 : 5123;

    // Keep settings outside the installer-owned directory, even on uninstall.
    public static string DataDirectory { get; } = Standalone
        ? Path.Combine(AppContext.BaseDirectory, "Profile")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            IsChineseEdition ? Path.Combine("BrickAZ", Id) : Id);

    public static string Label(string text) => IsPreview ? $"{text} · {Loc.T("preview.label")}"
        : IsPortable ? $"{text} · 中文增强便携版"
        : IsChineseEdition ? $"{text} · 中文增强版" : text;
}
