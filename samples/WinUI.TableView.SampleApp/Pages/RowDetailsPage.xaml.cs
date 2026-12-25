using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class RowDetailsPage : Page
{
    public RowDetailsPage()
    {
        InitializeComponent();
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is not ExampleViewModel viewModel) return;

        viewModel.Items = [.. ExampleViewModel.ItemsList.Take(40)];

        // Once the table has the new items: a selected row shows its details.
        DispatcherQueue.TryEnqueue(() => tableView.SelectedIndex = 0);
    }
}
