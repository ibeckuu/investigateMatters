namespace InvestigateMatters.Application;

public sealed record MatterSearchCondition(
    bool IncludeClosed = false,
    int? SalesPersonId = null,
    int? ItemNumber = null);

public sealed record HandlingSearchCondition(bool IncludeClosed = false);

public sealed record MatterListItemDto(
    int MatterId,
    DateOnly EntryDate,
    int SalesPersonId,
    string SalesPersonName,
    int ItemNumber,
    string ItemDescription,
    bool IsClosed)
{
    public string StatusText => IsClosed ? "完了" : "未完了";
}

public sealed record HandlingListItemDto(
    int HandlingId,
    DateOnly EntryDate,
    DateOnly? ReceiveDate,
    int SalesPersonId,
    string SalesPersonName,
    int ItemNumber,
    string ItemDescription,
    int ReceiveQty,
    int AfQty,
    bool IsClosed)
{
    public string StatusText => IsClosed ? "完了" : "未完了";
}

public sealed record SalesPersonDto(
    int SalesPersonId,
    string KanjiLast,
    string KanjiFirst,
    string KanaLast,
    string KanaFirst)
{
    public string KanjiFullName => $"{KanjiLast} {KanjiFirst}";
    public string DisplayName => $"{KanjiFullName}（{KanaLast} {KanaFirst}）";
}

public sealed record ItemDto(int ItemNumber, string Description)
{
    public string DisplayName => $"{ItemNumber} | {Description}";
}

public sealed class MatterEditDto
{
    public int MatterId { get; set; }
    public int SalesPersonId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? ComplaintSheetNumber { get; set; }
    public string? TecAcceptNumber { get; set; }
    public string? Task { get; set; }
    public int ItemNumber { get; set; }
    public DateOnly EntryDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly? DueDate { get; set; }
    public DateOnly? ReceiveDate { get; set; }
    public DateOnly? FirstActionDate { get; set; }
    public string? FirstAction { get; set; }
    public string? Situation { get; set; }
    public int? ComplaintNumber { get; set; }
    public DateOnly? ComplaintOpenDate { get; set; }
    public DateOnly? LtdShippingDate { get; set; }
    public DateOnly? LtdAnswerDate { get; set; }
    public string? LtdAnswer { get; set; }
    public bool IsClosed { get; set; }
}

public sealed class HandlingEditDto
{
    public int HandlingId { get; set; }
    public DateOnly EntryDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly? ReceiveDate { get; set; }
    public int SalesPersonId { get; set; }
    public int ItemNumber { get; set; }
    public int ReceiveQty { get; set; }
    public int AfQty { get; set; }
    public bool IsClosed { get; set; }
    public DateOnly? HandlingDate { get; set; }
    public int ReturnToSalesQty { get; set; }
    public int ReturnToWarehouseQty { get; set; }
    public int ReturnToLtdQty { get; set; }
    public int ScrapeQty { get; set; }
    public string? HandlingDetail { get; set; }
}

public sealed record ImportRequest(
    string MattersPath,
    string HandlingPath,
    string? SalesPersonsPath = null,
    string? ItemsPath = null);

public sealed record ImportResult(
    int SalesPersons,
    int Items,
    int Matters,
    int Handlings,
    string BackupPath);

public interface IInvestigateMatterService
{
    Task<IReadOnlyList<MatterListItemDto>> SearchAsync(
        MatterSearchCondition condition, CancellationToken cancellationToken = default);
    Task<MatterEditDto?> GetAsync(int matterId, CancellationToken cancellationToken = default);
    Task<int> SaveAsync(MatterEditDto dto, CancellationToken cancellationToken = default);
}

public interface IItemHandlingService
{
    Task<IReadOnlyList<HandlingListItemDto>> SearchAsync(
        HandlingSearchCondition condition, CancellationToken cancellationToken = default);
    Task<HandlingEditDto?> GetAsync(int handlingId, CancellationToken cancellationToken = default);
    Task<int> SaveAsync(HandlingEditDto dto, CancellationToken cancellationToken = default);
}

public interface IMasterDataService
{
    Task<IReadOnlyList<SalesPersonDto>> SearchSalesPersonsAsync(
        string? query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ItemDto>> SearchItemsAsync(
        string? query, CancellationToken cancellationToken = default);
    Task<SalesPersonDto> SaveSalesPersonAsync(
        SalesPersonDto dto, CancellationToken cancellationToken = default);
    Task<ItemDto> SaveItemAsync(ItemDto dto, CancellationToken cancellationToken = default);
}

public interface IExcelExportService
{
    Task ExportMattersAsync(
        string outputPath, string templatePath, DateOnly today,
        CancellationToken cancellationToken = default);
    Task ExportItemHandlingAsync(
        string outputPath, CancellationToken cancellationToken = default);
}

public interface IExcelImportService
{
    Task<ImportResult> ReplaceAsync(
        ImportRequest request, CancellationToken cancellationToken = default);
}

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}
