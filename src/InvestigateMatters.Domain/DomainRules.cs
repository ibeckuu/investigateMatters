using System.Text.RegularExpressions;

namespace InvestigateMatters.Domain;

public static partial class DomainRules
{
    public static readonly string[] StandardTasks =
    [
        "見解書作成",
        "簡易資料作成",
        "調査依頼",
        "Complaintオープン依頼",
        "その他",
    ];

    public static bool IsValidItemNumber(int itemNumber) =>
        itemNumber is >= 1_000_000 and <= 9_999_999;

    public static bool IsValidItemDescription(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= 32
        && AsciiDescriptionRegex().IsMatch(value);

    public static DateOnly? ReceiveDatePlusTwoWeeks(DateOnly? value) =>
        value?.AddDays(14);

    public static DateOnly? ComplaintOpenDatePlusTwoMonths(DateOnly? value) =>
        value?.AddMonths(2);

    public static bool IsDeadlineOverdue(DateOnly today, DateOnly? deadline) =>
        deadline.HasValue && today > deadline.Value;

    public static bool IsGreenMatter(bool isClosed, string? task)
    {
        var normalized = task?.Trim();
        return !isClosed
            && (normalized == "見解書作成" || normalized == "簡易資料作成");
    }

    [GeneratedRegex(@"^[\x20-\x7E]{1,32}$", RegexOptions.CultureInvariant)]
    private static partial Regex AsciiDescriptionRegex();
}
