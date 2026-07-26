# InvestigateMatters

Windows 11向けの「調査依頼品管理」WPFデスクトップアプリです。

## 必要環境

- .NET 10 SDK
- Windows 11

Microsoft Excelがインストールされていない端末でもExcel入出力を実行できます。

## ビルドとテスト

```powershell
dotnet restore InvestigateMatters.slnx
dotnet build InvestigateMatters.slnx --no-restore
dotnet test InvestigateMatters.slnx --no-restore
```

## デスクトップアプリの起動

```powershell
dotnet run --project src\InvestigateMatters.Desktop
```

DBは初回起動時に次の場所へ作成されます。

```text
%LOCALAPPDATA%\InvestigateMatters\Data\investigate-matters.db
```

## サンプルデータの全件置換インポート

```powershell
dotnet run --project src\InvestigateMatters.ImportCli -- replace `
  --matters sample_matters_input.xlsx `
  --handling sample_itemHandling_input.xlsx `
  --sales-persons sample_salesPersons.xlsx `
  --items sample_items.xlsx
```

`--sales-persons` と `--items` を省略した場合は、既存のマスターを維持します。処理前にはDBバックアップが作成され、入力エラー時はトランザクションをロールバックします。

## 文書

- [開発設計書](development-design.md)
- [要件定義書](spec.md)
