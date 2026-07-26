using InvestigateMatters.Domain;

namespace InvestigateMatters.Tests;

public sealed class DomainRulesTests
{
    [Theory]
    [InlineData(999999, false)]
    [InlineData(1000000, true)]
    [InlineData(9999999, true)]
    [InlineData(10000000, false)]
    public void ItemNumberRangeIsValidated(int value, bool expected) =>
        Assert.Equal(expected, DomainRules.IsValidItemNumber(value));

    [Theory]
    [InlineData("SAMPLE-ITEM 001", true)]
    [InlineData("ABC/123", true)]
    [InlineData("全角型番", false)]
    [InlineData("", false)]
    public void ItemDescriptionAllowsOnlyDisplayableAscii(string value, bool expected) =>
        Assert.Equal(expected, DomainRules.IsValidItemDescription(value));

    [Fact]
    public void TwoMonthsLaterClampsToEndOfMonth()
    {
        var source = new DateOnly(2026, 7, 31);
        Assert.Equal(new DateOnly(2026, 9, 30),
            DomainRules.ComplaintOpenDatePlusTwoMonths(source));
    }

    [Fact]
    public void DeadlineIsNotOverdueOnSameDay()
    {
        var deadline = new DateOnly(2026, 7, 26);
        Assert.False(DomainRules.IsDeadlineOverdue(deadline, deadline));
        Assert.True(DomainRules.IsDeadlineOverdue(deadline.AddDays(1), deadline));
    }

    [Theory]
    [InlineData(false, "見解書作成", true)]
    [InlineData(false, "簡易資料作成", true)]
    [InlineData(false, "調査依頼", false)]
    [InlineData(true, "見解書作成", false)]
    public void GreenMatterRuleMatchesSpecification(bool closed, string task, bool expected) =>
        Assert.Equal(expected, DomainRules.IsGreenMatter(closed, task));
}
