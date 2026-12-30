<div align="center">

<b>简体中文</b>　·　<a href="README.en.md">English</a>　·　<a href="README.ko.md">한국어</a>

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="docs/img/compare.webp">
  <img src="docs/img/demo.gif" width="100%" alt="Musebase 中文增强版 · 罗大佑《你的样子》歌词繁转简演示">
</picture>

<p>
  <a href="https://github.com/BrickAZ/musebase/tree/personal"><img src="docs/img/branch.svg" alt="中文增强版源码 · personal 0.23.1"></a>
  <img src="docs/img/windows.svg" alt="Windows 10 2004 及以上版本、Windows 11">
  <a href="LICENSE"><img src="docs/img/license.svg" alt="MPL 2.0"></a>
</p>

<a href="#运行中文增强版"><b>运行中文增强版</b></a>　·　<a href="#下载上游原版">下载上游原版</a>　·　<a href="docs/img/compare.webp">静态对照</a>

</div>

# Musebase 中文增强版

用 Spotify、Apple Music 或网页版 YouTube Music 听歌时，Musebase 会自动查找歌词，在 Windows 桌面上同步显示原文和译文。遇到繁体歌词，可以直接切换成简体，原文件保持不变。

## 繁体歌词怎么变成简体？

上图节选自罗大佑《你的样子》。打开繁转简后，**聽、傳、來、誰、聲** 会变成 **听、传、来、谁、声**，其余五个字留在原位。

1. 右键点击任务栏里的绿色 **M**，打开「设置 → 翻译」。
2. 勾选「将歌词中的繁体中文转换为简体中文」，点击「保存」。中文增强版默认已勾选。
3. 想看原来的繁体字，取消勾选并保存即可。转换在本机完成，无需翻译密钥。

<details>
<summary>查看中文版的「翻译」设置</summary>

<img src="docs/img/translation.png" width="460" alt="翻译设置页面底部已勾选「将歌词中的繁体中文转换为简体中文」">

</details>

动图使用中文增强版的实际转换结果和桌面歌词组件。金色标记和开关动画用于说明前后差别。

## 运行中文增强版

