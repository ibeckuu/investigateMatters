using System.Windows;
using InvestigateMatters.Application;

namespace InvestigateMatters.Desktop;

public partial class ItemWindow : Window
{
    private readonly IMasterDataService service;

    public ItemDto? Result { get; private set; }

    public ItemWindow(IMasterDataService service, ItemDto value)
    {
        this.service = service;
        InitializeComponent();
        ItemNumberText.Text = value.ItemNumber == 0 ? string.Empty : value.ItemNumber.ToString();
        DescriptionText.Text = value.Description;
        ItemNumberText.IsReadOnly = value.ItemNumber != 0
            && !string.IsNullOrEmpty(value.Description);
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var itemNumber = int.TryParse(ItemNumberText.Text, out var value) ? value : 0;
            Result = await service.SaveItemAsync(new ItemDto(itemNumber, DescriptionText.Text));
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
