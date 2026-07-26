# 調査依頼品管理アプリ 開発設計書

## 1. 文書情報

| 項目 | 内容 |
|---|---|
| 対象システム | 調査依頼品管理アプリ |
| 対象OS | Windows 11 |
| アプリ形態 | スタンドアロンデスクトップアプリ |
| UI | C# / WPF |
| データベース | SQLite（端末内ローカルファイル） |
| 作成日 | 2026-07-25 |
| 入力資料 | `spec.md`、同梱されている7つのサンプル／テンプレートExcel |
| 文書文字コード | UTF-8 |

本書は、要件定義書を実装可能な単位へ具体化した基本設計・内部設計の統合文書である。要件定義書に明記されていない点は、「設計上の決定」または「要確認事項」として区別する。

## 2. 対象範囲

### 2.1 対象機能

- 不良品調査案件の進捗管理
- 調査依頼品の受領・在庫・返却・廃棄状況管理
- 営業担当者マスターの登録・修正
- アイテムマスターの登録・修正
- 案件一覧および調査依頼品処理一覧のExcel出力
- ExcelファイルからSQLiteへの全件置換インポート
- ローカルデータのバックアップ、ログ、入力エラー表示

### 2.2 対象外

- ネットワーク共有、複数端末からの同時利用
- ユーザー認証、権限管理
- LTDとの自動通信、メール送受信
- Excelファイルの同時共同編集
- クラウド同期

## 3. 設計方針

### 3.1 基本方針

1. UIと業務処理を分離するためMVVMを採用する。
2. データアクセスはRepositoryを介し、画面からSQLやEF Coreを直接操作しない。
3. 日付計算、状態表示、Excel行色などの業務ルールはService層へ集約する。
4. 入力検証は画面側で即時表示し、DB側の制約でも不正値を拒否する。
5. Excel取込は全処理を1トランザクションで実施し、途中失敗時に元データを保持する。
6. Excel出力はMicrosoft Excelが端末にインストールされていなくても動作する構成とする。
7. 端末ローカル利用を前提とし、DBファイル、ログ、バックアップをユーザープロファイル配下へ保存する。

### 3.2 採用技術

| 分類 | 採用技術 | 用途 |
|---|---|---|
| ランタイム | .NET 10 LTS | WPFアプリおよび取込CLI |
| UI | WPF / XAML | Windows 11デスクトップ画面 |
| MVVM | CommunityToolkit.Mvvm | ObservableProperty、Command、画面状態管理 |
| ORM | Entity Framework Core + Microsoft.EntityFrameworkCore.Sqlite | SQLiteアクセス、マイグレーション |
| Excel | ClosedXML | `.xlsx` 読込、テンプレート編集、セル書式設定、保存 |
| ログ | Microsoft.Extensions.Logging | ファイルログへ集約するための抽象化 |
| DI/設定 | Microsoft.Extensions.DependencyInjection / Configuration | 依存性注入、設定読込 |
| テスト | xUnit | 単体・結合テスト |

.NET 10は2028-11-14までサポートされるLTSとして選定する。WPFは.NETのWindowsデスクトップUIとして提供され、SQLite用EF CoreプロバイダーはMicrosoft.EntityFrameworkCore.Sqliteを使用する。参照先は「16. 参考資料」を参照。

NuGetパッケージのバージョンは、実装開始時点の.NET 10対応安定版で統一し、`Directory.Packages.props` で一元管理する。メジャーバージョンは.NET／EF Coreと揃える。

## 4. システム構成

```mermaid
flowchart LR
    U["利用者"] --> UI["WPF Views / ViewModels"]
    UI --> APP["Application Services"]
    APP --> DOM["Domain Rules / Validation"]
    APP --> REP["Repositories"]
    REP --> EF["EF Core SQLite Provider"]
    EF --> DB[("SQLite DB")]
    APP --> XLS["Excel Import / Export Service"]
    XLS --> XFILE["XLSX files"]
    CLI["Import CLI"] --> XLS
    CLI --> APP
```

### 4.1 ソリューション構成

```text
InvestigateMatters.sln
├─ src/
│  ├─ InvestigateMatters.Desktop/       WPF、View、ViewModel、DI起動処理
│  ├─ InvestigateMatters.Application/   ユースケース、DTO、Service Interface
│  ├─ InvestigateMatters.Domain/        Entity、値検証、業務ルール
│  ├─ InvestigateMatters.Infrastructure/EF Core、SQLite、Excel、ログ実装
│  └─ InvestigateMatters.ImportCli/     全件置換インポート用コンソール
├─ tests/
│  ├─ InvestigateMatters.Domain.Tests/
│  ├─ InvestigateMatters.Application.Tests/
│  └─ InvestigateMatters.Integration.Tests/
└─ assets/
   └─ matters_template.xlsx             ビルド時にアプリ配置先直下へコピー
```

依存方向は `Desktop/ImportCli -> Application -> Domain`、`Infrastructure -> Application/Domain` とする。DomainはWPF、EF Core、ClosedXMLへ依存しない。

### 4.2 実行時ディレクトリ

