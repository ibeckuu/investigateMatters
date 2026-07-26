using System.Windows;
using System.Windows.Input;
using InvestigateMatters.Application;
using InvestigateMatters.Infrastructure;

namespace InvestigateMatters.Desktop;

public partial class HandlingDetailWindow : Window
{
    private readonly ApplicationServices services;
    private readonly int? handlingId;
    private readonly HandlingEditorViewModel viewModel;

    public HandlingDetailWindow(ApplicationServices services, int? handlingId)
    {
        this.services = services;
        this.handlingId = handlingId;
        InitializeComponent();
        viewModel = new HandlingEditorViewModel(services.Handlings, services.Masters);
        DataContext = viewModel;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e) =>
        await RunAsync(() => viewModel.LoadAsync(handlingId));

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        await RunAsync(async () =>
        {
            await viewModel.SaveAsync();
            DialogResult = true;
        });
    }

    private async void NewSalesPerson_Click(object sender, RoutedEventArgs e) =>
        await OpenSalesPersonAsync(null);

    private async void EditSalesPerson_Click(object sender, RoutedEventArgs e)
    {
        if (viewModel.SelectedSalesPerson is not null)
        {
            await OpenSalesPersonAsync(viewModel.SelectedSalesPerson);
        }
    }

    private async Task OpenSalesPersonAsync(SalesPersonDto? dto)
    {
        var dialog = new SalesPersonWindow(services.Masters, dto) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Result is not null)
        {
            await viewModel.RefreshMastersAsync(dialog.Result.SalesPersonId);
        }
    }

    private async void SalesPersonCombo_LostKeyboardFocus(
        object sender, KeyboardFocusChangedEventArgs e)
    {
        if (viewModel.SelectedSalesPerson is null
            && !string.IsNullOrWhiteSpace(SalesPersonCombo.Text)
            && MessageBox.Show(this, "営業担当者を新規登録しますか？", "確認",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            await OpenSalesPersonAsync(null);
        }
    }

    private async void NewItem_Click(object sender, RoutedEventArgs e)
    {
        var number = int.TryParse(ItemCombo.Text, out var value) ? value : 0;
        await OpenItemAsync(new ItemDto(number, string.Empty));
    }

    private async void EditItem_Click(object sender, RoutedEventArgs e)
    {
        if (viewModel.SelectedItem is null)
        {
            return;
        }

        await OpenItemAsync(viewModel.SelectedItem);
    }

    private async void ItemCombo_LostKeyboardFocus(
        object sender, KeyboardFocusChangedEventArgs e)
    {
        if (viewModel.SelectedItem is null
            && int.TryParse(ItemCombo.Text, out var number)
            && number is >= 1_000_000 and <= 9_999_999
            && MessageBox.Show(this, "アイテムを新規登録しますか？", "確認",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            await OpenItemAsync(new ItemDto(number, string.Empty));
        }
    }

    private async Task OpenItemAsync(ItemDto item)
    {
        var dialog = new ItemWindow(services.Masters, item) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Result is not null)
        {
            await viewModel.RefreshMastersAsync(selectedItemNumber: dialog.Result.ItemNumber);
        }
    }

    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (BusinessValidationException exception)
        {
            MessageBox.Show(this, string.Join("\n", exception.Errors), "入力内容を確認してください",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "エラー",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
