using System.Globalization;
using ClosedXML.Excel;
using InvestigateMatters.Application;
using InvestigateMatters.Domain;
using Microsoft.EntityFrameworkCore;

namespace InvestigateMatters.Infrastructure;

public sealed class ExcelExportService(InvestigateDbContextFactory factory) : IExcelExportService
{
    private static readonly string[] MatterHeaders =
    [
        "番号", "営業担当", "ユーザー名", "Complaint Sheet No", "TEC承認番号", "依頼内容",
        "アイテム番号", "型番", "受付日", "希望納期", "受領日", "受領日より2W", "初動日",
        "初動内容", "現状", "Complaint No", "Complaint オープン日",
        "Complaint オープンより2M", "LTD発送日", "LTD回答日", "LTD回答", "完了／未完了",
    ];

    private static readonly string[] HandlingHeaders =
    [
        "番号", "登録日", "営業担当", "アイテム番号", "型番", "受領日", "受領数",
        "AF 在庫数", "完了／未完了", "処理日", "営業へ返却", "倉庫へ返却",
        "LTD へ返却", "スクラップ", "処理内容",
    ];

    public async Task ExportMattersAsync(
        string outputPath, string templatePath, DateOnly today,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(templatePath))
        {
            throw new FileNotFoundException("案件一覧テンプレートが見つかりません。", templatePath);
        }

        await using var db = factory.Create();
        var rows = await db.InvestigateMatters.AsNoTracking()
            .Include(x => x.SalesPerson)
            .Include(x => x.Item)
            .OrderBy(x => x.EntryDate)
            .ThenBy(x => x.MatterId)
            .ToListAsync(cancellationToken);

        await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var workbook = new XLWorkbook(templatePath);
            var sheet = workbook.Worksheets.FirstOrDefault(x => x.Name == "案件リスト")
                ?? throw new InvalidDataException("テンプレートに「案件リスト」シートがありません。");

            ValidateHeaders(sheet, MatterHeaders);
            var oldLastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
            if (oldLastRow > 1)
            {
                sheet.Range(2, 1, oldLastRow, MatterHeaders.Length).Clear(XLClearOptions.All);
            }

            var rowNumber = 2;
            foreach (var matter in rows)
            {
                var receivePlusTwoWeeks = DomainRules.ReceiveDatePlusTwoWeeks(matter.ReceiveDate);
                var complaintPlusTwoMonths =
                    DomainRules.ComplaintOpenDatePlusTwoMonths(matter.ComplaintOpenDate);

                Set(sheet, rowNumber, 1, matter.MatterId);
                Set(sheet, rowNumber, 2, matter.SalesPerson.KanjiFullName);
                Set(sheet, rowNumber, 3, matter.CustomerName);
                Set(sheet, rowNumber, 4, matter.ComplaintSheetNumber);
                Set(sheet, rowNumber, 5, matter.TecAcceptNumber);
                Set(sheet, rowNumber, 6, matter.Task);
                Set(sheet, rowNumber, 7, matter.ItemNumber);
                Set(sheet, rowNumber, 8, matter.Item.Description);
                SetDate(sheet, rowNumber, 9, matter.EntryDate);
                SetDate(sheet, rowNumber, 10, matter.DueDate);
                SetDate(sheet, rowNumber, 11, matter.ReceiveDate);
                SetDate(sheet, rowNumber, 12, receivePlusTwoWeeks);
                SetDate(sheet, rowNumber, 13, matter.FirstActionDate);
                Set(sheet, rowNumber, 14, matter.FirstAction);
                Set(sheet, rowNumber, 15, matter.Situation);
                Set(sheet, rowNumber, 16,
                    matter.ComplaintNumber is null or 0 ? null : matter.ComplaintNumber);
                SetDate(sheet, rowNumber, 17, matter.ComplaintOpenDate);
                SetDate(sheet, rowNumber, 18, complaintPlusTwoMonths);
                SetDate(sheet, rowNumber, 19, matter.LtdShippingDate);
                SetDate(sheet, rowNumber, 20, matter.LtdAnswerDate);
                Set(sheet, rowNumber, 21, matter.LtdAnswer);
                Set(sheet, rowNumber, 22, matter.IsClosed ? "完了" : "未完了");

                var rowRange = sheet.Range(rowNumber, 1, rowNumber, MatterHeaders.Length);
                if (matter.IsClosed)
                {
                    rowRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#D3D3D3");
                }
                else if (DomainRules.IsGreenMatter(false, matter.Task))
                {
                    rowRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#3CB371");
                    if (DomainRules.IsDeadlineOverdue(today, receivePlusTwoWeeks))
                    {
                        sheet.Cell(rowNumber, 12).Style.Fill.BackgroundColor =
                            XLColor.FromHtml("#FFFF00");
                    }

                    if (DomainRules.IsDeadlineOverdue(today, complaintPlusTwoMonths))
                    {
                        sheet.Cell(rowNumber, 18).Style.Fill.BackgroundColor =
                            XLColor.FromHtml("#FFFF00");
                    }
                }

                rowNumber++;
            }

