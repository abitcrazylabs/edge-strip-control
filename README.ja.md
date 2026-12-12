<h1><img src=".github/assets/icon.png" width="64" height="64" alt="" align="absmiddle"> EdgeStripControl for Corsair XENEON EDGE</h1>

**非公式 · ポータブル · インストール不要 · 約 800 KB**

[English](README.md) | [繁體中文](README.zh-Hant.md) | [简体中文](README.zh-Hans.md) | **日本語** | [한국어](README.ko.md)

iCUE を使わずに Corsair XENEON EDGE ディスプレイを操作できる、Windows のシステム トレイ ツールです。
これは独立したコミュニティ プロジェクトであり、Corsair が作成または承認したものではありません。

[![Latest release](https://img.shields.io/github/v/release/abitcrazylabs/edge-strip-control?include_prereleases&sort=semver)](https://github.com/abitcrazylabs/edge-strip-control/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![CI](https://github.com/abitcrazylabs/edge-strip-control/actions/workflows/ci.yml/badge.svg)](https://github.com/abitcrazylabs/edge-strip-control/actions/workflows/ci.yml)
[![OpenSSF Best Practices](https://www.bestpractices.dev/projects/18061/badge)](https://www.bestpractices.dev/projects/18061)

- **ポータブル ソフトウェア**：インストール不要、管理者権限不要、バックグラウンド サービスなし。ファイルは 2 つだけで、合計約 800 KB です。削除するときは、フォルダーと設定を削除するだけです（下の「削除」を参照）。
- **インターネットに一切接続しません**：テレメトリも自動更新もありません。
- **無料・オープンソース**（MIT）：アカウント不要です。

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

## 対応機種

Corsair XENEON EDGE（14.5 インチ タッチ ディスプレイ、USB ID `1B1C:1D0D`）**専用**です。他のモニターや Corsair の他の製品には対応しておらず、アプリはそれらを無視します。

## 機能

- **画面のオン／オフ**：トレイ メニューまたはメイン ウィンドウから操作できます。
- **明るさ、コントラスト、バックライト、RGB カラー**のスライダー。
- **プリセット**：8 個の内蔵プリセット、最大 20 個のユーザー プリセット、「接続時の値」（ディスプレイ接続時に読み取った値）。
- **タッチ ジェスチャーで画面をオフ**（オフにすることも可能）：既定は XENEON EDGE 上での 5 本指の下スワイプです。指の本数（3～5 本）と方向を選べます。XENEON EDGE のタッチ スクリーンだけを使い、タッチした 1 台だけをオフにします。
- **タッチの割り当てチェック**：XENEON EDGE のタッチ入力が別のモニターに割り当てられているときに通知し、Windows のタッチ割り当てツールをワンクリックで開けます。
- **トレイ アイコンで状態を表示**：接続済み、画面オフ、接続中、未接続、エラー。タスク バーの明暗に合わせて色が変わります。
- **適用方法**：手動で適用（既定）、または 1、2、3 秒後に自動で適用。
- **Windows 起動時に開始**（任意、既定はオフ）。
- **スリープと休止状態に対応**：PC の復帰後に再接続して現在の値を読み取ります。ディスプレイの設定を勝手に変更することはありません。
- **ライト、ダーク、システム設定に合わせる**のテーマ；文字サイズ 小／中／大；モニターごとの DPI に対応。
- **5 言語**：English、繁體中文、简体中文、日本語、한국어。翻訳の修正は Issue でお知らせください。

<!-- Screenshots will be added before the first release. -->

## ダウンロードと実行

**公式のダウンロード元**：公式の入手先は、このリポジトリ（`abitcrazylabs/edge-strip-control`）の [Releases ページ](https://github.com/abitcrazylabs/edge-strip-control/releases) だけです。他のサイトにあるファイル、再アップロード、改変版（フォーク）は ABITCRAZY LABS が作成・確認したものではなく、ウイルスやトロイの木馬などのマルウェアを含む可能性があります。他の入手先から得たバージョンについて、作者は一切責任を負いません。実行する前に必ずダウンロードを検証してください（下の「ダウンロードの検証」を参照）。

1. [Releases](https://github.com/abitcrazylabs/edge-strip-control/releases) から `EdgeStripControl-<バージョン>.zip` をダウンロードします。
2. 任意：ダウンロードしたファイルを検証します（下の「ダウンロードの検証」を参照）。
3. zip を任意のフォルダー（例：`C:\Tools\EdgeStripControl`）に展開します。
   **2 つのファイル**を同じフォルダーに置いてください：
   - `EdgeStripControl.exe`
   - `EdgeStripControl.exe.config`（高 DPI モニターで文字をくっきり表示するために必要です。見つからない場合はアプリが自動で作成し直します）
4. `EdgeStripControl.exe` を実行すると、システム トレイに表示されます。アイコンを左クリックでメイン ウィンドウ、右クリックでメニューを開きます。

**Windows SmartScreen**：RC（リリース候補）版はまだコード署名されていないため、「Windows によって PC が保護されました」と表示される場合があります。「詳細情報」をクリックし、「実行」をクリックしてください。コード署名はバージョン 1.0.0 から予定しています。

**更新**：トレイ メニューまたは「バージョン情報」の「更新を確認」を使います。ブラウザーで Releases ページを開くだけです。新しい zip をダウンロードし、2 つのファイルを置き換えてください。

**削除**：「設定」で「Windows 起動時に開始」をオフにし、トレイ メニューからアプリを終了してから、アプリのフォルダーと `%APPDATA%\EdgeStripControl` を削除します。

## 動作環境

- Windows 11（動作確認済み）。Windows 10（バージョン 1903 以降）でも動作する見込みですが未検証です。問題があればお知らせください。
- USB で接続した Corsair XENEON EDGE
- **画面のオン／オフ**には、HDMI または USB-C（DisplayPort）による映像接続と DDC/CI が必要です。ない場合も、その他の機能は使えます。
- インストールは不要です。.NET Framework 4.8 は Windows に含まれています。

## セキュリティとプライバシー

| | |
|---|---|
| **ネットワーク接続なし** | アプリにネットワーク コードは含まれていません。ネットワーク API はビルド時に禁止されており、使用するとビルドが失敗します。「更新を確認」はブラウザーで Releases ページを開くだけです。 |
| **個人データなし** | データを収集・送信しません。シリアル番号は保存せず、複数台を区別するためにローカルで元に戻せないハッシュ値だけを保持します。 |
| **データは 1 か所に** | 設定とエラー ログは `%APPDATA%\EdgeStripControl\` にあります。エラー ログは既定でオンで、予期しないエラーだけを記録し、当日分（最大 1,000 行）のみ保持し、パスとシリアル番号を伏せ字にします。 |
| **標準ユーザー権限** | 管理者権限は不要で、`HKLM` には書き込みません。レジストリへの書き込みは `HKCU` の「Windows 起動時に開始」だけで、その設定を切り替えたときにのみ行います。 |
| **実行時にサードパーティ コードなし** | .NET Framework と Windows の組み込み API だけを使います。プラグインやスクリプトはなく、実行時にコードを読み込みません。 |
| **ハードウェアの安全** | 承認済みのディスプレイ コマンドだけを、値の範囲を確認して送信します。ファームウェア更新と初期化は実装しません。値はディスプレイの接続時と PC の復帰時に読み取り、設定を変更したときだけ書き込みます。 |
| **ビルドごとにチェック** | 禁止 API アナライザー、.NET セキュリティ アナライザー（警告をエラーとして扱う）、脆弱なパッケージのチェック、シークレット スキャン。このリポジトリでは CodeQL コード スキャンも実行しています。 |

脆弱性の報告方法は [SECURITY.md](SECURITY.md)（英語）をご覧ください。

### ダウンロードの検証

各リリースは、このリポジトリの GitHub Actions でビルドされています。リリース ページには、zip の **SHA-256** と **VirusTotal** のレポートが記載されています。

PowerShell で SHA-256 を確認します：

```powershell
Get-FileHash .\EdgeStripControl-<バージョン>.zip -Algorithm SHA256
```

[GitHub CLI](https://cli.github.com/) でビルドの来歴（zip がこのリポジトリの workflow でビルドされた証明）を確認します：

```powershell
gh attestation verify .\EdgeStripControl-<バージョン>.zip --repo abitcrazylabs/edge-strip-control
```

## Code signing policy

コード署名ポリシー（英語）は [README.md](README.md#code-signing-policy) をご覧ください。

## iCUE

EdgeStripControl は基本的なディスプレイ操作を提供するため、iCUE がなくても XENEON EDGE を使えます。iCUE との同時実行はテストしていません。2 つのプログラムが同じディスプレイを同時に操作すると、互いに影響する可能性があります。EdgeStripControl がディスプレイにアクセスできない場合は、iCUE が実行中かどうかを確認し、iCUE を終了してから再試行するよう提案します。iCUE を自動で終了することはありません。

## XENEON EDGE は 1 台ずつ

アプリは複数台の XENEON EDGE を想定して設計されていますが、現在は **1 台だけ** を操作します。複数台が接続されている場合は 1 台目（#1）だけを操作し、他の台が操作対象外であることを通知します。2 台目での実機テストが完了してから、複数台への対応を有効にします。

## トラブルシューティング

- **トレイ アイコンが「未接続」になる**：USB ケーブルを確認してください。ディスプレイを接続すると自動で接続します。「デバイス エラー」と表示される場合は、トレイ メニューの「再接続」を選んでください。
- **画面のオン／オフが使えない**：現在の映像接続では DDC/CI を使えません。映像ケーブル（HDMI、または DisplayPort 対応の USB-C）が接続されているか確認してください。
- **タッチが別のモニターに反応する**：「設定」を開き、「タッチの割り当て」の横の「調整…」をクリックします。
- **不具合報告用の診断情報**：「バージョン情報」を開いて <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>`</kbd> を押すと、メイン ウィンドウに読み取り専用の「診断」タブが表示されます。何も送信しません。表示内容を Issue に添付できます。

## サポート

EdgeStripControl は空き時間に保守している無料のオープンソース プロジェクトで、「現状のまま」提供され、いかなる保証もありません（[MIT ライセンス](LICENSE) を参照）。

- 不具合の報告は [Issues](https://github.com/abitcrazylabs/edge-strip-control/issues) で歓迎します。修正はできる範囲で行い、回答期限は保証しません。
- 機能の要望は検討することがありますが、実装はお約束できません。
- 公式または個人的なサポートは提供していません。Corsair は本アプリをサポートしていないため、本アプリについて Corsair に問い合わせないでください。

## リリース履歴

[CHANGELOG.md](CHANGELOG.md)（英語）をご覧ください。

## 謝辞

XENEON EDGE の通信方法を記録している、次の MIT ライセンスのプロジェクトに感謝します：

- [Corsair-Labs/XENEON-EDGE-Tuner-Console](https://github.com/Corsair-Labs/XENEON-EDGE-Tuner-Console)
- [lunetics/corsair-xeneon-edge-ctl](https://github.com/lunetics/corsair-xeneon-edge-ctl)

EdgeStripControl は一から書かれており、これらのプロジェクトのコードは含まれていません。

## ライセンス

[MIT](LICENSE) © ABITCRAZY LABS

## 免責事項

これは非公式のコミュニティ プロジェクトであり、Corsair とは関係がなく、Corsair による承認やサポートも受けていません。
CORSAIR、iCUE、XENEON は CORSAIR MEMORY, Inc. の商標です。ご利用は自己責任でお願いします。作者は、ハードウェア、データ、システムへのいかなる損害についても責任を負いません。他者が配布する改変版や複製にも、この免責事項が適用されます。
