# 作業計画書ツール - C# WinForms アプリ

## 動作環境

- Windows 10 / 11
- .NET 8.0 SDK（無料）: https://dotnet.microsoft.com/download/dotnet/8.0

## セットアップ手順

### 1. .NET 8 SDK をインストール
上記URLからWindows x64インストーラーをダウンロードして実行。

### 2. ビルド & 実行

```cmd
cd WorkPlanApp
dotnet run --project WorkPlanApp
```

または Visual Studio 2022 で `WorkPlanApp.sln` を開いて F5 実行。

### 3. リリースビルド（単一EXEとして配布）

```cmd
cd WorkPlanApp
dotnet publish WorkPlanApp -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

`publish\WorkPlanApp.exe` を配布すれば .NET なしで動作します。

---

## 使い方

### ホーム画面
- **新規作成** → 空白の計画書を作成
- **テンプレート読み込み** → ファイル選択ダイアログでJSONを選択

### 編集画面（タブ構成）
1. **DC情報** - 局舎名・日時・作業者・承認者・作業概要など
2. **チェックリスト** - 持ち物を品名と数量で登録
3. **作業手順** - 番号付きで手順を入力
4. **ラック情報** - ラック番号・名称・メモ＋写真アップロード
5. **デバイス情報** - デバイス名・型番・IP・メモ＋写真

### 写真注釈
- 「写真追加」ボタンでJPG/PNG等をアップロード
- 「注釈」ボタンで注釈ツールが開く
  - ✏ ペン / ➡ 矢印 / ⬜ 矩形 / T テキスト
  - 色・太さの変更、Undo対応

### テンプレート保存
- 「💾 テンプレート保存」で名前を付けてJSON保存
- 保存先: `%APPDATA%\WorkPlanApp\Templates\`
- ホーム画面から読み込み・削除が可能

### PDF出力
- 「📄 PDF出力」で保存先を選択してA4 PDF生成
- 「👁 プレビュー」でPDFを一時生成してすぐ閲覧

---

## 使用ライブラリ

| ライブラリ | 用途 | ライセンス |
|---|---|---|
| QuestPDF 2024.3.4 | PDF生成 | Community（無料） |
| Newtonsoft.Json 13.0.3 | テンプレートJSON保存 | MIT |

---

## プロジェクト構成

```
WorkPlanApp/
├── WorkPlanApp.sln
└── WorkPlanApp/
    ├── WorkPlanApp.csproj
    ├── Program.cs              # エントリーポイント
    ├── Models/
    │   └── WorkPlanModels.cs   # データモデル
    ├── Forms/
    │   ├── HomeForm.cs         # ホーム画面
    │   ├── EditorForm.cs       # 編集画面（メイン）
    │   ├── AnnotationForm.cs   # 写真注釈ツール
    │   └── InputDialog.cs      # 入力ダイアログ
    └── Services/
        ├── TemplateService.cs  # テンプレート保存/読込
        └── PdfExportService.cs # QuestPDF PDF生成
```
