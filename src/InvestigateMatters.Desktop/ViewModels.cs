using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using InvestigateMatters.Application;
using InvestigateMatters.Domain;

namespace InvestigateMatters.Desktop;

public sealed partial class MainViewModel(
    IInvestigateMatterService mattersService,
    IItemHandlingService handlingService,
    IMasterDataService masterDataService) : ObservableObject
{
    public ObservableCollection<MatterListItemDto> Matters { get; } = [];
    public ObservableCollection<HandlingListItemDto> Handlings { get; } = [];
    public ObservableCollection<SalesPersonDto> SalesPersons { get; } = [];
    public ObservableCollection<ItemDto> Items { get; } = [];

    [ObservableProperty]
    private MatterListItemDto? selectedMatter;

    [ObservableProperty]
    private HandlingListItemDto? selectedHandling;

    [ObservableProperty]
    private SalesPersonDto? selectedSalesPersonFilter;

    [ObservableProperty]
    private ItemDto? selectedItemFilter;

    [ObservableProperty]
    private bool includeClosedMatters;

    [ObservableProperty]
    private bool includeClosedHandlings;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    public async Task InitializeAsync()
    {
        await RefreshMastersAsync();
        await Task.WhenAll(RefreshMattersAsync(), RefreshHandlingsAsync());
    }

    public async Task RefreshMastersAsync()
    {
        var sales = await masterDataService.SearchSalesPersonsAsync(null);
        var items = await masterDataService.SearchItemsAsync(null);
        Replace(SalesPersons, sales);
        Replace(Items, items);
    }

    public async Task RefreshMattersAsync()
    {
        await RunBusyAsync(async () =>
        {
            var rows = await mattersService.SearchAsync(new MatterSearchCondition(
                IncludeClosedMatters,
                SelectedSalesPersonFilter?.SalesPersonId,
                SelectedItemFilter?.ItemNumber));
            Replace(Matters, rows);
            StatusMessage = $"案件 {rows.Count}件";
        });
    }

    public async Task RefreshHandlingsAsync()
    {
        await RunBusyAsync(async () =>
        {
            var rows = await handlingService.SearchAsync(
                new HandlingSearchCondition(IncludeClosedHandlings));
            Replace(Handlings, rows);
            StatusMessage = $"調査依頼品処理 {rows.Count}件";
        });
    }

    private async Task RunBusyAsync(Func<Task> action)
    {
        try
        {
            IsBusy = true;
            await action();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (var value in values)
        {
            target.Add(value);
        }
    }
}

public sealed partial class MatterEditorViewModel : ObservableObject
{
    private readonly IInvestigateMatterService matterService;
    private readonly IMasterDataService masterDataService;

    public ObservableCollection<SalesPersonDto> SalesPersons { get; } = [];
    public ObservableCollection<ItemDto> Items { get; } = [];
    public IReadOnlyList<string> Tasks { get; } = DomainRules.StandardTasks;

    [ObservableProperty] private int matterId;
    [ObservableProperty] private SalesPersonDto? selectedSalesPerson;
    [ObservableProperty] private string customerName = string.Empty;
    [ObservableProperty] private string? complaintSheetNumber;
    [ObservableProperty] private string? tecAcceptNumber;
    [ObservableProperty] private string? task;
    [ObservableProperty] private ItemDto? selectedItem;
    [ObservableProperty] private DateTime? entryDate = DateTime.Today;
    [ObservableProperty] private DateTime? dueDate;
    [ObservableProperty] private DateTime? receiveDate;
    [ObservableProperty] private DateTime? firstActionDate;
    [ObservableProperty] private string? firstAction;
    [ObservableProperty] private string? situation;
    [ObservableProperty] private int? complaintNumber;
    [ObservableProperty] private DateTime? complaintOpenDate;
    [ObservableProperty] private DateTime? ltdShippingDate;
    [ObservableProperty] private DateTime? ltdAnswerDate;
    [ObservableProperty] private string? ltdAnswer;
    [ObservableProperty] private bool isClosed;

    public MatterEditorViewModel(
        IInvestigateMatterService matterService,
        IMasterDataService masterDataService)
    {
        this.matterService = matterService;
        this.masterDataService = masterDataService;
    }

    public async Task LoadAsync(int? id)
    {
        await RefreshMastersAsync();
        if (!id.HasValue)
        {
            return;
        }

        var dto = await matterService.GetAsync(id.Value)
            ?? throw new InvalidOperationException("案件が見つかりません。");
        MatterId = dto.MatterId;
        SelectedSalesPerson = SalesPersons.FirstOrDefault(x => x.SalesPersonId == dto.SalesPersonId);
        CustomerName = dto.CustomerName;
        ComplaintSheetNumber = dto.ComplaintSheetNumber;
        TecAcceptNumber = dto.TecAcceptNumber;
        Task = dto.Task;
        SelectedItem = Items.FirstOrDefault(x => x.ItemNumber == dto.ItemNumber);
        EntryDate = ToDateTime(dto.EntryDate);
        DueDate = ToDateTime(dto.DueDate);
        ReceiveDate = ToDateTime(dto.ReceiveDate);
        FirstActionDate = ToDateTime(dto.FirstActionDate);
        FirstAction = dto.FirstAction;
        Situation = dto.Situation;
        ComplaintNumber = dto.ComplaintNumber;
        ComplaintOpenDate = ToDateTime(dto.ComplaintOpenDate);
        LtdShippingDate = ToDateTime(dto.LtdShippingDate);
        LtdAnswerDate = ToDateTime(dto.LtdAnswerDate);
        LtdAnswer = dto.LtdAnswer;
        IsClosed = dto.IsClosed;
    }

    public async Task<int> SaveAsync()
    {
        var dto = new MatterEditDto
        {
            MatterId = MatterId,
            SalesPersonId = SelectedSalesPerson?.SalesPersonId ?? 0,
            CustomerName = CustomerName,
            ComplaintSheetNumber = ComplaintSheetNumber,
            TecAcceptNumber = TecAcceptNumber,
            Task = Task,
            ItemNumber = SelectedItem?.ItemNumber ?? 0,
            EntryDate = ToDateOnly(EntryDate) ?? default,
            DueDate = ToDateOnly(DueDate),
            ReceiveDate = ToDateOnly(ReceiveDate),
            FirstActionDate = ToDateOnly(FirstActionDate),
            FirstAction = FirstAction,
            Situation = Situation,
            ComplaintNumber = ComplaintNumber,
            ComplaintOpenDate = ToDateOnly(ComplaintOpenDate),
            LtdShippingDate = ToDateOnly(LtdShippingDate),
            LtdAnswerDate = ToDateOnly(LtdAnswerDate),
            LtdAnswer = LtdAnswer,
            IsClosed = IsClosed,
        };
        MatterId = await matterService.SaveAsync(dto);
        return MatterId;
    }

    public async Task RefreshMastersAsync(int? selectedSalesId = null, int? selectedItemNumber = null)
    {
        selectedSalesId ??= SelectedSalesPerson?.SalesPersonId;
        selectedItemNumber ??= SelectedItem?.ItemNumber;
        Replace(SalesPersons, await masterDataService.SearchSalesPersonsAsync(null));
        Replace(Items, await masterDataService.SearchItemsAsync(null));
        SelectedSalesPerson = SalesPersons.FirstOrDefault(x => x.SalesPersonId == selectedSalesId);
        SelectedItem = Items.FirstOrDefault(x => x.ItemNumber == selectedItemNumber);
    }

    private static DateTime? ToDateTime(DateOnly? value) =>
        value?.ToDateTime(TimeOnly.MinValue);

    private static DateOnly? ToDateOnly(DateTime? value) =>
        value.HasValue ? DateOnly.FromDateTime(value.Value) : null;

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (var value in values)
        {
            target.Add(value);
        }
    }
}