| 種別 | 既定パス |
|---|---|
| DB | `%LOCALAPPDATA%\InvestigateMatters\Data\investigate-matters.db` |
| 設定 | `%LOCALAPPDATA%\InvestigateMatters\Config\appsettings.json` |
| ログ | `%LOCALAPPDATA%\InvestigateMatters\Logs\app-yyyyMMdd.log` |
| バックアップ | `%LOCALAPPDATA%\InvestigateMatters\Backups\` |
| 案件テンプレート | アプリ配置先直下 `matters_template.xlsx` |
| Excel出力先 | 保存ダイアログで利用者が選択。初期フォルダーは「ドキュメント」 |

アプリ配置先は書込み不可の場合があるため、出力ファイルやDBは実行ファイルと同じ場所へ固定しない。

## 5. 画面設計

### 5.1 画面一覧

| ID | 画面名 | 形式 | 主な機能 |
|---|---|---|---|
| SCR-01 | メイン画面 | MainWindow | 2機能をタブで切替 |
| SCR-02 | 進捗管理状況一覧 | タブ | 案件検索、一覧、詳細起動、新規登録 |
| SCR-03 | 進捗管理状況詳細 | モーダルWindow | 案件の登録、表示、修正、Excel出力 |
| SCR-04 | 調査依頼品処理状況一覧 | タブ | 処理状況一覧、詳細起動、新規登録、Excel出力 |
| SCR-05 | 調査依頼品処理詳細 | モーダルWindow | 処理状況の登録、表示、修正 |
| SCR-06 | 営業担当者編集 | モーダルWindow | 営業担当者の登録、修正 |
| SCR-07 | アイテム編集 | モーダルWindow | アイテムの登録、修正 |

### 5.2 画面遷移

```mermaid
flowchart TD
    MAIN["SCR-01 メイン画面"] --> MLIST["SCR-02 進捗管理一覧タブ"]
    MAIN --> HLIST["SCR-04 依頼品処理一覧タブ"]
    MLIST --> MDETAIL["SCR-03 案件詳細"]
    HLIST --> HDETAIL["SCR-05 依頼品処理詳細"]
    MDETAIL --> SALES["SCR-06 営業担当者編集"]
    HDETAIL --> SALES
    MDETAIL --> ITEM["SCR-07 アイテム編集"]
    HDETAIL --> ITEM
```

詳細・マスター編集画面を閉じた後は、呼出元の候補一覧と表示一覧を再読込する。保存後は新規作成されたマスターを呼出元で自動選択する。

### 5.3 共通UI仕様

- 画面表示言語は日本語とする。
- 日付表示は `yyyy/MM/dd`、DB保存は `yyyy-MM-dd` とする。
- 日付入力はWPF `DatePicker` を使用し、原則としてカレンダー選択とする。
- 必須項目はラベル末尾に `*` を表示する。
- 入力エラーは対象コントロール直下に赤字表示し、エラーがある間は保存不可とする。
- 保存前に未保存変更を破棄して閉じる場合は確認ダイアログを表示する。
- 長時間処理中は進捗表示と二重実行防止を行う。
- 一覧の選択行は1行のみとし、ダブルクリックでも詳細画面を開けるようにする。
- 完了行の背景色は `#D3D3D3` とする。
- 一覧再読込後も、対象レコードが残っていれば選択状態を維持する。

### 5.4 SCR-02 進捗管理状況一覧

#### 表示項目

| 表示名 | 取得元 | 備考 |
|---|---|---|
| ID | investigateMatters.matterID | 数値 |
| 受付日 | investigateMatters.entryDate | `yyyy/MM/dd` |
| 営業担当 | salesPersons | `kanjiLast + 半角空白 + kanjiFirst` |
| 型番 | items.description | 文字列 |
| 完了／未完了 | investigateMatters.isClosed | `完了` / `未完了` |

#### 検索・並び順

- 初期表示は「未完了のみ」。
- 「すべて表示」と「未完了のみ」はラジオボタンで切り替える。
- 営業担当検索は、漢字氏名の部分一致で候補を最大20件表示する。候補選択後はIDで絞り込む。
- 型番検索は `items.description` の部分一致で候補を最大20件表示する。候補選択後はitemNumberで絞り込む。
- 状態、営業担当、型番の条件はAND結合する。
- 一覧は `entryDate DESC, matterID DESC` とする。
- 条件変更時は300ミリ秒のデバウンス後に再検索する。

#### 操作

- `新規登録`：空のSCR-03を開く。
- `詳細表示`：選択中の案件をSCR-03で開く。未選択時はボタンを無効化する。
- `更新`：現在条件で再読込する。

### 5.5 SCR-03 進捗管理状況詳細

