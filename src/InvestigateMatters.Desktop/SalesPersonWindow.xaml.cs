using System.Windows;
using InvestigateMatters.Application;

namespace InvestigateMatters.Desktop;

public partial class SalesPersonWindow : Window
{
    private readonly IMasterDataService service;
    private readonly int id;

    public SalesPersonDto? Result { get; private set; }

    public SalesPersonWindow(IMasterDataService service, SalesPersonDto? value)
    {
        this.service = service;
        InitializeComponent();
        id = value?.SalesPersonId ?? 0;
        IdText.Text = id == 0 ? "新規" : id.ToString();
        KanjiLastText.Text = value?.KanjiLast ?? string.Empty;
        KanjiFirstText.Text = value?.KanjiFirst ?? string.Empty;
        KanaLastText.Text = value?.KanaLast ?? string.Empty;
        KanaFirstText.Text = value?.KanaFirst ?? string.Empty;
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Result = await service.SaveSalesPersonAsync(new SalesPersonDto(
                id, KanjiLastText.Text, KanjiFirstText.Text,
                KanaLastText.Text, KanaFirstText.Text));
            DialogResult = true;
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
