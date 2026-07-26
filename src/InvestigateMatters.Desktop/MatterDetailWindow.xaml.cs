using System.Windows;
using System.Windows.Input;
using InvestigateMatters.Application;
using InvestigateMatters.Infrastructure;
using Microsoft.Win32;

namespace InvestigateMatters.Desktop;

public partial class MatterDetailWindow : Window
{
    private readonly ApplicationServices services;
    private readonly int? matterId;
    private readonly MatterEditorViewModel viewModel;

    public MatterDetailWindow(ApplicationServices services, int? matterId)
    {
        this.services = services;
        this.matterId = matterId;
        InitializeComponent();
        viewModel = new MatterEditorViewModel(services.Matters, services.Masters);
        DataContext = viewModel;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e) =>
        await RunAsync(() => viewModel.LoadAsync(matterId));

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

    private async void EditItem_Click(object sender, RoutedEventArgs e)
    {
        if (viewModel.SelectedItem is not null)
        {
            await OpenItemAsync(viewModel.SelectedItem);
        }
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

    private async Task OpenItemAsync(ItemDto dto)
    {
        var dialog = new ItemWindow(services.Masters, dto) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Result is not null)
        {
            await viewModel.RefreshMastersAsync(selectedItemNumber: dialog.Result.ItemNumber);
        }
    }

    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            FileName = $"案件一覧表_{DateTime.Now:yyyyMMddHHmmss}.xlsx",
            DefaultExt = ".xlsx",
            Filter = "Excelブック (*.xlsx)|*.xlsx",
            OverwritePrompt = true,
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        await RunAsync(async () =>
        {
            var template = System.IO.Path.Combine(AppContext.BaseDirectory, "matters_template.xlsx");
            await services.ExcelExport.ExportMattersAsync(
                dialog.FileName, template, DateOnly.FromDateTime(DateTime.Today));
            MessageBox.Show(this, "Excelを保存しました。", "出力完了");
        });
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