| 画面項目 | DB項目 | 必須 | コントロール／制約 |
|---|---|---:|---|
| ID | matterID | 自動 | 新規時は未採番、保存後は読取専用 |
| 営業担当 | salesPerson | ○ | オートコンプリート選択 |
| ユーザー名 | customerName | ○ | TextBox、1～32文字 |
| Complaint Sheet No | complaintSheetNumber |  | TextBox、32文字以下 |
| TEC承認番号 | tecAcceptNumber |  | TextBox、32文字以下 |
| 依頼内容 | task |  | ComboBox、編集可能 |
| アイテム番号 | itemNumber | ○ | 7桁数字、候補選択 |
| 型番 | items.description | 自動 | 選択アイテムの型番を読取専用表示 |
| 受付日 | entryDate | ○ | DatePicker |
| 希望納期 | dueDate |  | DatePicker |
| 受領日 | receiveDate |  | DatePicker |
| 初動日 | firstActionDate |  | DatePicker |
| 初動内容 | firstAction |  | 複数行TextBox、128文字以下 |
| 現状 | situation |  | 複数行TextBox、128文字以下 |
| Complaint No | complaintNumber |  | 整数または空欄 |
| Complaint オープン日 | complaintOpenDate |  | DatePicker |
| LTD発送日 | LtdShippingDate |  | DatePicker |
| LTD回答日 | LtdAnswerDate |  | DatePicker |
| LTD回答 | LtdAnswer |  | 複数行TextBox、128文字以下 |
| 完了 | isClosed |  | CheckBox、初期値OFF |

依頼内容の標準候補は次の5値とする。

- 見解書作成
- 簡易資料作成
- 調査依頼
- Complaintオープン依頼
- その他

既存データに標準候補外または空白の値が存在しても表示・保存できるよう、ComboBoxは編集可能とする。ただし新規入力では候補選択を推奨表示する。

#### 営業担当選択

1. 入力文字列を漢字氏名およびカナ氏名へ部分一致検索する。
2. 候補には `山田 太郎（ヤマダ タロウ）` 形式で表示する。
3. 候補を選択した場合のみsalesPersonIDを確定する。
4. フォーカス離脱時に未確定文字列があり候補に完全一致しない場合、「営業担当者を新規登録しますか？」を表示する。
5. `はい` でSCR-06を新規モードで開き、保存後にその担当者を選択する。`いいえ` では入力欄へ戻す。

#### アイテム選択

1. itemNumber入力は半角数字のみ、最大7桁とする。
2. 入力値を先頭一致検索し、候補に `1000001 | SAMPLE-ITEM 001` 形式で表示する。
3. 7桁入力後も候補が存在しない場合、「アイテムを新規登録しますか？」を表示する。
4. `はい` でSCR-07を入力済みitemNumber付きで開き、保存後にそのアイテムを選択する。
5. 保存可能なitemNumberは `1000000`～`9999999` とする。

#### ボタン

- `保存`：検証後に新規登録または更新する。
- `閉じる`：変更があれば破棄確認を行う。
- `アイテム修正`：選択中アイテムをSCR-07で開く。
- `営業担当者修正`：選択中担当者をSCR-06で開く。
- `EXCEL出力`：全案件を案件一覧表へ出力する。未保存変更がある場合は保存を促す。

### 5.6 SCR-04 調査依頼品処理状況一覧

| 表示名 | 取得元 |
|---|---|
| ID | itemHandling.handlingID |
| 登録日 | itemHandling.entryDate |
| 受領日 | itemHandling.receiveDate |
| 営業担当 | salesPersonsの漢字氏名 |
| アイテム番号 | itemHandling.itemNumber |
| 型番 | items.description |
| 受領数 | itemHandling.receiveQty |
| AF 在庫数 | itemHandling.AfQty |
| 完了／未完了 | itemHandling.isClosedから表示変換 |

- 初期表示は「未完了のみ」、ラジオボタンで「すべて表示」へ変更できる。
- 一覧は `entryDate ASC, handlingID ASC` とする。
- 完了行を `#D3D3D3` で表示する。
- `新規登録`、`詳細表示`、`更新`、`EXCEL出力` ボタンを配置する。

### 5.7 SCR-05 調査依頼品処理詳細

| 画面項目 | DB項目 | 必須 | 制約 |
|---|---|---:|---|
| ID | handlingID | 自動 | 保存後読取専用 |
| 登録日 | entryDate | ○ | DatePicker |
| 受領日 | receiveDate |  | DatePicker |
| 営業担当 | salesPerson | ○ | SCR-03と同じ選択方式 |
| アイテム番号 | itemNumber | ○ | SCR-03と同じ選択方式 |
| 型番 | items.description | 自動 | 読取専用 |
| 受領数 | receiveQty |  | 0以上の整数、初期値0 |
| AF 在庫数 | AfQty |  | 0以上の整数、初期値0。AFは社内在庫拠点コード（AAから数えて6番目） |
| 完了 | isClosed |  | CheckBox、初期値OFF |
| 処理日 | handlingDate |  | DatePicker |
| 営業へ返却 | returnToSalesQty |  | 0以上の整数、初期値0 |
| 倉庫へ返却 | returnToWarehouseQty |  | 0以上の整数、初期値0 |
| LTDへ返却 | returnToLtdQty |  | 0以上の整数、初期値0 |
| スクラップ | scrapeQty |  | 0以上の整数、初期値0 |
| 処理内容 | handlingDetail |  | 複数行TextBox、256文字以下 |

