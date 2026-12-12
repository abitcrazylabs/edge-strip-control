<h1><img src=".github/assets/icon.png" width="64" height="64" alt="" align="absmiddle"> EdgeStripControl for Corsair XENEON EDGE</h1>

**비공식 · 포터블 · 설치 불필요 · 약 800 KB**

[English](README.md) | [繁體中文](README.zh-Hant.md) | [简体中文](README.zh-Hans.md) | [日本語](README.ja.md) | **한국어**

iCUE 없이 Corsair XENEON EDGE 디스플레이를 제어하는 Windows 시스템 트레이 도구입니다.
독립적인 커뮤니티 프로젝트이며, Corsair가 만들거나 승인한 제품이 아닙니다.

[![Latest release](https://img.shields.io/github/v/release/abitcrazylabs/edge-strip-control?include_prereleases&sort=semver)](https://github.com/abitcrazylabs/edge-strip-control/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![CI](https://github.com/abitcrazylabs/edge-strip-control/actions/workflows/ci.yml/badge.svg)](https://github.com/abitcrazylabs/edge-strip-control/actions/workflows/ci.yml)
[![OpenSSF Best Practices](https://www.bestpractices.dev/projects/18061/badge)](https://www.bestpractices.dev/projects/18061)

- **포터블 소프트웨어**: 설치, 관리자 권한, 백그라운드 서비스가 필요 없습니다. 파일은 두 개뿐이며 합쳐서 약 800 KB입니다. 제거하려면 폴더와 설정을 삭제하면 됩니다(아래 "제거" 참조).
- **인터넷에 전혀 연결하지 않음**: 원격 분석도, 자동 업데이트도 없습니다.
- **무료 오픈 소스**(MIT): 계정이 필요 없습니다.

<p>
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset=".github/assets/main-display-dark.png">
    <img src=".github/assets/main-display-light.png" width="400" align="top" alt="Display">
  </picture>
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset=".github/assets/main-settings-dark.png">
    <img src=".github/assets/main-settings-light.png" width="400" align="top" alt="Settings">
  </picture>
</p>

## 호환성

Corsair XENEON EDGE(14.5인치 터치 디스플레이, USB ID `1B1C:1D0D`) **전용**입니다. 다른 모니터나 Corsair의 다른 제품은 지원하지 않으며, 앱은 이를 무시합니다.

## 기능

- **화면 켜기/끄기**: 트레이 메뉴나 기본 창에서 조작합니다.
- **밝기, 대비, 백라이트, RGB 색상** 슬라이더.
- **프리셋**: 기본 제공 프리셋 8개, 사용자 프리셋 최대 20개, "연결 시 값"(디스플레이가 연결될 때 읽은 값).
- **터치 제스처로 화면 끄기**(끌 수 있음): 기본값은 XENEON EDGE에서 다섯 손가락으로 아래로 쓸기입니다. 손가락 수(3–5개)와 방향을 선택할 수 있습니다. XENEON EDGE의 터치스크린만 사용하며, 터치한 한 대만 끕니다.
- **터치 매핑 확인**: XENEON EDGE의 터치 입력이 다른 모니터에 매핑되어 있으면 알려 주고, Windows 터치 매핑 도구를 한 번에 열 수 있습니다.
- **트레이 아이콘으로 상태 표시**: 연결됨, 화면 꺼짐, 연결 중, 연결 안 됨, 오류. 작업 표시줄의 밝기에 맞춰 색이 바뀝니다.
- **적용 방식**: 수동 적용(기본값) 또는 1, 2, 3초 후 자동 적용.
- **Windows 시작 시 실행**(선택 사항, 기본값 꺼짐).
- **절전 및 최대 절전 모드 지원**: PC가 깨어나면 다시 연결하여 현재 값을 읽습니다. 디스플레이 설정을 임의로 바꾸지 않습니다.
- **라이트, 다크 또는 시스템 테마**; 글자 크기 작게/보통/크게; 모니터별 DPI 지원.
- **5개 언어**: English, 繁體中文, 简体中文, 日本語, 한국어. 번역 수정은 Issue로 알려 주세요.

<!-- Screenshots will be added before the first release. -->

## 다운로드 및 실행

**공식 다운로드**: 유일한 공식 출처는 이 저장소(`abitcrazylabs/edge-strip-control`)의 [Releases 페이지](https://github.com/abitcrazylabs/edge-strip-control/releases)입니다. 다른 웹사이트의 파일, 재업로드, 수정 버전(포크)은 ABITCRAZY LABS가 만들거나 확인한 것이 아니며 바이러스나 트로이 목마 같은 악성 코드가 포함되어 있을 수 있습니다. 다른 곳에서 받은 버전에 대해 작성자는 어떠한 책임도 지지 않습니다. 실행하기 전에 반드시 다운로드를 확인하세요(아래 "다운로드 확인" 참조).

1. [Releases](https://github.com/abitcrazylabs/edge-strip-control/releases)에서 `EdgeStripControl-<버전>.zip`을 다운로드합니다.
2. 선택 사항: 다운로드한 파일을 확인합니다(아래 "다운로드 확인" 참조).
3. zip을 원하는 폴더(예: `C:\Tools\EdgeStripControl`)에 압축 해제합니다.
   **두 파일**을 같은 폴더에 두어야 합니다:
   - `EdgeStripControl.exe`
   - `EdgeStripControl.exe.config`(고DPI 모니터에서 글자를 선명하게 표시하는 데 필요합니다. 없으면 앱이 자동으로 다시 만듭니다)
4. `EdgeStripControl.exe`를 실행하면 시스템 트레이에 나타납니다. 아이콘을 왼쪽 클릭하면 기본 창이, 오른쪽 클릭하면 메뉴가 열립니다.

**Windows SmartScreen**: RC(릴리스 후보) 버전은 아직 코드 서명이 되어 있지 않아 "Windows의 PC 보호" 메시지가 나타날 수 있습니다. "추가 정보"를 클릭한 다음 "실행"을 클릭하세요. 코드 서명은 1.0.0 버전부터 적용할 예정입니다.

**업데이트**: 트레이 메뉴나 "정보"에서 "업데이트 확인"을 사용합니다. 브라우저에서 Releases 페이지를 여는 것뿐입니다. 새 zip을 다운로드하여 두 파일을 교체하세요.

**제거**: "설정"에서 "Windows 시작 시 실행"을 끄고, 트레이 메뉴에서 앱을 종료한 다음, 앱 폴더와 `%APPDATA%\EdgeStripControl`을 삭제합니다.

## 요구 사항

- Windows 11(테스트 완료). Windows 10(버전 1903 이상)에서도 작동할 것으로 예상되지만 테스트하지 않았습니다. 문제가 있으면 알려 주세요.
- USB로 연결된 Corsair XENEON EDGE
- **화면 켜기/끄기**: HDMI 또는 USB-C(DisplayPort) 영상 연결과 DDC/CI가 필요합니다. 없어도 다른 기능은 사용할 수 있습니다.
- 설치할 것이 없습니다. .NET Framework 4.8은 Windows에 포함되어 있습니다.

## 보안 및 개인정보

| | |
|---|---|
| **네트워크 연결 없음** | 앱에는 네트워크 코드가 없습니다. 네트워크 API는 빌드 시 금지되어 사용하면 빌드가 실패합니다. "업데이트 확인"은 브라우저에서 Releases 페이지를 여는 것뿐입니다. |
| **개인정보 없음** | 어떤 데이터도 수집하거나 전송하지 않습니다. 일련번호는 저장하지 않으며, 여러 대를 구분하기 위해 되돌릴 수 없는 해시 값만 로컬에 보관합니다. |
| **데이터는 한곳에** | 설정과 오류 로그는 `%APPDATA%\EdgeStripControl\`에 있습니다. 오류 로그는 기본적으로 켜져 있고, 예기치 않은 오류만 기록하며, 당일분(최대 1,000줄)만 보관하고 경로와 일련번호를 가립니다. |
| **표준 사용자 권한** | 관리자 권한이 필요 없으며 `HKLM`에 쓰지 않습니다. 레지스트리 쓰기는 `HKCU`의 "Windows 시작 시 실행" 항목뿐이며, 이 설정을 켜거나 끌 때만 씁니다. |
| **실행 시 서드파티 코드 없음** | .NET Framework와 Windows 기본 API만 사용합니다. 플러그인과 스크립트가 없고, 실행 중에 코드를 불러오지 않습니다. |
| **하드웨어 안전** | 승인된 디스플레이 명령만 값의 범위를 확인한 뒤 보냅니다. 펌웨어 업데이트와 초기화는 구현하지 않습니다. 디스플레이가 연결되거나 PC가 깨어날 때 값을 읽고, 설정을 바꿀 때만 씁니다. |
| **빌드할 때마다 검사** | 금지 API 분석기, .NET 보안 분석기(경고를 오류로 처리), 취약한 패키지 검사, 비밀 정보 검사. 이 저장소에서는 CodeQL 코드 검사도 실행합니다. |

취약점 신고 방법은 [SECURITY.md](SECURITY.md)(영어)를 참조하세요.

### 다운로드 확인

모든 릴리스는 이 저장소의 GitHub Actions에서 빌드됩니다. 릴리스 페이지에 zip의 **SHA-256**과 **VirusTotal** 보고서가 있습니다.

PowerShell에서 SHA-256을 확인합니다:

```powershell
Get-FileHash .\EdgeStripControl-<버전>.zip -Algorithm SHA256
```

[GitHub CLI](https://cli.github.com/)로 빌드 출처 증명(zip이 이 저장소의 workflow로 빌드되었다는 증명)을 확인합니다:

```powershell
gh attestation verify .\EdgeStripControl-<버전>.zip --repo abitcrazylabs/edge-strip-control
```

## Code signing policy

코드 서명 정책(영어)은 [README.md](README.md#code-signing-policy)를 참조하세요.

## iCUE

EdgeStripControl은 기본적인 디스플레이 제어를 제공하므로 iCUE 없이도 XENEON EDGE를 사용할 수 있습니다. iCUE와 함께 실행하는 경우는 테스트하지 않았습니다. 두 프로그램이 같은 디스플레이를 동시에 제어하면 서로 영향을 줄 수 있습니다. EdgeStripControl이 디스플레이에 액세스할 수 없으면 iCUE가 실행 중인지 확인하고, iCUE를 종료한 후 다시 시도하도록 안내합니다. iCUE를 직접 종료하지는 않습니다.

## XENEON EDGE는 한 번에 한 대

앱은 여러 대의 XENEON EDGE를 고려해 설계되었지만, 현재는 **한 대만** 제어합니다. 여러 대가 연결되어 있으면 첫 번째(#1)만 제어하고 나머지는 제어하지 않는다고 알려 줍니다. 두 번째 기기로 실제 테스트를 마친 후 여러 대 지원을 켤 예정입니다.

## 문제 해결

- **트레이 아이콘이 "연결 안 됨"으로 표시됨**: USB 케이블을 확인하세요. 디스플레이를 연결하면 자동으로 연결됩니다. "장치 오류"로 표시되면 트레이 메뉴에서 "다시 연결"을 선택하세요.
- **화면 켜기/끄기를 사용할 수 없음**: 현재 영상 연결에서 DDC/CI를 사용할 수 없습니다. 영상 케이블(HDMI 또는 DisplayPort를 지원하는 USB-C)이 연결되어 있는지 확인하세요.
- **터치가 다른 모니터에 입력됨**: "설정"을 열고 "터치 매핑" 옆의 "조정…"을 클릭합니다.
- **문제 신고용 진단 정보**: "정보"를 열고 <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>`</kbd>를 누르면 기본 창에 읽기 전용 "진단" 탭이 나타납니다. 아무것도 전송하지 않으며, 표시된 내용을 Issue에 첨부할 수 있습니다.

## 지원

EdgeStripControl은 여가 시간에 관리하는 무료 오픈 소스 프로젝트로, "있는 그대로" 제공되며 어떠한 보증도 하지 않습니다([MIT 라이선스](LICENSE) 참조).

- 버그 신고는 [Issues](https://github.com/abitcrazylabs/edge-strip-control/issues)에서 환영합니다. 수정은 가능한 범위에서 진행하며 응답 시간은 보장하지 않습니다.
- 기능 요청은 검토할 수 있지만 구현을 약속하지는 않습니다.
- 공식 또는 개인 지원은 제공하지 않습니다. Corsair는 이 앱을 지원하지 않으므로 이 앱에 대해 Corsair에 문의하지 마세요.

## 릴리스 기록

[CHANGELOG.md](CHANGELOG.md)(영어)를 참조하세요.

## 감사의 말

XENEON EDGE의 통신 방식을 문서화한 다음 MIT 라이선스 프로젝트에 감사드립니다:

- [Corsair-Labs/XENEON-EDGE-Tuner-Console](https://github.com/Corsair-Labs/XENEON-EDGE-Tuner-Console)
- [lunetics/corsair-xeneon-edge-ctl](https://github.com/lunetics/corsair-xeneon-edge-ctl)

EdgeStripControl은 처음부터 새로 작성되었으며 이 프로젝트들의 코드를 포함하지 않습니다.

## 라이선스

[MIT](LICENSE) © ABITCRAZY LABS

## 면책 조항

이 프로젝트는 비공식 커뮤니티 프로젝트로, Corsair와 관련이 없으며 Corsair의 승인이나 지원을 받지 않았습니다.
CORSAIR, iCUE, XENEON은 CORSAIR MEMORY, Inc.의 상표입니다. 사용에 따른 책임은 사용자에게 있습니다. 작성자는 하드웨어, 데이터 또는 시스템에 대한 어떠한 손상에도 책임지지 않습니다. 다른 사람이 배포한 수정 버전이나 복사본에도 이 면책 조항이 적용됩니다.
