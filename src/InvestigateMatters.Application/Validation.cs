using InvestigateMatters.Domain;

namespace InvestigateMatters.Application;

public sealed class BusinessValidationException(IReadOnlyList<string> errors)
    : Exception(string.Join(Environment.NewLine, errors))
{
    public IReadOnlyList<string> Errors { get; } = errors;
}

public static class DtoValidator
{
    public static void Validate(MatterEditDto dto)
    {
        var errors = new List<string>();
        RequiredId(dto.SalesPersonId, "営業担当", errors);
        RequiredText(dto.CustomerName, 32, "ユーザー名", errors);
        RequiredId(dto.ItemNumber, "アイテム番号", errors);
        if (dto.EntryDate == default)
        {
            errors.Add("受付日を入力してください。");
        }

        if (!DomainRules.IsValidItemNumber(dto.ItemNumber))
        {
            errors.Add("アイテム番号は1000000～9999999で入力してください。");
        }

        OptionalText(dto.ComplaintSheetNumber, 32, "Complaint Sheet No", errors);
        OptionalText(dto.TecAcceptNumber, 32, "TEC承認番号", errors);
        OptionalText(dto.Task, 32, "依頼内容", errors);
        OptionalText(dto.FirstAction, 128, "初動内容", errors);
        OptionalText(dto.Situation, 128, "現状", errors);
        OptionalText(dto.LtdAnswer, 128, "LTD回答", errors);
        ThrowIfAny(errors);
    }

    public static void Validate(HandlingEditDto dto)
    {
        var errors = new List<string>();
        RequiredId(dto.SalesPersonId, "営業担当", errors);
        RequiredId(dto.ItemNumber, "アイテム番号", errors);
        if (dto.EntryDate == default)
        {
            errors.Add("登録日を入力してください。");
        }

        if (!DomainRules.IsValidItemNumber(dto.ItemNumber))
        {
            errors.Add("アイテム番号は1000000～9999999で入力してください。");
        }

        foreach (var (value, label) in new[]
        {
            (dto.ReceiveQty, "受領数"),
            (dto.AfQty, "AF在庫数"),
            (dto.ReturnToSalesQty, "営業へ返却"),
            (dto.ReturnToWarehouseQty, "倉庫へ返却"),
            (dto.ReturnToLtdQty, "LTDへ返却"),
            (dto.ScrapeQty, "スクラップ"),
        })
        {
            if (value < 0)
            {
                errors.Add($"{label}は0以上で入力してください。");
            }
        }

        OptionalText(dto.HandlingDetail, 256, "処理内容", errors);
        ThrowIfAny(errors);
    }

    public static void Validate(SalesPersonDto dto)
    {
        var errors = new List<string>();
        RequiredText(dto.KanjiLast, 32, "姓（漢字）", errors);
        RequiredText(dto.KanjiFirst, 32, "名（漢字）", errors);
        RequiredText(dto.KanaLast, 32, "姓（カナ）", errors);
        RequiredText(dto.KanaFirst, 32, "名（カナ）", errors);
        ThrowIfAny(errors);
    }

    public static void Validate(ItemDto dto)
    {
        var errors = new List<string>();
        if (!DomainRules.IsValidItemNumber(dto.ItemNumber))
        {
            errors.Add("アイテム番号は1000000～9999999で入力してください。");
        }

        if (!DomainRules.IsValidItemDescription(dto.Description))
        {
            errors.Add("型番は半角英数字・半角記号・半角空白の1～32文字で入力してください。");
        }

        ThrowIfAny(errors);
    }

    private static void RequiredId(int value, string label, List<string> errors)
    {
        if (value <= 0)
        {
            errors.Add($"{label}を選択してください。");
        }
    }

    private static void RequiredText(string? value, int maxLength, string label, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{label}を入力してください。");
        }
        else if (value.Length > maxLength)
        {
            errors.Add($"{label}は{maxLength}文字以内で入力してください。");
        }
    }

    private static void OptionalText(string? value, int maxLength, string label, List<string> errors)
    {
        if (value?.Length > maxLength)
        {
            errors.Add($"{label}は{maxLength}文字以内で入力してください。");
        }
    }

    private static void ThrowIfAny(List<string> errors)
    {
        if (errors.Count > 0)
        {
            throw new BusinessValidationException(errors);
        }
    }
}
