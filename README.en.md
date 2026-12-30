<div align="center">

<a href="README.md">简体中文</a>　·　<b>English</b>　·　<a href="README.ko.md">한국어</a>

<p><img src="docs/img/icon.png" width="68" alt="Musebase"></p>

<h1>Musebase for Windows</h1>

<p><b>Desktop lyrics for Spotify listeners who read Simplified Chinese</b><br>
Edit the lyrics, style the overlay and follow each line with a synced Chinese translation.</p>

<p>
  <a href="https://github.com/BrickAZ/musebase/releases/download/v0.24.0/Musebase-ZH-0.24.0-win-x64-Setup.exe"><img src="docs/img/get-installer-en.svg" width="158" alt="Download installer · EXE · 91.9 MiB"></a>
  <a href="https://github.com/BrickAZ/musebase/releases/download/v0.24.0/Musebase-ZH-0.24.0-win-x64-Portable.zip"><img src="docs/img/get-portable-en.svg" width="158" alt="Download portable ZIP · ZIP · 85.9 MiB"></a>
</p>

<p><a href="https://github.com/BrickAZ/musebase/releases/tag/v0.24.0">v0.24.0</a> · Windows 10 / 11 (x64) · <a href="https://github.com/BrickAZ/musebase/releases/download/v0.24.0/SHA256SUMS.txt">SHA-256</a></p>

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="docs/img/desktop.webp">
  <img src="docs/img/desktop.gif" width="100%" alt="Windows 11 illustration with a simulated Spotify player and a Musebase overlay highlighting the original lyrics above their Simplified Chinese translation.">
</picture>

<a href="#getting-started"><b>Get started</b></a> · <a href="#edit-the-lyrics">Edit lyrics</a> · <a href="#bilingual-lyrics">Bilingual lyrics</a> · <a href="#simplified-chinese">Simplified Chinese</a>

</div>

## Getting started

Choose one package for Windows 10 version 2004 or later, or Windows 11 (x64). Both include the .NET runtime.

- [**Installer**](https://github.com/BrickAZ/musebase/releases/download/v0.24.0/Musebase-ZH-0.24.0-win-x64-Setup.exe) — Run the EXE, then open Musebase from the Start menu. This edition supports update checks and optional launch at sign-in.
- [**Portable ZIP**](https://github.com/BrickAZ/musebase/releases/download/v0.24.0/Musebase-ZH-0.24.0-win-x64-Portable.zip) — Extract the entire archive to a writable folder and run `Musebase.ZH.exe`. Keep the adjacent `Profile` folder when upgrading.

Start Musebase and play a track in the Spotify desktop app. Minimize Spotify and the lyrics stay on your Windows desktop. Tracks with word timing light up as you listen.

<details>
<summary>First launch and download verification</summary>

The app starts in Simplified Chinese and follows Spotify by default. Right-click the green **M** in the system tray to open settings (设置). Change the interface language under 常规 → 显示语言. Choose between the horizontal and square players in the same tab.

The installer stores settings in `%LOCALAPPDATA%\BrickAZ\Musebase.ZH`. Both packages use separate profiles from the upstream app and the preview. The binaries are unsigned. Compare the downloaded file with the [SHA-256 checksums](https://github.com/BrickAZ/musebase/releases/download/v0.24.0/SHA256SUMS.txt).

</details>

## Edit the lyrics

Right-click the tray icon and choose **Edit current lyrics**. In **Simple view**, select the translation language and edit either line. Keep the line timestamp to preserve word timing and the other translations.

<img src="docs/img/custom.webp" width="100%" alt="Two styles and translations of the same line at 01:12 with timing preserved">

<details>
<summary>See an edited translation from the demo</summary>

At `[01:12.000]`, the translation changes from “远处的灯塔闪了两下” to “灯塔朝我眨了两下眼”. You can edit timestamps in the full view and export the result as an `.lrc` file from the tray.

<img src="docs/img/editor.png" width="582" alt="The Chinese translation at 01:12 in the Musebase editor">

</details>

**Style the overlay** in **Settings → Overlay style**. Choose a font, outline, background and separate colors for the lyrics, highlight and translation. Unlock the overlay to drag or resize it. The font scales with the window. Lock it again to click through.

## Bilingual lyrics

The overlay shows the original above the Chinese translation. Musebase prefers existing Chinese translations. **Use API translation** is on by default. It sends lines that still need translation to the selected service.

<details>
<summary>Translation options and lyric sources</summary>

MyMemory and the unofficial Google Translate web option work without an API key. Turn API translation off to use only existing and cached translations.

Musebase searches LRCLIB, NetEase, Kugou and QQ Music. Use **Search lyrics** to preview a different version. The tray controls shift the lyrics in 0.5-second steps.

[Translation settings](docs/img/translation.png) · [Appearance settings](docs/img/appearance.png)

</details>

## Simplified Chinese

Chinese lyrics can appear in Simplified Chinese without changing the saved lyrics or their timing. To see the original script, turn off **Display Chinese lyrics in Simplified Chinese** under **Settings → Translation**.

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="docs/img/compare.webp">
  <img src="docs/img/demo.gif" width="100%" alt="Traditional and Simplified Chinese display for Lo Ta-yu’s 你的样子">
</picture>

## About this edition

I use Spotify and wanted desktop lyrics like the ones I was used to in Chinese music apps. I picked [Musebase](https://github.com/countnine/musebase) because I liked using it. This fork focuses on Spotify listeners who prefer Simplified Chinese.

The upstream project provides the overlay, editing, search and translation. This edition improves the Simplified Chinese interface, prefers existing Chinese translations and adds script conversion and a keyless Google Translate option.

<details>
<summary>Development and demo notes</summary>

The opening animation uses a simulated Spotify window on a Windows 11 desktop. Musebase renders the overlay with original sample lyrics. The second animation demonstrates script conversion on Lo Ta-yu’s *你的样子*.

[Build instructions (Chinese)](https://github.com/BrickAZ/musebase/blob/v0.24.0/WINDOWS-ZH.md) · [Translation guide](TRANSLATING.en.md)

```powershell
git clone --branch v0.24.0 --single-branch https://github.com/BrickAZ/musebase.git
cd musebase
dotnet build src/Musebase.Windows -p:MusebaseEdition=Installed
dotnet test tests/Musebase.Core.Tests
```

</details>

## License

Musebase for Windows is licensed under the **[Mozilla Public License 2.0](LICENSE)** (MPL-2.0).

It is based on [LyricsX](https://github.com/ddddxxx/LyricsX) and
[LyricsKit](https://github.com/ddddxxx/LyricsKit) by **ddddxxx** (both MPL-2.0) — the
lyrics-parsing and lyrics-search logic in `src/Musebase.Core` is ported from LyricsKit.
Files ported from LyricsKit remain governed by the MPL-2.0, and their provenance is noted
in each file's header comment.
