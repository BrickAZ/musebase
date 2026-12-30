<div align="center">

<b>简体中文</b>　·　<a href="README.en.md">English</a>　·　<a href="README.ko.md">한국어</a>

<p><img src="docs/img/icon.png" width="68" alt="Musebase"></p>

<h1>Musebase 中文增强版</h1>

<p><b>给 Spotify 加上你熟悉的桌面歌词</b><br>
自定义歌词内容和外观，外语歌自动翻译，原文和简体中文同步显示。</p>

<p>
  <a href="https://github.com/BrickAZ/musebase/releases/download/v0.24.0/Musebase-ZH-0.24.0-win-x64-Setup.exe"><img src="docs/img/get-installer-zh.svg" width="158" alt="下载安装版 · EXE · 91.9 MiB"></a>
  <a href="https://github.com/BrickAZ/musebase/releases/download/v0.24.0/Musebase-ZH-0.24.0-win-x64-Portable.zip"><img src="docs/img/get-portable-zh.svg" width="158" alt="下载便携版 · ZIP · 85.9 MiB"></a>
</p>

<p><a href="https://github.com/BrickAZ/musebase/releases/tag/v0.24.0">v0.24.0</a> · Windows 10 / 11 (x64) · <a href="https://github.com/BrickAZ/musebase/releases/download/v0.24.0/SHA256SUMS.txt">SHA-256</a></p>

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="docs/img/desktop.webp">
  <img src="docs/img/desktop.gif" width="100%" alt="Windows 11 桌面演示。Spotify 播放器为示意图，Musebase 悬浮窗逐字高亮英文歌词，下方同步显示简体中文译文。">
</picture>

<a href="#快速开始"><b>快速开始</b></a> · <a href="#自定义歌词">自定义歌词</a> · <a href="#双语歌词">双语歌词</a> · <a href="#繁体转简体">繁转简</a>

</div>

## 快速开始

支持 Windows 10 2004 及以上版本和 Windows 11（x64）。两个版本都自带 .NET 运行环境，选一个即可。

