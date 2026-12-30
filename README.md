<div align="center">

<img src="docs/img/icon.png" width="88" alt="Musebase 图标">

<h1>Musebase 桌面歌词</h1>

<b>Windows 实时双语歌词，随歌声逐字高亮</b>

<b>简体中文</b> · <a href="README.en.md">English</a> · <a href="README.ko.md">한국어</a>

<img src="docs/img/demo.gif" width="480" alt="Musebase 原版的双语桌面歌词演示">

<a href="https://github.com/BrickAZ/musebase/tree/personal"><b>中文增强版源码</b></a> · <a href="https://github.com/countnine/musebase/releases/latest"><b>下载上游原版</b></a> · <a href="https://countnine.github.io/musebase-home/">原版演示</a>

</div>

用 Spotify、Apple Music 等播放器听歌时，Musebase 会自动查找歌词，在桌面悬浮窗里同步显示原文和译文。

BrickAZ 在 [`personal` 分支](https://github.com/BrickAZ/musebase/tree/personal) 维护中文增强版，目前需要[从源码运行](#运行中文增强版)。上方的下载链接指向 [countnine/musebase](https://github.com/countnine/musebase) 发布的原版，不含下列改动。

## 中文增强版改了什么

- **简体中文界面**　补全了托盘菜单、翻译引擎选项、浏览器歌词页面和设置备份提示的中文翻译。
- **优先使用现成译文**　把译文语言设为 `ZH` 后，Musebase 会优先采用歌词自带的中文翻译。中文歌中单独成行的外语歌词也可以翻译。
- **繁体歌词转简体**　默认以简体显示繁体中文歌词和译文，保留原始歌词。想看繁体时，在「设置 → 翻译」里取消勾选「将歌词中的繁体中文转换为简体中文」。
- **Google 网页翻译**　新增无需 API 密钥的 Google 翻译选项，使用非官方网页接口。原有的 Google Cloud Translation 仍可单独选择。

## 运行中文增强版

在 Windows 上安装 Git 和 .NET 8 SDK，打开 PowerShell，执行以下命令。

```powershell
git clone --branch personal --single-branch https://github.com/BrickAZ/musebase.git
cd musebase
dotnet run --project src/Musebase.Windows
```

启动后，在任务栏右侧找到绿色的 **M** 图标。如果没看到，点击 `^` 展开隐藏图标。

1. **把菜单切换为中文**　右键点击 **M**，打开「设置 → 常规 → 显示语言」，选择「简体中文」。英文界面下对应「Settings → General → Display language」。
2. **让歌词显示中文译文**　在「设置 → 翻译」里把「译文语言」设为 `ZH`，然后保存。
3. **播放一首歌**　匹配到的歌词会出现在桌面下方。想在不播放音乐的情况下预览效果，启动时可改用 `dotnet run --project src/Musebase.Windows -- --demo`。

## 下载上游原版

如果想直接安装，可以在 [上游发布页](https://github.com/countnine/musebase/releases/latest) 的 **Assets** 下选择 Windows 版本。支持 Windows 10 2004（20H1）及以上版本和 Windows 11，安装包和便携包均自带 .NET 运行时。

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

### 播放器、歌词来源与外观

- **播放识别**　通过 Windows 系统媒体传输控件（SMTC）跟踪 Spotify、Apple Music 等播放器。把鼠标移到歌词上，可以切换上一首、下一首，或暂停和继续播放。
- **歌词搜索**　同时搜索 LRCLIB、网易云音乐、酷狗音乐和 QQ 音乐，合并结果并按质量排序。可在「设置 → 来源」中单独开关各个歌词来源。
- **逐字高亮**　有逐字时间轴时，歌词会随歌声逐字变色。只有每行的开始时间时，按行切换。
- **悬浮窗外观**　在「设置 → 外观」里调整字体、颜色、描边、背景和淡入淡出效果。悬浮窗可置顶，也能在全屏、暂停或鼠标悬停时自动隐藏。

### 机器翻译与缓存

缺少目标语言的译文时，Musebase 默认使用 **MyMemory**，无需 API 密钥。可以在「设置 → 翻译」中改用 [DeepL](https://www.deepl.com/pro-api)、[Google Cloud Translation](https://cloud.google.com/translate)、LibreTranslate、OpenRouter 或 Anthropic Claude。根据所选引擎填写 API 密钥、服务地址或模型名称。

- **翻译失败时**　可开启「所选引擎失败时自动改用免费翻译」，让 MyMemory 接收待翻译的歌词。此选项默认关闭。
- **使用大语言模型时**　如果模型合并了几行歌词，导致返回行数与原文不符，这批歌词会只显示原文，以免译文与歌声错位。
- **再次播放时**　歌词和译文缓存在本机的 SQLite 数据库里，离线也能查看。取消勾选托盘菜单中的「使用 API 翻译」后，已有译文仍会显示。
- **密钥保存**　Windows 版使用系统的 DPAPI 加密保存 API 密钥。使用统计默认关闭，详见[使用统计说明](TELEMETRY.md)。

### 多台设备共用歌词

如果你有自己的歌词服务器，在「设置 → 来源」中填写服务器地址和令牌，就能让多台设备共用歌词和译文，减少重复搜索和翻译。留空即可单机使用。

[歌词服务器使用指南（韩文）](docs/lyrics-server-guide.md) · [安装与部署（韩文）](src/Musebase.Server/deploy/README.md)

## 参与翻译

Windows 版提供 19 种界面语言。默认跟随系统语言，缺少对应翻译时会显示英文。

要改进中文增强版的翻译，可以对照 [英文原文](https://github.com/BrickAZ/musebase/blob/personal/src/Musebase.Windows/i18n/en.json) 修改 [简体中文语言文件](https://github.com/BrickAZ/musebase/blob/personal/src/Musebase.Windows/i18n/zh-Hans.json)。请保留键名和 `{value}` 等占位符。更多说明见[英文翻译指南](TRANSLATING.en.md)或[韩文翻译指南](TRANSLATING.md)。

## 构建与测试

在仓库根目录执行以下命令。

```powershell
dotnet build src/Musebase.Windows
dotnet test tests/Musebase.Core.Tests
```

### 项目结构

- `src/Musebase.Core/` 负责 LRC 解析、歌词搜索与排序、翻译和缓存。
- `src/Musebase.Engine/` 管理播放状态、歌词同步与界面状态。
- `src/Musebase.Windows/` 是 WPF 桌面应用，包含播放器识别、悬浮窗、托盘、设置和多语言界面。
- `src/Musebase.Browser/` 在浏览器中显示歌词。
- `src/Musebase.Server/` 提供多台设备共用的歌词服务。
- `contracts/` 定义跨平台共享的数据格式，如 `PlaybackViewState`。
- `tools/` 存放辅助工具，包括用 DeepL 生成初始译文的 `mt-bootstrap.ps1`。
- `spikes/` 存放播放识别、悬浮窗和歌词搜索的技术验证代码。

安装包制作和自动更新流程见[发布指南（韩文）](RELEASING.md)。

## 许可与致谢

Musebase 是 macOS 应用 [LyricsX](https://github.com/ddddxxx/LyricsX) 的 Windows 原生重写版，采用 [Mozilla 公共许可证 2.0](LICENSE)（MPL-2.0）。

感谢 [countnine](https://github.com/countnine/musebase) 维护原项目，以及 **ddddxxx** 开发的 LyricsX 和 [LyricsKit](https://github.com/ddddxxx/LyricsKit)。这两个项目均采用 MPL-2.0。`src/Musebase.Core` 中的歌词解析与搜索逻辑移植自 LyricsKit，相关文件继续遵循 MPL-2.0，来源见各文件头部注释。