public sealed partial class HandlingEditorViewModel : ObservableObject
{
    private readonly IItemHandlingService handlingService;
    private readonly IMasterDataService masterDataService;

    public ObservableCollection<SalesPersonDto> SalesPersons { get; } = [];
    public ObservableCollection<ItemDto> Items { get; } = [];

    [ObservableProperty] private int handlingId;
    [ObservableProperty] private DateTime? entryDate = DateTime.Today;
    [ObservableProperty] private DateTime? receiveDate;
    [ObservableProperty] private SalesPersonDto? selectedSalesPerson;
    [ObservableProperty] private ItemDto? selectedItem;
    [ObservableProperty] private int receiveQty;
    [ObservableProperty] private int afQty;
    [ObservableProperty] private bool isClosed;
    [ObservableProperty] private DateTime? handlingDate;
    [ObservableProperty] private int returnToSalesQty;
    [ObservableProperty] private int returnToWarehouseQty;
    [ObservableProperty] private int returnToLtdQty;
    [ObservableProperty] private int scrapeQty;
    [ObservableProperty] private string? handlingDetail;

    public HandlingEditorViewModel(
        IItemHandlingService handlingService,
        IMasterDataService masterDataService)
    {
        this.handlingService = handlingService;
        this.masterDataService = masterDataService;
    }

