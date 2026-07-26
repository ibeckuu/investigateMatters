using System.Windows;
using InvestigateMatters.Infrastructure;

namespace InvestigateMatters.Desktop;

public partial class App : System.Windows.Application
{
    private Mutex? singleInstanceMutex;
    private bool ownsSingleInstanceMutex;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        singleInstanceMutex = new Mutex(true, "InvestigateMatters.Desktop.SingleInstance",
            out var createdNew);
        ownsSingleInstanceMutex = createdNew;
        if (!createdNew)
        {
            MessageBox.Show("調査依頼品管理アプリは既に起動しています。", "起動確認",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        try
        {
            var services = ApplicationComposition.Create();
            await services.DatabaseInitializer.InitializeAsync();
            var window = new MainWindow(services);
            MainWindow = window;
            window.Show();
        }
        catch (Exception exception)
        {
            MessageBox.Show($"アプリを起動できませんでした。\n{exception.Message}", "起動エラー",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (singleInstanceMutex is not null && ownsSingleInstanceMutex)
        {
            singleInstanceMutex.ReleaseMutex();
        }

        singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