本仓库的 [`personal` 分支](https://github.com/BrickAZ/musebase/tree/personal) 包含中文增强功能，目前从源码运行。上游安装包不含这些改动。

在 Windows 10 2004（20H1）及以上版本或 Windows 11 上安装 Git 和 .NET 8 SDK，然后打开 PowerShell。

```powershell
git clone --branch personal --single-branch https://github.com/BrickAZ/musebase.git
cd musebase
dotnet run --project src/Musebase.Windows
```

启动后，在任务栏右侧找到绿色的 **M** 图标。如果没看到，点击 `^` 展开隐藏图标。

| 想要的效果 | 在哪里设置 |
| --- | --- |
| 菜单显示简体中文 | 在「设置 → 常规 → 显示语言」中选择「简体中文」。英文界面下对应「Settings → General → Display language」。 |
| 外语歌配上中文译文 | 在「设置 → 翻译」中把「译文语言」设为 `ZH`。优先使用歌词自带的中文翻译，缺少的行可以交给翻译引擎。 |
| 不填密钥也能翻译 | 在「翻译引擎」中选择 MyMemory 或「Google 翻译（无需 API 密钥）」。后者使用非官方网页接口，和 Google Cloud Translation 是两个独立选项。 |
| 歌词随歌声逐字变色 | 在「设置 → 外观」中勾选「逐字高亮」。歌词只有行时间轴时，按行切换。 |

<details>
<summary>查看「外观」设置和演示配色</summary>

<img src="docs/img/appearance.png" width="460" alt="外观设置中的字体、文字颜色、逐字高亮颜色和轮廓线宽">

演示选用 Microsoft YaHei UI，正文为 `#FFFFFF`，高亮为 `#FFD167`，描边为 `#071D35`，轮廓线宽为 2。

</details>

不播放音乐也能预览悬浮窗。退出已运行的 Musebase 后，在仓库目录执行 `dotnet run --project src/Musebase.Windows -- --demo`。这个命令会显示程序内置的演示字幕。

## 下载上游原版

如果想直接安装，请到 [countnine/musebase 发布页](https://github.com/countnine/musebase/releases/latest) 的 **Assets** 下选择 Windows 版本。两个版本都自带 .NET 运行时。

| 文件 | 使用方式 |
| --- | --- |
| `Musebase-win-Setup.exe` | 安装后可通过 Velopack 从 GitHub Releases 获取增量更新。 |
| `Musebase-win-Portable.zip` | 解压后运行 `Musebase.exe`，无需安装。 |

首次运行未签名的版本时，Windows SmartScreen 可能会提示风险。请先核对下载来源。

Musebase for Windows 原名 **LyricsX for Windows**。如果你还在使用 0.9.x 或更早的版本，请先退出旧版，再手动安装一次 Musebase。首次启动时，如果本机还没有 Musebase 数据目录，程序会自动迁移旧版的设置、缓存和已加密的 API 密钥。

## 桌面歌词怎么用

| 功能 | 操作方法 |
| --- | --- |
| 播放来源 | 右键点击 **M**，在「播放来源」里选择播放器。自动检测默认忽略浏览器，听网页版 YouTube Music 时可勾选「包括浏览器」。 |
| 更换歌词 | 选择「搜索歌词」，按歌名和歌手搜索，预览后点击「应用选定的歌词」。 |
| 调整同步 | 在托盘菜单里让歌词提前或延后，每次调整 0.5 秒，也可以重置偏移量。 |
| 移动缩放 | 把鼠标移到歌词上，点击锁形图标解锁。拖动窗口可以移动，拖动边框可以缩放，再次锁定后鼠标可穿透窗口。 |
| 编辑导出 | 选择「编辑当前歌词」修改原文和译文，保留逐字时间轴。选择「导出歌词」可另存为 `.lrc` 文件。 |
| 隐藏歌词 | 将当前歌曲标记为「无歌词」，下次播放时就不会再次显示错配的歌词。 |

<details>
<summary>播放器、歌词来源与悬浮窗</summary>

- **播放识别**　通过 Windows 系统媒体传输控件（SMTC）跟踪 Spotify、Apple Music 等播放器。把鼠标移到歌词上，可以切换上一首、下一首，或暂停和继续播放。
- **歌词搜索**　同时搜索 LRCLIB、网易云音乐、酷狗音乐和 QQ 音乐，合并结果并按质量排序。可在「设置 → 来源」中单独开关各个歌词来源。
- **悬浮窗外观**　在「设置 → 外观」里调整字体、颜色、描边、背景和淡入淡出效果。悬浮窗可置顶，也能在全屏、暂停或鼠标悬停时自动隐藏。

</details>

<details>
<summary>机器翻译、离线缓存与密钥</summary>

缺少目标语言的译文时，Musebase 默认使用 **MyMemory**，无需 API 密钥。可以在「设置 → 翻译」中改用 [DeepL](https://www.deepl.com/pro-api)、[Google Cloud Translation](https://cloud.google.com/translate)、LibreTranslate、OpenRouter 或 Anthropic Claude。根据所选引擎填写 API 密钥、服务地址或模型名称。

- **翻译失败时**　可开启「所选引擎失败时自动改用免费翻译」，让 MyMemory 接收待翻译的歌词。此选项默认关闭。
- **使用大语言模型时**　如果模型合并了几行歌词，导致返回行数与原文不符，这批歌词会只显示原文，以免译文与歌声错位。
- **再次播放时**　歌词和译文缓存在本机的 SQLite 数据库里，离线也能查看。取消勾选托盘菜单中的「使用 API 翻译」后，已有译文仍会显示。
- **密钥保存**　Windows 版使用系统的 DPAPI 加密保存 API 密钥。使用统计默认关闭，详见[使用统计说明](TELEMETRY.md)。

</details>

<details>
<summary>多台设备共用歌词</summary>

如果你有自己的歌词服务器，在「设置 → 来源」中填写服务器地址和令牌，就能让多台设备共用歌词和译文，减少重复搜索和翻译。留空即可单机使用。

[歌词服务器使用指南（韩文）](docs/lyrics-server-guide.md) · [安装与部署（韩文）](src/Musebase.Server/deploy/README.md)

</details>

## 参与项目

Windows 版提供 19 种界面语言。默认跟随系统语言，缺少对应翻译时会显示英文。

要改进中文增强版的翻译，可以对照 [英文原文](https://github.com/BrickAZ/musebase/blob/personal/src/Musebase.Windows/i18n/en.json) 修改 [简体中文语言文件](https://github.com/BrickAZ/musebase/blob/personal/src/Musebase.Windows/i18n/zh-Hans.json)。请保留键名和 `{value}` 等占位符。更多说明见[英文翻译指南](TRANSLATING.en.md)或[韩文翻译指南](TRANSLATING.md)。

<details>
<summary>构建、测试与项目结构</summary>

在仓库根目录执行以下命令。

```powershell
dotnet build src/Musebase.Windows
dotnet test tests/Musebase.Core.Tests
```

- `src/Musebase.Core/` 负责 LRC 解析、歌词搜索与排序、翻译和缓存。
- `src/Musebase.Engine/` 管理播放状态、歌词同步与界面状态。
- `src/Musebase.Windows/` 是 WPF 桌面应用，包含播放器识别、悬浮窗、托盘、设置和多语言界面。
- `src/Musebase.Browser/` 在浏览器中显示歌词。
- `src/Musebase.Server/` 提供多台设备共用的歌词服务。
- `contracts/` 定义跨平台共享的数据格式，如 `PlaybackViewState`。
- `tools/` 存放辅助工具，包括用 DeepL 生成初始译文的 `mt-bootstrap.ps1`。
- `spikes/` 存放播放识别、悬浮窗和歌词搜索的技术验证代码。

安装包制作和自动更新流程见[发布指南（韩文）](RELEASING.md)。

</details>

## 许可与致谢

Musebase 是 macOS 应用 [LyricsX](https://github.com/ddddxxx/LyricsX) 的 Windows 原生重写版，采用 [Mozilla 公共许可证 2.0](LICENSE)（MPL-2.0）。

感谢 [countnine](https://github.com/countnine/musebase) 维护原项目，以及 **ddddxxx** 开发的 LyricsX 和 [LyricsKit](https://github.com/ddddxxx/LyricsKit)。这两个项目均采用 MPL-2.0。`src/Musebase.Core` 中的歌词解析与搜索逻辑移植自 LyricsKit，相关文件继续遵循 MPL-2.0，来源见各文件头部注释。
