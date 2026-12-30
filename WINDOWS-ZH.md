# Musebase 中文增强版的 Windows 构建

安装版与便携版均为 Windows x64 自包含包。中文增强版沿用 Musebase 的图标，采用单独的包标识和用户数据目录。面向用户的使用说明见 [使用说明](packaging/zh/使用说明.txt)。

在 Windows 上使用 .NET 8 SDK、PowerShell 7.2 或更高版本和 Git。使用发布提交的干净检出目录。若从源码压缩包构建，先将解压后的源码保存为一个本地 Git 提交，打包工具会按该提交导出对应源码。

~~~powershell
dotnet tool install vpk --version 1.2.0 --tool-path "$env:TEMP\musebase-vpk"
.\scripts\package-zh.ps1 -Vpk "$env:TEMP\musebase-vpk\vpk.exe"
~~~

单独运行中文增强版可执行以下命令。

~~~powershell
dotnet run --project src/Musebase.Windows -p:MusebaseEdition=Installed
~~~

- Installed 使用 Musebase.ZH 包名，配置保存在当前用户的 LocalAppData\BrickAZ\Musebase.ZH 中。只向 BrickAZ/musebase 的正式发布页查询版本。
- Portable 使用独立的进程通信标识，不注册登录启动、不检查更新。解压至可写目录后运行 Musebase.ZH.exe，用户数据位于同目录的 Profile 文件夹。
- 两种构建均包含 OpenCC、录音版本匹配、多源校对、横版播放器和简体中文界面，不编译上游使用统计客户端。
- 提供无声的双语演示。退出同版本程序后运行 Musebase.ZH.exe --demo 即可查看。
- 脚本会先运行测试，再构建两个版本。Releases 下的版本目录包含安装包、便携包、对应源码和 SHA-256。Velopack 的更新源文件另存于脚本输出的 updates 目录。
- 发布更新时请配套提供同次生成的 releases.win.json 和完整 nupkg，保留其文件名。脚本只在本机打包，不签名、不发布。
- 原项目的 RELEASING.md 和 scripts/publish.ps1 描述上游部署方式。构建本分支的中文发行包时请使用本页命令。
