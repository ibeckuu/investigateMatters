using System.Text;
using InvestigateMatters.Application;
using InvestigateMatters.Infrastructure;

Console.OutputEncoding = Encoding.UTF8;

if (args.Length == 0 || !string.Equals(args[0], "replace", StringComparison.OrdinalIgnoreCase))
{
    PrintUsage();
    return 2;
}

var options = ParseOptions(args.Skip(1).ToArray());
if (!options.TryGetValue("--matters", out var mattersPath)
    || !options.TryGetValue("--handling", out var handlingPath))
{
    Console.Error.WriteLine("--matters と --handling は必須です。");
    PrintUsage();
    return 2;
}

try
{
    var services = ApplicationComposition.Create(
        options.GetValueOrDefault("--database"));
    await services.DatabaseInitializer.InitializeAsync();
    var result = await services.ExcelImport.ReplaceAsync(new ImportRequest(
        mattersPath,
        handlingPath,
        options.GetValueOrDefault("--sales-persons"),
        options.GetValueOrDefault("--items")));

    Console.WriteLine("全件置換インポートが完了しました。");
    Console.WriteLine($"営業担当: {result.SalesPersons}件");
    Console.WriteLine($"アイテム: {result.Items}件");
    Console.WriteLine($"案件: {result.Matters}件");
    Console.WriteLine($"調査依頼品処理: {result.Handlings}件");
    Console.WriteLine($"バックアップ: {result.BackupPath}");
    return 0;
}
catch (BusinessValidationException exception)
{
    Console.Error.WriteLine("入力データにエラーがあります。DBは変更されていません。");
    foreach (var error in exception.Errors)
    {
        Console.Error.WriteLine($"- {error}");
    }

    return 3;
}
catch (Exception exception)
{
    Console.Error.WriteLine($"インポートに失敗しました。DBは変更されていません。\n{exception.Message}");
    return 1;
}

static Dictionary<string, string> ParseOptions(string[] values)
{
    var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var index = 0; index < values.Length; index += 2)
    {
        if (index + 1 >= values.Length || !values[index].StartsWith("--", StringComparison.Ordinal))
        {
            throw new ArgumentException($"引数の形式が正しくありません: {values[index]}");
        }

        result[values[index]] = Path.GetFullPath(values[index + 1]);
    }

    return result;
}

static void PrintUsage()
{
    Console.WriteLine("""
        使用方法:
          InvestigateMatters.ImportCli.exe replace
            --matters <sample_matters_input形式.xlsx>
            --handling <sample_itemHandling_input形式.xlsx>
            [--sales-persons <sample_salesPersons形式.xlsx>]
            [--items <sample_items形式.xlsx>]
            [--database <SQLite DBファイル>]
        """);
}