受領数、AF在庫数、各返却数、スクラップ数の間には厳密な整合条件を設けず、数量間の警告も表示しない。

営業担当者・アイテムの新規登録、修正、候補検索はSCR-03と同じ共通コンポーネントを使用する。

### 5.8 SCR-06 営業担当者編集

| 項目 | 必須 | 制約 |
|---|---:|---|
| ID | 自動 | 新規時未採番、更新時読取専用 |
| 姓（漢字） | ○ | 1～32文字 |
| 名（漢字） | ○ | 1～32文字 |
| 姓（カナ） | ○ | 1～32文字 |
| 名（カナ） | ○ | 1～32文字 |

同一の漢字氏名が既に存在する場合は警告するが、同姓同名を考慮して保存は許可する。参照中の担当者は削除できない。要件に削除機能がないため、初期版では削除ボタンを設けない。

### 5.9 SCR-07 アイテム編集

| 項目 | 必須 | 制約 |
|---|---:|---|
| アイテム番号 | ○ | `1000000`～`9999999`、新規保存後は変更不可 |
| 型番 | ○ | 1～32文字、ASCIIの表示可能文字（半角空白を含む） |

型番の許容パターンは `^[\x20-\x7E]{1,32}$` とする。サンプルの `SAMPLE-ITEM 001` に半角空白が含まれるため、半角空白を許容する。参照中のアイテムは削除しない。

## 6. データベース設計

### 6.1 SQLite共通設定

- DBファイル作成時および接続時に `PRAGMA foreign_keys = ON` を有効化する。
- 日付は時刻を持たないISO 8601文字列 `yyyy-MM-dd` として保存し、C#では `DateOnly` / `DateOnly?` を使用する。
- 真偽値はSQLite INTEGERの `0/1` として保存する。
- 文字数はアプリ検証とCHECK制約の両方で保証する。
- 起動時にEF Core Migrationを適用する。適用前にDBバックアップを取得する。
- busy timeoutは5秒とし、アプリの二重起動を名前付きMutexで防止する。

### 6.2 DDL

```sql
CREATE TABLE salesPersons (
    salesPersonID INTEGER PRIMARY KEY,
    kanjiLast     TEXT NOT NULL CHECK(length(kanjiLast) BETWEEN 1 AND 32),
    kanjiFirst    TEXT NOT NULL CHECK(length(kanjiFirst) BETWEEN 1 AND 32),
    kanaLast      TEXT NOT NULL CHECK(length(kanaLast) BETWEEN 1 AND 32),
    kanaFirst     TEXT NOT NULL CHECK(length(kanaFirst) BETWEEN 1 AND 32)
);

CREATE TABLE items (
    itemNumber  INTEGER PRIMARY KEY CHECK(itemNumber BETWEEN 1000000 AND 9999999),
    description TEXT NOT NULL CHECK(length(description) BETWEEN 1 AND 32)
);

CREATE TABLE investigateMatters (
    matterID             INTEGER PRIMARY KEY,
    salesPerson          INTEGER NOT NULL,
    customerName         TEXT NOT NULL CHECK(length(customerName) BETWEEN 1 AND 32),
    complaintSheetNumber TEXT CHECK(complaintSheetNumber IS NULL OR length(complaintSheetNumber) <= 32),
    tecAcceptNumber      TEXT CHECK(tecAcceptNumber IS NULL OR length(tecAcceptNumber) <= 32),
    task                 TEXT CHECK(task IS NULL OR length(task) <= 32),
    itemNumber           INTEGER NOT NULL,
    entryDate            TEXT NOT NULL,
    dueDate              TEXT,
    receiveDate          TEXT,
    firstActionDate      TEXT,
    firstAction          TEXT CHECK(firstAction IS NULL OR length(firstAction) <= 128),
    situation            TEXT CHECK(situation IS NULL OR length(situation) <= 128),
    complaintNumber      INTEGER,
    complaintOpenDate    TEXT,
    LtdShippingDate      TEXT,
    LtdAnswerDate        TEXT,
    LtdAnswer            TEXT CHECK(LtdAnswer IS NULL OR length(LtdAnswer) <= 128),
    isClosed             INTEGER NOT NULL DEFAULT 0 CHECK(isClosed IN (0, 1)),
    FOREIGN KEY(salesPerson) REFERENCES salesPersons(salesPersonID)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    FOREIGN KEY(itemNumber) REFERENCES items(itemNumber)
        ON UPDATE RESTRICT ON DELETE RESTRICT
);

CREATE TABLE itemHandling (
    handlingID           INTEGER PRIMARY KEY,
    entryDate            TEXT NOT NULL,
    receiveDate          TEXT,
    salesPerson          INTEGER NOT NULL,
    itemNumber           INTEGER NOT NULL,
    receiveQty           INTEGER NOT NULL DEFAULT 0 CHECK(receiveQty >= 0),
    AfQty                INTEGER NOT NULL DEFAULT 0 CHECK(AfQty >= 0),
    isClosed             INTEGER NOT NULL DEFAULT 0 CHECK(isClosed IN (0, 1)),
    handlingDate         TEXT,
    returnToSalesQty     INTEGER NOT NULL DEFAULT 0 CHECK(returnToSalesQty >= 0),
    returnToWarehouseQty INTEGER NOT NULL DEFAULT 0 CHECK(returnToWarehouseQty >= 0),
    returnToLtdQty       INTEGER NOT NULL DEFAULT 0 CHECK(returnToLtdQty >= 0),
    scrapeQty            INTEGER NOT NULL DEFAULT 0 CHECK(scrapeQty >= 0),
    handlingDetail       TEXT CHECK(handlingDetail IS NULL OR length(handlingDetail) <= 256),
    FOREIGN KEY(salesPerson) REFERENCES salesPersons(salesPersonID)
        ON UPDATE RESTRICT ON DELETE RESTRICT,
    FOREIGN KEY(itemNumber) REFERENCES items(itemNumber)
        ON UPDATE RESTRICT ON DELETE RESTRICT
);

CREATE INDEX IX_investigateMatters_entryDate
    ON investigateMatters(entryDate, matterID);
CREATE INDEX IX_investigateMatters_isClosed_entryDate
    ON investigateMatters(isClosed, entryDate, matterID);
CREATE INDEX IX_investigateMatters_salesPerson
    ON investigateMatters(salesPerson);
CREATE INDEX IX_investigateMatters_itemNumber
    ON investigateMatters(itemNumber);
CREATE INDEX IX_itemHandling_entryDate
    ON itemHandling(entryDate, handlingID);
CREATE INDEX IX_itemHandling_isClosed_entryDate
    ON itemHandling(isClosed, entryDate, handlingID);
CREATE INDEX IX_itemHandling_salesPerson
    ON itemHandling(salesPerson);
CREATE INDEX IX_itemHandling_itemNumber
    ON itemHandling(itemNumber);
```

