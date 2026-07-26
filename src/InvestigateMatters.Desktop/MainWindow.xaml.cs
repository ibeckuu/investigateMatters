using System.Windows;
using System.Windows.Input;
using InvestigateMatters.Application;
using InvestigateMatters.Infrastructure;
using Microsoft.Win32;

namespace InvestigateMatters.Desktop;

public partial class MainWindow : Window
{
    private readonly ApplicationServices services;
    private readonly MainViewModel viewModel;

    public MainWindow(ApplicationServices services)
    {
        this.services = services;
        InitializeComponent();
        viewModel = new MainViewModel(services.Matters, services.Handlings, services.Masters);
        DataContext = viewModel;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e) =>
        await RunAsync(viewModel.InitializeAsync);

    private async void MatterUnclosed_Checked(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.IncludeClosedMatters = false;
            await RunAsync(vm.RefreshMattersAsync);
        }
    }

    private async void MatterAll_Checked(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.IncludeClosedMatters = true;
            await RunAsync(vm.RefreshMattersAsync);
        }
    }

    private async void HandlingUnclosed_Checked(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.IncludeClosedHandlings = false;
            await RunAsync(vm.RefreshHandlingsAsync);
        }
    }

    private async void HandlingAll_Checked(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.IncludeClosedHandlings = true;
            await RunAsync(vm.RefreshHandlingsAsync);
        }
    }

    private async void RefreshMatters_Click(object sender, RoutedEventArgs e) =>
        await RunAsync(viewModel.RefreshMattersAsync);

    private async void ClearMatterFilters_Click(object sender, RoutedEventArgs e)
    {
        viewModel.SelectedSalesPersonFilter = null;
        viewModel.SelectedItemFilter = null;
        await RunAsync(viewModel.RefreshMattersAsync);
    }

    private async void RefreshHandlings_Click(object sender, RoutedEventArgs e) =>
        await RunAsync(viewModel.RefreshHandlingsAsync);

    private void NewMatter_Click(object sender, RoutedEventArgs e) => OpenMatter(null);

    private void MatterDetail_Click(object sender, RoutedEventArgs e)
    {
        if (viewModel.SelectedMatter is not null)
        {
            OpenMatter(viewModel.SelectedMatter.MatterId);
        }
    }

    private void MatterGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e) =>
        MatterDetail_Click(sender, e);

    private void NewHandling_Click(object sender, RoutedEventArgs e) => OpenHandling(null);

    private void HandlingDetail_Click(object sender, RoutedEventArgs e)
    {
        if (viewModel.SelectedHandling is not null)
        {
            OpenHandling(viewModel.SelectedHandling.HandlingId);
        }
    }

    private void HandlingGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e) =>
        HandlingDetail_Click(sender, e);

    private void OpenMatter(int? id)
    {
        var window = new MatterDetailWindow(services, id) { Owner = this };
        if (window.ShowDialog() == true)
        {
            _ = RunAsync(async () =>
            {
                await viewModel.RefreshMastersAsync();
                await viewModel.RefreshMattersAsync();
            });
        }
    }

    private void OpenHandling(int? id)
    {
        var window = new HandlingDetailWindow(services, id) { Owner = this };
        if (window.ShowDialog() == true)
        {
            _ = RunAsync(async () =>
            {
                await viewModel.RefreshMastersAsync();
                await viewModel.RefreshHandlingsAsync();
            });
        }
    }

    private async void ExportMatters_Click(object sender, RoutedEventArgs e)
    {
        var path = SelectOutputPath($"案件一覧表_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        if (path is null)
        {
            return;
        }

        var templatePath = System.IO.Path.Combine(AppContext.BaseDirectory, "matters_template.xlsx");
        await RunAsync(async () =>
        {
            await services.ExcelExport.ExportMattersAsync(
                path, templatePath, DateOnly.FromDateTime(DateTime.Today));
            MessageBox.Show(this, $"Excelを保存しました。\n{path}", "出力完了",
                MessageBoxButton.OK, MessageBoxImage.Information);
        });
    }

    private async void ExportHandlings_Click(object sender, RoutedEventArgs e)
    {
        var path = SelectOutputPath($"調査依頼品処理一覧_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        if (path is null)
        {
            return;
        }

        await RunAsync(async () =>
        {
            await services.ExcelExport.ExportItemHandlingAsync(path);
            MessageBox.Show(this, $"Excelを保存しました。\n{path}", "出力完了",
                MessageBoxButton.OK, MessageBoxImage.Information);
        });
    }

    private static string? SelectOutputPath(string fileName)
    {
        var dialog = new SaveFileDialog
        {
            FileName = fileName,
            DefaultExt = ".xlsx",
            Filter = "Excelブック (*.xlsx)|*.xlsx",
            AddExtension = true,
            OverwritePrompt = true,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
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