            var lastRow = Math.Max(1, rowNumber - 1);
            ApplyCommonStyle(sheet, lastRow, MatterHeaders.Length);
            var table = sheet.Tables.FirstOrDefault();
            if (table is not null)
            {
                table.Resize(sheet.Range(1, 1, lastRow, MatterHeaders.Length));
                table.Theme = XLTableTheme.None;
                table.ShowAutoFilter = false;
            }

            AtomicSave(workbook, outputPath);
        }, cancellationToken);
    }

    public async Task ExportItemHandlingAsync(
        string outputPath, CancellationToken cancellationToken = default)
    {
        await using var db = factory.Create();
        var rows = await db.ItemHandlings.AsNoTracking()
            .Include(x => x.SalesPerson)
            .Include(x => x.Item)
            .OrderBy(x => x.EntryDate)
            .ThenBy(x => x.HandlingId)
            .ToListAsync(cancellationToken);

        await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Sheet1");
            for (var column = 1; column <= HandlingHeaders.Length; column++)
            {
                sheet.Cell(1, column).Value = HandlingHeaders[column - 1];
            }

            var rowNumber = 2;
            foreach (var handling in rows)
            {
                Set(sheet, rowNumber, 1, handling.HandlingId);
                SetDate(sheet, rowNumber, 2, handling.EntryDate);
                Set(sheet, rowNumber, 3, handling.SalesPerson.KanjiFullName);
                Set(sheet, rowNumber, 4, handling.ItemNumber);
                Set(sheet, rowNumber, 5, handling.Item.Description);
                SetDate(sheet, rowNumber, 6, handling.ReceiveDate);
                Set(sheet, rowNumber, 7, handling.ReceiveQty);
                Set(sheet, rowNumber, 8, handling.AfQty);
                Set(sheet, rowNumber, 9, handling.IsClosed ? "完了" : "未完了");
                SetDate(sheet, rowNumber, 10, handling.HandlingDate);
                Set(sheet, rowNumber, 11, handling.ReturnToSalesQty);
                Set(sheet, rowNumber, 12, handling.ReturnToWarehouseQty);
                Set(sheet, rowNumber, 13, handling.ReturnToLtdQty);
                Set(sheet, rowNumber, 14, handling.ScrapeQty);
                Set(sheet, rowNumber, 15, handling.HandlingDetail);
                if (handling.IsClosed)
                {
                    sheet.Range(rowNumber, 1, rowNumber, HandlingHeaders.Length)
                        .Style.Fill.BackgroundColor = XLColor.FromHtml("#D3D3D3");
                }

                rowNumber++;
            }

            var lastRow = Math.Max(1, rowNumber - 1);
            ApplyCommonStyle(sheet, lastRow, HandlingHeaders.Length);
            sheet.Range(1, 1, lastRow, HandlingHeaders.Length)
                .CreateTable("ItemHandlingTable").Theme = XLTableTheme.None;
            sheet.Tables.First().ShowAutoFilter = false;
            sheet.Columns(1, HandlingHeaders.Length).AdjustToContents();
            sheet.Column(5).Width = Math.Max(sheet.Column(5).Width, 24);
            sheet.Column(15).Width = Math.Min(Math.Max(sheet.Column(15).Width, 40), 70);
            AtomicSave(workbook, outputPath);
        }, cancellationToken);
    }

    private static void ValidateHeaders(IXLWorksheet sheet, IReadOnlyList<string> headers)
    {
        for (var column = 1; column <= headers.Count; column++)
        {
            if (!string.Equals(sheet.Cell(1, column).GetString(), headers[column - 1],
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    $"テンプレートの{column}列目の見出しが「{headers[column - 1]}」ではありません。");
            }
        }
    }

    private static void ApplyCommonStyle(IXLWorksheet sheet, int lastRow, int lastColumn)
    {
        var range = sheet.Range(1, 1, lastRow, lastColumn);
        range.Style.Font.FontName = "游ゴシック";
        range.Style.Font.FontSize = 11;
        range.Style.Border.TopBorder = XLBorderStyleValues.Thin;
        range.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        range.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
        range.Style.Border.RightBorder = XLBorderStyleValues.Thin;
        sheet.SheetView.FreezeRows(1);
    }

    private static void Set(IXLWorksheet sheet, int row, int column, object? value)
    {
        var cell = sheet.Cell(row, column);
        if (value is null)
        {
            cell.Clear(XLClearOptions.Contents);
            return;
        }

        switch (value)
        {
            case int integer:
                cell.Value = integer;
                break;
            case string text:
                cell.Value = text;
                break;
            default:
                cell.Value = value.ToString() ?? string.Empty;
                break;
        }
    }

    private static void SetDate(IXLWorksheet sheet, int row, int column, DateOnly? value)
    {
        var cell = sheet.Cell(row, column);
        if (!value.HasValue)
        {
            cell.Clear(XLClearOptions.Contents);
            return;
        }

        cell.Value = value.Value.ToDateTime(TimeOnly.MinValue);
        cell.Style.DateFormat.Format = "yyyy-mm-dd";
    }

    private static void AtomicSave(XLWorkbook workbook, string outputPath)
    {
        var fullPath = Path.GetFullPath(outputPath);
        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new InvalidOperationException("出力先フォルダーを特定できません。");
        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory,
            $".{Path.GetFileNameWithoutExtension(fullPath)}.{Guid.NewGuid():N}.tmp.xlsx");
        try
        {
            workbook.SaveAs(temporaryPath);
            File.Move(temporaryPath, fullPath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}

public sealed class ExcelImportService(InvestigateDbContextFactory factory) : IExcelImportService
{
    private static readonly string[] SalesHeaders =
        ["salesPersonID", "kanjiLast", "kanjiFirst", "kanaLast", "kanaFirst"];

    private static readonly string[] ItemHeaders = ["itemNumber", "description"];

    private static readonly string[] MatterHeaders =
    [
        "matterID", "salesPerson", "customerName", "complaintSheetNumber", "tecAcceptNumber",
        "task", "itemNumber", "entryDate", "dueDate", "receiveDate", "firstActionDate",
        "firstAction", "situation", "complaintNumber", "complaintOpenDate", "LtdShippingDate",
        "LtdAnswerDate", "LtdAnswer", "isClosed",
    ];

    private static readonly string[] HandlingHeaders =
    [
        "handlingID", "entryDate", "receiveDate", "salesPerson", "itemNumber", "receiveQty",
        "AfQty", "isClosed", "handlingDate", "returnToSalesQty", "returnToWarehouseQty",
        "returnToLtdQty", "scrapeQty", "handlingDetail",
    ];

    public async Task<ImportResult> ReplaceAsync(
        ImportRequest request, CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();
        var matters = ReadMatters(request.MattersPath, errors);
        var handlings = ReadHandlings(request.HandlingPath, errors);
        var sales = request.SalesPersonsPath is null
            ? null : ReadSalesPersons(request.SalesPersonsPath, errors);
        var items = request.ItemsPath is null
            ? null : ReadItems(request.ItemsPath, errors);

        ValidateDuplicates(matters.Select(x => x.MatterId), "案件ID", errors);
        ValidateDuplicates(handlings.Select(x => x.HandlingId), "処理ID", errors);
        if (sales is not null)
        {
            ValidateDuplicates(sales.Select(x => x.SalesPersonId), "営業担当ID", errors);
        }

        if (items is not null)
        {
            ValidateDuplicates(items.Select(x => x.ItemNumber), "アイテム番号", errors);
        }

        if (errors.Count > 0)
        {
            throw new BusinessValidationException(errors.Take(100).ToArray());
        }

        await using var db = factory.Create();
        await db.Database.EnsureCreatedAsync(cancellationToken);
        var backupPath = CreateBackup();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.ItemHandlings.ExecuteDeleteAsync(cancellationToken);
            await db.InvestigateMatters.ExecuteDeleteAsync(cancellationToken);
            if (sales is not null)
            {
                await db.SalesPersons.ExecuteDeleteAsync(cancellationToken);
                db.SalesPersons.AddRange(sales);
            }

            if (items is not null)
            {
                await db.Items.ExecuteDeleteAsync(cancellationToken);
                db.Items.AddRange(items);
            }

            await db.SaveChangesAsync(cancellationToken);

            var validSalesIds = await db.SalesPersons.AsNoTracking()
                .Select(x => x.SalesPersonId).ToHashSetAsync(cancellationToken);
            var validItemNumbers = await db.Items.AsNoTracking()
                .Select(x => x.ItemNumber).ToHashSetAsync(cancellationToken);
            ValidateReferences(matters, handlings, validSalesIds, validItemNumbers);

            db.InvestigateMatters.AddRange(matters);
            db.ItemHandlings.AddRange(handlings);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }

        return new ImportResult(
            sales?.Count ?? 0, items?.Count ?? 0, matters.Count, handlings.Count, backupPath);
    }

    private string CreateBackup()
    {
        var backupDirectory = Path.Combine(
            Path.GetDirectoryName(factory.DatabasePath) ?? AppPaths.BackupDirectory, "Backups");
        Directory.CreateDirectory(backupDirectory);
        var path = Path.Combine(backupDirectory,
            $"BeforeImport_{DateTime.Now:yyyyMMddHHmmss}.db");
        File.Copy(factory.DatabasePath, path, false);
        return path;
    }

    private static List<SalesPerson> ReadSalesPersons(string path, List<string> errors) =>
        ReadRows(path, "salesPersons", SalesHeaders, (sheet, row) =>
        {
            var dto = new SalesPersonDto(
                RequiredInt(sheet.Cell(row, 1), path, row, SalesHeaders[0], errors),
                RequiredText(sheet.Cell(row, 2), path, row, SalesHeaders[1], errors),
                RequiredText(sheet.Cell(row, 3), path, row, SalesHeaders[2], errors),
                RequiredText(sheet.Cell(row, 4), path, row, SalesHeaders[3], errors),
                RequiredText(sheet.Cell(row, 5), path, row, SalesHeaders[4], errors));
            ValidateDto(() => DtoValidator.Validate(dto), path, row, errors);
            return new SalesPerson
            {
                SalesPersonId = dto.SalesPersonId,
                KanjiLast = dto.KanjiLast,
                KanjiFirst = dto.KanjiFirst,
                KanaLast = dto.KanaLast,
                KanaFirst = dto.KanaFirst,
            };
        }, errors);

    private static List<Item> ReadItems(string path, List<string> errors) =>
        ReadRows(path, "items", ItemHeaders, (sheet, row) =>
        {
            var dto = new ItemDto(
                RequiredInt(sheet.Cell(row, 1), path, row, ItemHeaders[0], errors),
                RequiredText(sheet.Cell(row, 2), path, row, ItemHeaders[1], errors));
            ValidateDto(() => DtoValidator.Validate(dto), path, row, errors);
            return new Item { ItemNumber = dto.ItemNumber, Description = dto.Description };
        }, errors);

    private static List<InvestigateMatter> ReadMatters(string path, List<string> errors) =>
        ReadRows(path, "investigateMatters", MatterHeaders, (sheet, row) =>
        {
            var dto = new MatterEditDto
            {
                MatterId = RequiredInt(sheet.Cell(row, 1), path, row, MatterHeaders[0], errors),
                SalesPersonId = RequiredInt(sheet.Cell(row, 2), path, row, MatterHeaders[1], errors),
                CustomerName = RequiredText(sheet.Cell(row, 3), path, row, MatterHeaders[2], errors),
                ComplaintSheetNumber = OptionalText(sheet.Cell(row, 4)),
                TecAcceptNumber = OptionalText(sheet.Cell(row, 5)),
                Task = OptionalText(sheet.Cell(row, 6)),
                ItemNumber = RequiredInt(sheet.Cell(row, 7), path, row, MatterHeaders[6], errors),
                EntryDate = RequiredDate(sheet.Cell(row, 8), path, row, MatterHeaders[7], errors),
                DueDate = OptionalDate(sheet.Cell(row, 9), path, row, MatterHeaders[8], errors),
                ReceiveDate = OptionalDate(sheet.Cell(row, 10), path, row, MatterHeaders[9], errors),
                FirstActionDate = OptionalDate(sheet.Cell(row, 11), path, row, MatterHeaders[10], errors),
                FirstAction = OptionalText(sheet.Cell(row, 12)),
                Situation = OptionalText(sheet.Cell(row, 13)),
                ComplaintNumber = OptionalInt(sheet.Cell(row, 14), path, row, MatterHeaders[13], errors),
                ComplaintOpenDate = OptionalDate(sheet.Cell(row, 15), path, row, MatterHeaders[14], errors),
                LtdShippingDate = OptionalDate(sheet.Cell(row, 16), path, row, MatterHeaders[15], errors),
                LtdAnswerDate = OptionalDate(sheet.Cell(row, 17), path, row, MatterHeaders[16], errors),
                LtdAnswer = OptionalText(sheet.Cell(row, 18)),
                IsClosed = OptionalBool(sheet.Cell(row, 19), path, row, MatterHeaders[18], errors),
            };
            ValidateDto(() => DtoValidator.Validate(dto), path, row, errors);
            return new InvestigateMatter
            {
                MatterId = dto.MatterId,
                SalesPersonId = dto.SalesPersonId,
                CustomerName = dto.CustomerName,
                ComplaintSheetNumber = dto.ComplaintSheetNumber,
                TecAcceptNumber = dto.TecAcceptNumber,
                Task = dto.Task,
                ItemNumber = dto.ItemNumber,
                EntryDate = dto.EntryDate,
                DueDate = dto.DueDate,
                ReceiveDate = dto.ReceiveDate,
                FirstActionDate = dto.FirstActionDate,
                FirstAction = dto.FirstAction,
                Situation = dto.Situation,
                ComplaintNumber = dto.ComplaintNumber,
                ComplaintOpenDate = dto.ComplaintOpenDate,
                LtdShippingDate = dto.LtdShippingDate,
                LtdAnswerDate = dto.LtdAnswerDate,
                LtdAnswer = dto.LtdAnswer,
                IsClosed = dto.IsClosed,
            };
        }, errors);

    private static List<ItemHandling> ReadHandlings(string path, List<string> errors) =>
        ReadRows(path, "Sheet1", HandlingHeaders, (sheet, row) =>
        {
            var dto = new HandlingEditDto
            {
                HandlingId = RequiredInt(sheet.Cell(row, 1), path, row, HandlingHeaders[0], errors),
                EntryDate = RequiredDate(sheet.Cell(row, 2), path, row, HandlingHeaders[1], errors),
                ReceiveDate = OptionalDate(sheet.Cell(row, 3), path, row, HandlingHeaders[2], errors),
                SalesPersonId = RequiredInt(sheet.Cell(row, 4), path, row, HandlingHeaders[3], errors),
                ItemNumber = RequiredInt(sheet.Cell(row, 5), path, row, HandlingHeaders[4], errors),
                ReceiveQty = OptionalInt(sheet.Cell(row, 6), path, row, HandlingHeaders[5], errors) ?? 0,
                AfQty = OptionalInt(sheet.Cell(row, 7), path, row, HandlingHeaders[6], errors) ?? 0,
                IsClosed = OptionalBool(sheet.Cell(row, 8), path, row, HandlingHeaders[7], errors),
                HandlingDate = OptionalDate(sheet.Cell(row, 9), path, row, HandlingHeaders[8], errors),
                ReturnToSalesQty = OptionalInt(sheet.Cell(row, 10), path, row, HandlingHeaders[9], errors) ?? 0,
                ReturnToWarehouseQty = OptionalInt(sheet.Cell(row, 11), path, row, HandlingHeaders[10], errors) ?? 0,
                ReturnToLtdQty = OptionalInt(sheet.Cell(row, 12), path, row, HandlingHeaders[11], errors) ?? 0,
                ScrapeQty = OptionalInt(sheet.Cell(row, 13), path, row, HandlingHeaders[12], errors) ?? 0,
                HandlingDetail = OptionalText(sheet.Cell(row, 14)),
            };
            ValidateDto(() => DtoValidator.Validate(dto), path, row, errors);
            return new ItemHandling
            {
                HandlingId = dto.HandlingId,
                EntryDate = dto.EntryDate,
                ReceiveDate = dto.ReceiveDate,
                SalesPersonId = dto.SalesPersonId,
                ItemNumber = dto.ItemNumber,
                ReceiveQty = dto.ReceiveQty,
                AfQty = dto.AfQty,
                IsClosed = dto.IsClosed,
                HandlingDate = dto.HandlingDate,
                ReturnToSalesQty = dto.ReturnToSalesQty,
                ReturnToWarehouseQty = dto.ReturnToWarehouseQty,
                ReturnToLtdQty = dto.ReturnToLtdQty,
                ScrapeQty = dto.ScrapeQty,
                HandlingDetail = dto.HandlingDetail,
            };
        }, errors);

    private static List<T> ReadRows<T>(
        string path, string sheetName, IReadOnlyList<string> headers,
        Func<IXLWorksheet, int, T> factory, List<string> errors)
    {
        if (!File.Exists(path))
        {
            errors.Add($"{path}: ファイルが見つかりません。");
            return [];
        }

        try
        {
            using var workbook = new XLWorkbook(path);
            var sheet = workbook.Worksheets.FirstOrDefault(x => x.Name == sheetName);
            if (sheet is null)
            {
                errors.Add($"{path}: シート「{sheetName}」が見つかりません。");
                return [];
            }

            for (var column = 1; column <= headers.Count; column++)
            {
                if (!string.Equals(sheet.Cell(1, column).GetString(), headers[column - 1],
                        StringComparison.Ordinal))
                {
                    errors.Add($"{path}: {column}列目の見出しは「{headers[column - 1]}」が必要です。");
                }
            }

            var result = new List<T>();
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
            for (var row = 2; row <= lastRow && errors.Count < 100; row++)
            {
                if (sheet.Row(row).Cells(1, headers.Count).All(x => x.IsEmpty()))
                {
                    continue;
                }

                result.Add(factory(sheet, row));
            }

            return result;
        }
        catch (Exception exception) when (exception is not BusinessValidationException)
        {
            errors.Add($"{path}: Excelを読み込めません。{exception.Message}");
            return [];
        }
    }

    private static int RequiredInt(
        IXLCell cell, string path, int row, string column, List<string> errors)
    {
        var value = OptionalInt(cell, path, row, column, errors);
        if (!value.HasValue)
        {
            errors.Add($"{path} 行{row} 列{column}: 整数が必要です。");
            return 0;
        }

        return value.Value;
    }

    private static int? OptionalInt(
        IXLCell cell, string path, int row, string column, List<string> errors)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        if (cell.TryGetValue<double>(out var number)
            && number >= int.MinValue && number <= int.MaxValue
            && Math.Abs(number - Math.Truncate(number)) < double.Epsilon)
        {
            return (int)number;
        }

        if (int.TryParse(cell.GetFormattedString(), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        errors.Add($"{path} 行{row} 列{column}: 「{cell.GetFormattedString()}」は整数ではありません。");
        return null;
    }

    private static string RequiredText(
        IXLCell cell, string path, int row, string column, List<string> errors)
    {
        var value = OptionalText(cell);
        if (value is null)
        {
            errors.Add($"{path} 行{row} 列{column}: 値が必要です。");
            return string.Empty;
        }

        return value;
    }

    private static string? OptionalText(IXLCell cell)
    {
        var value = cell.GetFormattedString().Trim();
        return value.Length == 0 ? null : value;
    }

    private static DateOnly RequiredDate(
        IXLCell cell, string path, int row, string column, List<string> errors)
    {
        var value = OptionalDate(cell, path, row, column, errors);
        if (!value.HasValue)
        {
            errors.Add($"{path} 行{row} 列{column}: 日付が必要です。");
            return default;
        }

        return value.Value;
    }

    private static DateOnly? OptionalDate(
        IXLCell cell, string path, int row, string column, List<string> errors)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        if (cell.TryGetValue<DateTime>(out var date))
        {
            return DateOnly.FromDateTime(date);
        }

        var text = cell.GetFormattedString();
        if (DateOnly.TryParse(text, CultureInfo.GetCultureInfo("ja-JP"),
                DateTimeStyles.None, out var parsed))
        {
            return parsed;
        }

        errors.Add($"{path} 行{row} 列{column}: 「{text}」は日付ではありません。");
        return null;
    }

    private static bool OptionalBool(
        IXLCell cell, string path, int row, string column, List<string> errors)
    {
        if (cell.IsEmpty())
        {
            return false;
        }

        if (cell.TryGetValue<bool>(out var boolean))
        {
            return boolean;
        }

        var text = cell.GetFormattedString().Trim();
        if (text == "1" || text.Equals("TRUE", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (text == "0" || text.Equals("FALSE", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        errors.Add($"{path} 行{row} 列{column}: 「{text}」はTRUE/FALSEではありません。");
        return false;
    }

    private static void ValidateDto(
        Action validation, string path, int row, List<string> errors)
    {
        try
        {
            validation();
        }
        catch (BusinessValidationException exception)
        {
            errors.AddRange(exception.Errors.Select(x => $"{path} 行{row}: {x}"));
        }
    }

    private static void ValidateDuplicates(
        IEnumerable<int> values, string label, List<string> errors)
    {
        foreach (var duplicate in values.GroupBy(x => x).Where(x => x.Count() > 1).Take(20))
        {
            errors.Add($"{label} {duplicate.Key} が重複しています。");
        }
    }

    private static void ValidateReferences(
        IReadOnlyList<InvestigateMatter> matters,
        IReadOnlyList<ItemHandling> handlings,
        HashSet<int> salesIds,
        HashSet<int> itemNumbers)
    {
        var errors = new List<string>();
        foreach (var matter in matters)
        {
            if (!salesIds.Contains(matter.SalesPersonId))
            {
                errors.Add($"案件ID {matter.MatterId}: 営業担当ID {matter.SalesPersonId} が存在しません。");
            }

            if (!itemNumbers.Contains(matter.ItemNumber))
            {
                errors.Add($"案件ID {matter.MatterId}: アイテム番号 {matter.ItemNumber} が存在しません。");
            }
        }

        foreach (var handling in handlings)
        {
            if (!salesIds.Contains(handling.SalesPersonId))
            {
                errors.Add($"処理ID {handling.HandlingId}: 営業担当ID {handling.SalesPersonId} が存在しません。");
            }

            if (!itemNumbers.Contains(handling.ItemNumber))
            {
                errors.Add($"処理ID {handling.HandlingId}: アイテム番号 {handling.ItemNumber} が存在しません。");
            }
        }

        if (errors.Count > 0)
        {
            throw new BusinessValidationException(errors.Take(100).ToArray());
        }
    }
}