`INTEGER PRIMARY KEY` は通常登録時にSQLiteで採番する。Excel取込時は入力ファイルのIDを明示設定する。

### 6.3 C#エンティティ名

DB列名との互換性を維持しつつ、C#ではPascalCaseを用いる。

| DB | C# Entity | 主キー |
|---|---|---|
| salesPersons | SalesPerson | SalesPersonId |
| items | Item | ItemNumber |
| investigateMatters | InvestigateMatter | MatterId |
| itemHandling | ItemHandling | HandlingId |

ナビゲーションプロパティは `InvestigateMatter.SalesPerson`、`InvestigateMatter.Item`、`ItemHandling.SalesPerson`、`ItemHandling.Item` を定義する。

## 7. アプリケーションサービス設計

### 7.1 主なインターフェース

```csharp
public interface IInvestigateMatterService
{
    Task<IReadOnlyList<MatterListItemDto>> SearchAsync(
        MatterSearchCondition condition, CancellationToken cancellationToken);
    Task<MatterEditDto?> GetAsync(long matterId, CancellationToken cancellationToken);
    Task<long> SaveAsync(MatterEditDto dto, CancellationToken cancellationToken);
}

public interface IItemHandlingService
{
    Task<IReadOnlyList<ItemHandlingListItemDto>> SearchAsync(
        ItemHandlingSearchCondition condition, CancellationToken cancellationToken);
    Task<ItemHandlingEditDto?> GetAsync(long handlingId, CancellationToken cancellationToken);
    Task<long> SaveAsync(ItemHandlingEditDto dto, CancellationToken cancellationToken);
}

public interface IExcelExportService
{
    Task ExportMattersAsync(string outputPath, DateOnly today, CancellationToken cancellationToken);
    Task ExportItemHandlingAsync(string outputPath, CancellationToken cancellationToken);
}
```

### 7.2 保存処理

1. ViewModelで入力形式を検証する。
2. Application Serviceで必須・文字数・参照先存在を再検証する。
3. 新規時はINSERT、更新時は主キーで再取得してUPDATEする。
4. 1件の保存を1トランザクションで確定する。
5. 保存後に主キーを返し、詳細画面を更新モードへ切り替える。

要件に更新競合制御項目がないため、単一端末・単一プロセス前提で楽観ロック列は設けない。

### 7.3 日付計算

- `受領日より2W = receiveDate.AddDays(14)`
- `Complaint オープンより2M = complaintOpenDate.AddMonths(2)`
- `DateOnly.AddMonths(2)` により対象月に同日がない場合は月末へ丸める。
- 期限超過判定は `today > calculatedDate`。同日は超過としない。
- 元日付がNULLなら計算列も空欄とする。

## 8. Excel出力設計

### 8.1 共通仕様

- 出力形式は `.xlsx`。
- Excelアプリケーションを起動せずClosedXMLで生成する。
- データ順は原則 `entryDate ASC, ID ASC` とする。
- 日付セルには日付型を書き込み、表示形式を `yyyy-mm-dd` とする。
- フォントは游ゴシック11pt。
- 見出しを含むデータ範囲に細罫線を設定する。
- 一時ファイルへ保存した後、目的ファイルへ置換して中途半端なファイルを残さない。
- 出力先に同名ファイルが存在した場合は上書き確認を行う。
- 保存後に「保存先を開く」「フォルダーを開く」を選べる完了ダイアログを表示する。

