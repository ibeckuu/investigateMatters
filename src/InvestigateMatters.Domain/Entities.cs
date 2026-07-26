namespace InvestigateMatters.Domain;

public sealed class SalesPerson
{
    public int SalesPersonId { get; set; }
    public string KanjiLast { get; set; } = string.Empty;
    public string KanjiFirst { get; set; } = string.Empty;
    public string KanaLast { get; set; } = string.Empty;
    public string KanaFirst { get; set; } = string.Empty;

    public string KanjiFullName => $"{KanjiLast} {KanjiFirst}";
    public string KanaFullName => $"{KanaLast} {KanaFirst}";
}

public sealed class Item
{
    public int ItemNumber { get; set; }
    public string Description { get; set; } = string.Empty;
}

public sealed class InvestigateMatter
{
    public int MatterId { get; set; }
    public int SalesPersonId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? ComplaintSheetNumber { get; set; }
    public string? TecAcceptNumber { get; set; }
    public string? Task { get; set; }
    public int ItemNumber { get; set; }
    public DateOnly EntryDate { get; set; }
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

    public SalesPerson SalesPerson { get; set; } = null!;
    public Item Item { get; set; } = null!;
}

public sealed class ItemHandling
{
    public int HandlingId { get; set; }
    public DateOnly EntryDate { get; set; }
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

    public SalesPerson SalesPerson { get; set; } = null!;
    public Item Item { get; set; } = null!;
}
