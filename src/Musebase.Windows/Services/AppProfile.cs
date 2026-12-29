using System.IO;

namespace Musebase.Windows.Services;

/// <summary>Keep the portable preview separate from the installed app, including its Windows IPC.</summary>
internal static class AppProfile
{
#if MUSEBASE_PREVIEW
    public const string Id = "Musebase.Preview";
    public static bool IsPreview => true;
#else
    public const string Id = "Musebase";
    public static bool IsPreview => false;
#endif

    public static string DataDirectory { get; } = IsPreview
        ? Path.Combine(AppContext.BaseDirectory, "Profile")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Id);

    public static string Label(string text) => IsPreview ? $"{text} · {Loc.T("preview.label")}" : text;
}