### 8.2 案件一覧表

#### ファイル・シート

- テンプレート：アプリ配置先直下の `matters_template.xlsx`
- シート名：`案件リスト`
- 出力名：`案件一覧表_<年月日時刻>.xlsx`
- データ開始行：2行目
- ファイル名：`案件一覧表_yyyyMMddHHmmss.xlsx`

時刻は大文字の `HH`（24時間表記）を使用する。同名ファイルが存在する場合は、保存ダイアログで上書き確認または別名指定を行う。

#### 列マッピング

| 列 | 見出し | データ／計算 |
|---:|---|---|
| A | 番号 | matterID |
| B | 営業担当 | 漢字氏名 |
| C | ユーザー名 | customerName |
| D | Complaint Sheet No | complaintSheetNumber |
| E | TEC承認番号 | tecAcceptNumber |
| F | 依頼内容 | task |
| G | アイテム番号 | itemNumber |
| H | 型番 | items.description |
| I | 受付日 | entryDate |
| J | 希望納期 | dueDate |
| K | 受領日 | receiveDate |
| L | 受領日より2W | receiveDate + 14日 |
| M | 初動日 | firstActionDate |
| N | 初動内容 | firstAction |
| O | 現状 | situation |
| P | Complaint No | complaintNumber。ただしNULLまたは0は空白 |
| Q | Complaint オープン日 | complaintOpenDate |
| R | Complaint オープンより2M | complaintOpenDate + 2か月（月末丸め） |
| S | LTD発送日 | LtdShippingDate |
| T | LTD回答日 | LtdAnswerDate |
| U | LTD回答 | LtdAnswer |
| V | 完了／未完了 | `完了` / `未完了` |

#### 色付け優先順位

1. 基本は白背景。
2. `isClosed = false` かつtaskが `見解書作成` または `簡易資料作成` の行全体を `#3CB371` にする。
3. 2の行で、出力日がL列の日付を超過していればLセルのみ `#FFFF00` にする。
4. 2の行で、出力日がR列の日付を超過していればRセルのみ `#FFFF00` にする。
5. `isClosed = true` の行全体は `#D3D3D3` とし、灰色を最優先する。完了行には黄色を適用しない。

NULL日付は黄色判定の対象外とする。complaintOpenDateがNULLの場合、Q列とR列はいずれも空白とする。taskの比較は前後空白を除去した完全一致とし、標準候補外データには緑色を適用しない。

### 8.3 調査依頼品処理一覧表

要件には専用テンプレートが指定されていないため、`sample_itemHandling_output.xlsx` の見出し・列順・表示形式をコードで再現する。

- シート名：`Sheet1`
- 出力名：`調査依頼品処理一覧_yyyyMMddHHmmss.xlsx`
- データ開始行：2行目
- 完了行は `#D3D3D3` とする。

| 列 | 見出し | データ |
|---:|---|---|
| A | 番号 | handlingID |
| B | 登録日 | entryDate |
| C | 営業担当 | 漢字氏名 |
| D | アイテム番号 | itemNumber |
| E | 型番 | items.description |
| F | 受領日 | receiveDate |
| G | 受領数 | receiveQty |
| H | AF 在庫数 | AfQty |
| I | 完了／未完了 | `完了` / `未完了` |
| J | 処理日 | handlingDate |
| K | 営業へ返却 | returnToSalesQty |
| L | 倉庫へ返却 | returnToWarehouseQty |
| M | LTD へ返却 | returnToLtdQty |
| N | スクラップ | scrapeQty |
| O | 処理内容 | handlingDetail |

数量が0の場合の表示はサンプルに合わせて数値 `0` とする。元データが空欄として取り込まれた場合もDB既定値0へ正規化する。

## 9. Excel全件置換インポート設計

### 9.1 実行形式

デスクトップアプリとは別に `InvestigateMatters.ImportCli.exe` を提供する。例：

```powershell
InvestigateMatters.ImportCli.exe replace `
  --matters sample_matters_input.xlsx `
  --handling sample_itemHandling_input.xlsx `
  --sales-persons sample_salesPersons.xlsx `
  --items sample_items.xlsx
```

`--sales-persons` と `--items` は任意指定とし、省略時は既存マスターを使用する。案件・処理データが参照するIDがマスターに存在しない場合は処理全体を失敗させる。

### 9.2 入力シートと列

| ファイル | シート | 必須列数 | 先頭列～末尾列 |
|---|---|---:|---|
| sample_salesPersons形式 | salesPersons | 5 | salesPersonID～kanaFirst |
| sample_items形式 | items | 2 | itemNumber～description |
| sample_matters_input形式 | investigateMatters | 19 | matterID～isClosed |
| sample_itemHandling_input形式 | Sheet1 | 14 | handlingID～handlingDetail |

列は位置だけでなく見出し文字列も検証し、欠落、重複、順序違いをエラーとする。空行は読飛ばす。

### 9.3 置換処理