- [**安装版**](https://github.com/BrickAZ/musebase/releases/download/v0.24.0/Musebase-ZH-0.24.0-win-x64-Setup.exe)　适合日常使用。双击安装，从开始菜单打开，支持检查更新和开机启动。
- [**便携版**](https://github.com/BrickAZ/musebase/releases/download/v0.24.0/Musebase-ZH-0.24.0-win-x64-Portable.zip)　完整解压到可写目录，运行 `Musebase.ZH.exe`。设置和缓存保存在旁边的 `Profile` 文件夹里，升级时请保留它。

打开 Musebase，在 Spotify 桌面客户端放一首歌。即使把 Spotify 最小化，歌词也会留在桌面上。歌词带有逐字时间轴时，唱到哪里就亮到哪里。

<details>
<summary>首次运行、配置目录与文件校验</summary>

默认使用简体中文，歌词只跟随 Spotify。右键单击任务栏右侧的绿色 **M** 图标即可打开设置。图标可能收在 `^` 里。

- 「常规」可切换横版和方形迷你播放器。「来源 → 首选播放器」可调整跟随的应用。
- 安装版的设置和缓存位于 `%LOCALAPPDATA%\BrickAZ\Musebase.ZH`。两个版本与上游原版、预览版的配置互相独立。
- 本版未使用代码签名证书。可在 PowerShell 中执行以下命令，把结果与 [SHA-256 校验值](https://github.com/BrickAZ/musebase/releases/download/v0.24.0/SHA256SUMS.txt) 中对应的文件比对。

```powershell
Get-FileHash -Algorithm SHA256 .\Musebase-ZH-0.24.0-win-x64-Setup.exe
Get-FileHash -Algorithm SHA256 .\Musebase-ZH-0.24.0-win-x64-Portable.zip
```

</details>

## 自定义歌词

**改歌词内容**　发现错字，或者想把译文换成自己的说法？右键单击托盘图标，选择「编辑当前歌词」，勾选「简洁视图（原文和译文）」，选好语言就能直接改。

<img src="docs/img/custom.webp" width="100%" alt="同一句歌词从绿色高亮改成金色高亮，译文从「远处的灯塔闪了两下」改成「灯塔朝我眨了两下眼」，时间仍为 01:12">

改词时保留行首的时间标签，比如 `[01:12.000]`，保存后就能沿用这一行的逐字时间轴和其他语言的译文。

<details>
<summary>查看编辑器和歌词导出方法</summary>

<img src="docs/img/editor.png" width="582" alt="Musebase 简洁视图，第三行的中文译文改成了「灯塔朝我眨了两下眼」，时间标签仍为 01:12.000">

要改某一句的出现时间，可以在完整视图里编辑时间标签。想保存一份歌词文件，在托盘菜单中选择「导出歌词（.lrc）」。

</details>

**改歌词外观**　在「设置 → 外观」里选字体，分别调整原文、译文、逐字高亮和描边的颜色。解锁悬浮窗后，拖动窗口换位置，拖动边框调字号。重新锁定，就能透过歌词点击下面的窗口。

<details>
<summary>查看字体、颜色和背景设置</summary>

<img src="docs/img/appearance.png" width="460" alt="外观设置中的字体、原文颜色、逐字高亮、轮廓和背景选项">

</details>

## 双语歌词

听外语歌时，上一行是原文，下一行是中文。Musebase 优先用歌词源自带的中文翻译。「使用 API 翻译」默认开启，缺少译文的句子会发送给所选的翻译服务。可以在托盘菜单中关闭。

<details>
<summary>哪些翻译服务不用填密钥？</summary>

打开「设置 → 翻译」，将「译文语言」设为 `ZH`，选择 MyMemory 或「Google 翻译（无需 API 密钥）」。后者使用非官方网页接口。确认托盘菜单里的「使用 API 翻译」已勾选。

自动翻译会把需要翻译的歌词发送给所选服务。关闭后，歌词自带的译文和本地缓存的译文仍可显示。

<img src="docs/img/translation.png" width="460" alt="翻译设置中的译文语言、免密钥翻译引擎和繁转简开关">

</details>

## 繁体转简体

听罗大佑的《你的样子》时，歌词源里写的「聽、傳、來」可以直接显示成「听、传、来」。转换在本机完成，只影响显示，原歌词和时间轴都保留。

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="docs/img/compare.webp">
  <img src="docs/img/demo.gif" width="100%" alt="罗大佑《你的样子》繁体与简体歌词显示对比">
</picture>

中文增强版默认开启繁转简。想看繁体原文，取消勾选「设置 → 翻译 → 将歌词中的繁体中文转换为简体中文」即可。

## 常见问题

<details>
<summary>找到了同名歌曲，怎样换成 Spotify 正在播放的版本？</summary>

在托盘菜单里选择「搜索歌词」，输入歌名和艺人，预览后点击「应用选定的歌词」。可用的歌词源有 LRCLIB、网易云音乐、酷狗音乐和 QQ 音乐，在「设置 → 来源」中可以分别开关。更改歌词来源后需要重启 Musebase。

</details>

<details>
<summary>为什么歌词一整句切换，或者比歌声慢半拍？</summary>

在「设置 → 外观」中打开「逐字高亮」。逐字效果需要歌词源提供逐字时间轴，只有行时间轴时会按行同步。整首歌都慢半拍，可以在托盘菜单里点「歌词提前 0.5 秒」。歌词太快则选「歌词延后 0.5 秒」。

</details>

<details>
<summary>不打开 Spotify，能先看看桌面歌词吗？</summary>

可以。退出已运行的 Musebase，在 `Musebase.ZH.exe` 所在目录打开 PowerShell，执行 `.\Musebase.ZH.exe --demo`，就能预览内置示例。

</details>

## 为什么做这个版本

我用 Spotify 听歌，一直想要国内音乐软件那样的桌面歌词。选 Musebase 的原因很简单，它好用。

用久了，我遇到过一些 Bug，也发现它对中文的支持还不够。比如听华语歌时，常常找到的是繁体歌词，我自己看简体更舒服。

所以我动手改了 Musebase。这个版本只专注于一件事，让和我一样习惯看简体中文的人在 Spotify 上听歌更顺手。

—— 啊砖

<details>
<summary>中文增强版改了哪些地方？</summary>

- **原版已有**　桌面歌词、逐字高亮、歌词编辑、样式设置、多源搜索和自动翻译。
- **中文增强版**　完善简体中文界面，优先使用已有中文译文，增加本地繁转简和免密钥的 Google 翻译选项。
- **Spotify 歌词匹配**　结合歌手、专辑、版本和时长筛选歌词。不同来源的上下文吻合时，校对部分常见错字，保留主歌词的时间轴。

</details>

<details>
<summary>参与开发与演示说明</summary>

安装 Git 和 .NET 8 SDK 后，在 PowerShell 中获取本次发布的源码并运行测试。

```powershell
git clone --branch v0.24.0 --single-branch https://github.com/BrickAZ/musebase.git
cd musebase
dotnet build src/Musebase.Windows -p:MusebaseEdition=Installed
dotnet test tests/Musebase.Core.Tests
```

[中文增强版构建说明](https://github.com/BrickAZ/musebase/blob/v0.24.0/WINDOWS-ZH.md) · [简体中文语言文件](https://github.com/BrickAZ/musebase/blob/v0.24.0/src/Musebase.Windows/i18n/zh-Hans.json) · [翻译指南](TRANSLATING.en.md)

首图使用 Windows 11 默认壁纸、模拟的 Spotify 播放窗口和原创示例歌词。歌词由 Musebase 的 Windows 悬浮窗组件绘制。[静态预览](docs/img/desktop.webp) · [繁简对照](docs/img/compare.webp)

</details>

## 许可与致谢

中文增强版基于 [countnine/musebase](https://github.com/countnine/musebase)，遵循 [Mozilla 公共许可证 2.0](LICENSE)。感谢 countnine 维护原项目，感谢 ddddxxx 开发 [LyricsX](https://github.com/ddddxxx/LyricsX) 和 [LyricsKit](https://github.com/ddddxxx/LyricsKit)。歌词解析与搜索逻辑移植自 LyricsKit，相关文件保留 MPL-2.0 许可和来源说明。
