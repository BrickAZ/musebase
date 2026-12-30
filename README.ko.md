<div align="center">

<a href="README.md">简体中文</a>　·　<a href="README.en.md">English</a>　·　<b>한국어</b>

<p><img src="docs/img/icon.png" width="68" alt="Musebase"></p>

<h1>Musebase 중국어 간체 개선판</h1>

<p><b>Spotify로 음악을 듣는 중국어 간체 사용자를 위한 데스크톱 가사</b><br>
가사와 글꼴을 직접 바꾸고, 원문과 자동 번역된 중국어 가사를 함께 보세요.</p>

<p>
  <img src="docs/img/windows.svg" alt="Windows 10 (2004+) / 11">
  <a href="https://github.com/BrickAZ/musebase/tree/personal"><img src="docs/img/branch.svg" alt="personal 0.23.1"></a>
  <a href="LICENSE"><img src="docs/img/license.svg" alt="MPL 2.0"></a>
</p>

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="docs/img/desktop.webp">
  <img src="docs/img/desktop.gif" width="100%" alt="Windows 11 바탕 화면의 Spotify 재생 예시와 Musebase가 글자별로 강조하는 원문 및 중국어 간체 번역.">
</picture>

<a href="#시작하기"><b>시작하기</b></a> · <a href="#가사-편집">가사 편집</a> · <a href="#이중-언어-가사">이중 언어 가사</a> · <a href="#간체로-표시">간체로 표시</a>

</div>

## 시작하기

Musebase를 실행하고 Spotify 데스크톱 앱에서 노래를 재생하세요. Spotify 창을 최소화해도 바탕 화면에 가사가 남습니다. 글자별 시간 정보가 있으면 노래에 맞춰 글자가 차례로 강조됩니다.

**현재 중국어 간체 개선판은 소스에서 직접 실행할 수 있습니다.** 별도 설치 파일도 배포할 예정입니다. 원본 프로젝트의 설치 파일에는 이 버전의 변경 사항이 포함되어 있지 않습니다.

<details>
<summary><b>Windows에서 실행하고 Spotify 선택하기</b></summary>

Windows 10 버전 2004 이상 또는 Windows 11에서 Git과 .NET 8 SDK를 설치한 뒤 PowerShell에서 다음 명령으로 [personal 브랜치](https://github.com/BrickAZ/musebase/tree/personal)를 실행하세요.

```powershell
git clone --branch personal --single-branch https://github.com/BrickAZ/musebase.git
cd musebase
dotnet run --project src/Musebase.Windows
```

시스템 트레이의 초록색 **M** 아이콘을 우클릭해 설정을 엽니다. Spotify에서 노래를 재생한 뒤 ‘소스 → 선호 음악 앱’에서 **Spotify**만 선택하세요. ‘번역’ 탭에서 번역 언어를 `ZH`로 설정하세요.

</details>

## 가사 편집

트레이 메뉴의 **현재 가사 편집**에서 ‘간편 보기’를 켜고 언어를 고르면 원문과 번역을 직접 수정할 수 있습니다. 줄 앞의 시간 태그를 그대로 두면 글자별 시간 정보와 다른 언어의 번역도 유지됩니다.

<img src="docs/img/custom.webp" width="100%" alt="01:12의 시간 정보는 유지하면서 번역과 가사 스타일을 바꾼 예시">

<details>
<summary>첫 화면에 나온 번역을 수정한 예시</summary>

`[01:12.000]`의 번역을 ‘远处的灯塔闪了两下’에서 ‘灯塔朝我眨了两下眼’으로 바꿨습니다. 전체 보기에서 시간 태그를 수정하거나 트레이 메뉴에서 `.lrc` 파일로 내보낼 수 있습니다.

<img src="docs/img/editor.png" width="582" alt="Musebase 가사 편집기에서 01:12의 중국어 번역을 수정한 화면">

</details>

**가사 꾸미기**　‘설정 → 오버레이 스타일’에서 글꼴, 외곽선, 배경과 원문·번역·강조 색을 바꿀 수 있습니다. 잠금을 풀고 창을 옮기거나 크기를 조절하면 글자 크기도 바뀝니다. 다시 잠그면 가사 아래에 있는 창을 클릭할 수 있습니다.

## 이중 언어 가사

원문 아래에 중국어 번역이 함께 표시됩니다. 가사 제공처의 중국어 번역을 먼저 사용하고, ‘API 번역 사용’을 켜면 번역이 없는 부분을 선택한 번역 서비스로 보냅니다.

<details>
<summary>번역 설정과 가사 검색</summary>

MyMemory와 Google 번역의 비공식 웹 인터페이스는 API 키 없이 사용할 수 있습니다. API 번역을 꺼도 기존 번역과 캐시된 번역은 표시됩니다.

LRCLIB, NetEase, Kugou, QQ Music에서 가사를 검색합니다. 트레이 메뉴에서 다른 버전의 가사를 미리 보고 선택하거나 가사 싱크를 0.5초 단위로 조절할 수 있습니다.

[번역 설정](docs/img/translation.png) · [가사 모양 설정](docs/img/appearance.png)

</details>

## 간체로 표시

저장된 원문과 시간 정보는 그대로 두고 화면에 표시되는 번체 가사를 간체로 바꿉니다. 원문을 보려면 ‘설정 → 번역’에서 ‘중국어 가사를 간체자로 표시’를 끄세요.

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="docs/img/compare.webp">
  <img src="docs/img/demo.gif" width="100%" alt="뤄다유의 你的样子 가사를 번체와 간체로 표시한 모습">
</picture>

## 이 버전을 만든 이유

Spotify로 음악을 들으면서 중국 음악 앱에서 익숙하게 쓰던 데스크톱 가사 기능이 그리웠습니다. [Musebase](https://github.com/countnine/musebase)가 쓰기 편해서 이 프로젝트를 선택했습니다. 이 버전은 저처럼 중국어 간체로 가사를 읽는 Spotify 사용자를 위해 만들었습니다.

원본의 가사 오버레이, 편집, 검색, 번역 기능을 그대로 사용합니다. 중국어 간체 인터페이스를 다듬고 기존 중국어 번역을 우선 사용하도록 했습니다. 번체를 간체로 표시하는 기능과 API 키가 필요 없는 Google 번역 옵션도 추가했습니다.

<details>
<summary>개발 및 데모 안내</summary>

첫 애니메이션은 Windows 11 바탕 화면에 Spotify 재생 창을 예시로 구성하고 Musebase의 실제 가사 표시 기능으로 직접 쓴 예시 가사를 보여 줍니다. 두 번째 애니메이션은 뤄다유의 《你的样子》로 번체와 간체를 비교합니다.

[번역 가이드](TRANSLATING.md) · [사용 통계](TELEMETRY.md) · [배포 가이드](RELEASING.md)

```powershell
dotnet build src/Musebase.Windows
dotnet test tests/Musebase.Core.Tests
```

</details>

## 라이선스

Musebase for Windows는 **[Mozilla Public License 2.0](LICENSE)**(MPL-2.0)로 배포됩니다.

**ddddxxx**의 [LyricsX](https://github.com/ddddxxx/LyricsX)와
[LyricsKit](https://github.com/ddddxxx/LyricsKit)(둘 다 MPL-2.0)을 기반으로 합니다 —
`src/Musebase.Core`의 가사 파싱·검색 로직은 LyricsKit에서 포팅했으며, 포팅된 파일은
MPL-2.0을 그대로 따릅니다(각 파일 헤더에 출처 표기).
