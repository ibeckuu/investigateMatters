using ClosedXML.Excel;
using InvestigateMatters.Application;
using InvestigateMatters.Infrastructure;
using Microsoft.Data.Sqlite;

namespace InvestigateMatters.Tests;

public sealed class IntegrationTests
{
    [Fact]
    public async Task SampleFilesCanBeImportedSearchedAndExported()
    {
        var root = FindRepositoryRoot();
        var temporaryDirectory = Path.Combine(Path.GetTempPath(),
            $"InvestigateMatters.Tests.{Guid.NewGuid():N}");
        Directory.CreateDirectory(temporaryDirectory);
        try
        {
            var databasePath = Path.Combine(temporaryDirectory, "test.db");
            var services = ApplicationComposition.Create(databasePath);
            await services.DatabaseInitializer.InitializeAsync();

            var result = await services.ExcelImport.ReplaceAsync(new ImportRequest(
                Path.Combine(root, "sample_matters_input.xlsx"),
                Path.Combine(root, "sample_itemHandling_input.xlsx"),
                Path.Combine(root, "sample_salesPersons.xlsx"),
                Path.Combine(root, "sample_items.xlsx")));

            Assert.Equal(3, result.SalesPersons);
            Assert.Equal(3, result.Items);
            Assert.Equal(5, result.Matters);
            Assert.Equal(4, result.Handlings);
            Assert.True(File.Exists(result.BackupPath));

            var openMatters = await services.Matters.SearchAsync(new MatterSearchCondition());
            Assert.Equal(4, openMatters.Count);
            Assert.Equal(5, openMatters[0].MatterId);
            Assert.Equal(1, openMatters[^1].MatterId);

            var allHandlings = await services.Handlings.SearchAsync(
                new HandlingSearchCondition(IncludeClosed: true));
            Assert.Equal([1, 3, 2, 4], allHandlings.Select(x => x.HandlingId).ToArray());

            var newMatterId = await services.Matters.SaveAsync(new MatterEditDto
            {
                SalesPersonId = 1,
                CustomerName = "テストユーザー",
                Task = "Complaintオープン依頼",
                ItemNumber = 1_000_001,
                EntryDate = new DateOnly(2026, 7, 26),
                ComplaintNumber = 0,
                ComplaintOpenDate = null,
            });

            var mattersOutput = Path.Combine(temporaryDirectory, "案件一覧表_20260726010101.xlsx");
            await services.ExcelExport.ExportMattersAsync(
                mattersOutput,
                Path.Combine(root, "matters_template.xlsx"),
                new DateOnly(2026, 7, 26));
            using (var workbook = new XLWorkbook(mattersOutput))
            {
                var sheet = workbook.Worksheet("案件リスト");
                Assert.Equal(22, sheet.LastColumnUsed()!.ColumnNumber());
                var targetRow = sheet.RowsUsed().Skip(1)
                    .Single(x => x.Cell(1).GetValue<int>() == newMatterId);
                Assert.True(targetRow.Cell(16).IsEmpty());
                Assert.True(targetRow.Cell(17).IsEmpty());
                Assert.True(targetRow.Cell(18).IsEmpty());
            }

            var handlingOutput = Path.Combine(
                temporaryDirectory, "調査依頼品処理一覧_20260726010101.xlsx");
            await services.ExcelExport.ExportItemHandlingAsync(handlingOutput);
            using (var workbook = new XLWorkbook(handlingOutput))
            {
                var sheet = workbook.Worksheet("Sheet1");
                Assert.Equal(15, sheet.LastColumnUsed()!.ColumnNumber());
                Assert.Equal("AF 在庫数", sheet.Cell(1, 8).GetString());
                Assert.Equal(0, sheet.Cell(2, 8).GetValue<int>());
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(temporaryDirectory, true);
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "spec.md")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("リポジトリルートを特定できません。");
    }
}