1. 引数、ファイル存在、拡張子、読取可否を検証する。
2. Excel全行をDTOへ読み込み、型・必須・文字数・重複IDを検証する。
3. DBバックアップを `BeforeImport_yyyyMMddHHmmss.db` として作成する。
4. DBトランザクションを開始する。
5. `itemHandling`、`investigateMatters` の順に既存データを削除する。
6. マスター指定がある場合、`salesPersons`、`items` の既存データを削除して入力値を登録する。
7. salesPersons、items、investigateMatters、itemHandlingの順に登録する。
8. 外部キー整合性と件数を検査する。
9. 成功時にコミットし、処理件数を表示する。失敗時はロールバックし、既存DBを維持する。

マスター指定がない場合は手順6～7のマスター登録を省略する。Excel検証エラーは最大100件まで、ファイル名・シート名・行番号・列名・値・理由を表示する。

### 9.4 型変換

- 日付：Excel日付セルまたは解釈可能な日付文字列を `DateOnly` へ変換する。
- 真偽値：Boolean、`0/1`、`TRUE/FALSE` を許容する。
- 空欄：任意項目（taskを含む）はNULL、数量は0、isClosedはfalseへ正規化する。
- ID／数量：小数を拒否し、整数のみ許容する。
- 文字列：セル表示値を使用し、前後空白を除去する。ただし説明文中の空白は保持する。

## 10. 入力検証・業務ルール

| ルールID | 対象 | ルール |
|---|---|---|
| VAL-001 | itemNumber | 7桁、1000000～9999999 |
| VAL-002 | 型番 | ASCII表示可能文字、1～32文字 |
| VAL-003 | 必須日付 | entryDateはNULL不可 |
| VAL-004 | 参照 | salesPerson、itemNumberは存在するマスターを選択 |
| VAL-005 | 数量 | itemHandlingの数量は0以上の整数 |
| VAL-006 | isClosed | false/trueのみ |
| VAL-007 | 文字数 | DB定義の最大長を超えない |
| VAL-008 | task | 新規入力候補は5値、既存の候補外値は許容 |
| VAL-009 | 期限色 | 今日が期限日を超えた場合だけ黄色 |
| VAL-010 | Excel取込 | 1件でもエラーがあれば全件ロールバック |

日付の前後関係は要件で必須条件が定義されていないため、`受領日 < 受付日` などは警告表示に留め、保存を禁止しない。

## 11. エラー処理・ログ

### 11.1 利用者向けエラー

| 状況 | 表示 |
|---|---|
| 入力不備 | 項目直下に修正方法を表示 |
| DB保存失敗 | 「保存できませんでした。ログ番号: ...」 |
| DBロック | 数秒後に再試行を案内 |
| テンプレート欠落 | 必要ファイルの配置先を表示し、出力を中止 |
| Excelが他プロセスで使用中 | 別名保存またはファイルを閉じるよう案内 |
| インポート不正 | 行・列・理由の一覧を表示し、DBは変更しない |

### 11.2 ログ項目

- 発生日時（ローカル時刻、ISO 8601）
- ログレベル
- 操作種別
- 対象主キー
- 成否、例外種別、スタックトレース
- 相関ID（画面操作／インポート単位）
- Excel入力／出力パス
- インポート件数、エラー件数

氏名、ユーザー名、自由記述欄などの業務データ本文は通常ログへ出力しない。

## 12. バックアップ・復旧

- アプリ終了時の自動バックアップは1日1回までとする。
- DBマイグレーション前と全件置換インポート前は必ずバックアップする。
- 自動バックアップは直近30世代を保持し、それより古いものを起動時に削除する。
- 復旧はアプリを終了した状態で、選択したバックアップをDBパスへ戻す保守手順とする。
- バックアップ作成後に `PRAGMA integrity_check` を実行し、異常時は処理を中止する。

## 13. 非機能設計

### 13.1 性能

- 一覧1,000件を2秒以内に初期表示することを目標とする。
- オートコンプリート候補は20件までとし、300ミリ秒デバウンスする。
- 一覧取得は必要列だけをDTOへ射影し、EF Coreの追跡を無効化する。
- Excel出力10,000件を60秒以内とすることを目標とし、UIスレッドをブロックしない。

### 13.2 可用性・保守性

- 例外によるアプリ全体終了を防ぐため、未処理例外をログへ記録し安全に終了する。
- DBスキーマ変更はEF Core Migrationのみで管理する。
- 設定値と接続文字列をコードへ直書きしない。
- 依存パッケージの更新はテスト後に同一ブランチで一括適用する。

### 13.3 セキュリティ

- DB、ログ、バックアップはユーザー専用のLocalAppData配下へ保存する。
- SQLはEF Coreまたはパラメーター化クエリのみを使用する。
- Excel数式インジェクション対策として、文字列値を数式として設定しない。先頭が `=`, `+`, `-`, `@` の自由入力は文字列セルとして明示する。
- 出力ファイルにマクロを含めない。

### 13.4 配布

- `win-x64` のself-contained配布を基本とする。
- インストーラーまたはMSIXに、WPF本体、ImportCli、テンプレート、ライセンス情報を含める。
- 初回起動時にデータディレクトリとDBを作成する。
- アプリ更新時に既存DBを上書きしない。