    public async Task LoadAsync(int? id)
    {
        await RefreshMastersAsync();
        if (!id.HasValue)
        {
            return;
        }

        var dto = await handlingService.GetAsync(id.Value)
            ?? throw new InvalidOperationException("調査依頼品処理が見つかりません。");
        HandlingId = dto.HandlingId;
        EntryDate = ToDateTime(dto.EntryDate);
        ReceiveDate = ToDateTime(dto.ReceiveDate);
        SelectedSalesPerson = SalesPersons.FirstOrDefault(x => x.SalesPersonId == dto.SalesPersonId);
        SelectedItem = Items.FirstOrDefault(x => x.ItemNumber == dto.ItemNumber);
        ReceiveQty = dto.ReceiveQty;
        AfQty = dto.AfQty;
        IsClosed = dto.IsClosed;
        HandlingDate = ToDateTime(dto.HandlingDate);
        ReturnToSalesQty = dto.ReturnToSalesQty;
        ReturnToWarehouseQty = dto.ReturnToWarehouseQty;
        ReturnToLtdQty = dto.ReturnToLtdQty;
        ScrapeQty = dto.ScrapeQty;
        HandlingDetail = dto.HandlingDetail;
    }

    public async Task<int> SaveAsync()
    {
        var dto = new HandlingEditDto
        {
            HandlingId = HandlingId,
            EntryDate = ToDateOnly(EntryDate) ?? default,
            ReceiveDate = ToDateOnly(ReceiveDate),
            SalesPersonId = SelectedSalesPerson?.SalesPersonId ?? 0,
            ItemNumber = SelectedItem?.ItemNumber ?? 0,
            ReceiveQty = ReceiveQty,
            AfQty = AfQty,
            IsClosed = IsClosed,
            HandlingDate = ToDateOnly(HandlingDate),
            ReturnToSalesQty = ReturnToSalesQty,
            ReturnToWarehouseQty = ReturnToWarehouseQty,
            ReturnToLtdQty = ReturnToLtdQty,
            ScrapeQty = ScrapeQty,
            HandlingDetail = HandlingDetail,
        };
        HandlingId = await handlingService.SaveAsync(dto);
        return HandlingId;
    }

    public async Task RefreshMastersAsync(int? selectedSalesId = null, int? selectedItemNumber = null)
    {
        selectedSalesId ??= SelectedSalesPerson?.SalesPersonId;
        selectedItemNumber ??= SelectedItem?.ItemNumber;
        Replace(SalesPersons, await masterDataService.SearchSalesPersonsAsync(null));
        Replace(Items, await masterDataService.SearchItemsAsync(null));
        SelectedSalesPerson = SalesPersons.FirstOrDefault(x => x.SalesPersonId == selectedSalesId);
        SelectedItem = Items.FirstOrDefault(x => x.ItemNumber == selectedItemNumber);
    }

    private static DateTime? ToDateTime(DateOnly? value) =>
        value?.ToDateTime(TimeOnly.MinValue);

    private static DateOnly? ToDateOnly(DateTime? value) =>
        value.HasValue ? DateOnly.FromDateTime(value.Value) : null;

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (var value in values)
        {
            target.Add(value);
        }
    }
}