## 14. テスト設計

### 14.1 単体テスト

- itemNumberの境界値：999999、1000000、9999999、10000000
- 型番のASCII／全角／空白／32文字／33文字
- `receiveDate + 14日`
- 月末丸め：7/31 + 2か月 = 9/30、12/31 + 2か月 = 翌年2月末
- 期限当日、期限翌日の黄色判定
- 完了行が緑・黄色より優先して灰色になること
- task標準値、空白、標準外値
- 数量の0、正数、負数

### 14.2 DB結合テスト

- 新規採番、更新、外部キー違反
- 未完了フィルター
- 営業担当・型番検索のAND条件
- 進捗一覧の降順とその他一覧の昇順
- DBマイグレーションとバックアップ
- 取込失敗時のロールバック

### 14.3 Excelテスト

- 案件出力が22列、依頼品処理出力が15列であること
- 見出し、列順、シート名がサンプルと一致すること
- 日付が文字列ではなくExcel日付として格納されること
- フォント、罫線、灰色、緑色、黄色が所定のセルに設定されること
- NULL日付では計算列が空欄になること
- 7/31 + 2か月が9/30になること
- 0件時も見出しだけの有効なファイルを作成できること
- 出力ファイルをClosedXMLで再読込できること

### 14.4 UIテスト

- 初期タブ、初期ラジオボタンが正しいこと
- 候補選択なしでは参照IDが確定しないこと
- 未登録営業担当／アイテムの確認ダイアログと遷移
- マスター保存後に呼出元で自動選択されること
- 未保存変更の破棄確認
- 完了行の背景表示
- キーボード操作、Tab順、125%／150%表示スケールでのレイアウト

### 14.5 受入基準

1. `spec.md` 記載の必須機能が全て操作できる。
2. サンプル入力を取り込み、サンプル出力と同じ列・値・主要書式で出力できる。
3. 不正な取込で既存データが消失しない。
4. アプリを再起動しても保存データが保持される。
5. Excel未インストールのWindows 11端末で出力できる。

## 15. 要件トレーサビリティ

| 要件 | 設計箇所 |
|---|---|
| 進捗／処理状況のタブ切替 | 5.1、5.2 |
| 進捗一覧、降順、未完了初期表示 | 5.4 |
| 営業担当・型番候補検索 | 5.4、5.5 |
| 案件詳細、マスター新規／修正 | 5.5、5.8、5.9 |
| 日付カレンダー、完了チェック | 5.3、5.5 |
| task選択と既存値許容 | 5.5、10 |
| 案件Excel 22列・期限計算・色 | 8.1、8.2 |
| 依頼品処理一覧・詳細 | 5.6、5.7 |
| 依頼品処理Excel 15列 | 8.3 |
| ExcelからDBへ全件置換 | 9 |
| 4テーブル構造 | 6 |

## 16. 参考資料

- [.NET公式サポートポリシー](https://dotnet.microsoft.com/en-us/platform/support/policy)
- [WPF Desktop Guide](https://learn.microsoft.com/en-us/dotnet/desktop/)
- [WPF Overview](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/)
- [EF Core SQLite Provider](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/)
- [EF Core SQLite Limitations](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations)
- [MVVM Toolkit](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/)
- [ClosedXML Documentation](https://docs.closedxml.io/en/latest/)

## 17. 確定事項

| No. | 確認事項 | 確定内容 |
|---:|---|---|
| 1 | 案件Excelの時刻書式は `hh` か `HH` か | 24時間表記の `HH` |
| 2 | 調査依頼品処理Excelのファイル名 | `調査依頼品処理一覧_yyyyMMddHHmmss.xlsx`。鍵かっこは付けない |
| 3 | 調査依頼品処理一覧の並び順 | 登録日昇順、ID昇順 |
| 4 | 数量合計と受領数／AF在庫数の厳密な関係 | 整合条件および警告は設けない。AFは社内在庫拠点コード（AAから数えて6番目） |
| 5 | マスターも全件置換対象か | ファイル指定時のみ置換、未指定時は維持 |
| 6 | 削除機能の要否 | 初期版は物理削除UIなし |
| 7 | ExcelのDB値0を空欄表示にするか | 原則 `0` と表示。案件ExcelのComplaint Noだけは0を空白表示 |
| 8 | `Complaintオープン依頼` とNULL日付 | 通常登録するtaskは空白なし。インポート時のtask空欄は許容。complaintOpenDateがNULLなら同日セルと2か月後セルの両方を空白 |

上記は利用部門回答により確定した実装仕様である。

## 18. 推奨実装順序

1. ソリューション、DI、設定、ログの基盤作成
2. EF Coreモデル、Migration、Repository、DBテスト
3. マスター編集と共通オートコンプリート
4. 進捗管理一覧・詳細
5. 調査依頼品処理一覧・詳細
6. 案件Excel出力
7. 調査依頼品処理Excel出力
8. 全件置換ImportCli
9. バックアップ、例外処理、UI調整
10. 受入試験と配布パッケージ作成
