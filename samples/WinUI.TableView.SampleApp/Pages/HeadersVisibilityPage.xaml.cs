using Microsoft.UI.Xaml.Controls;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class HeadersVisibilityPage : Page
{
    public HeadersVisibilityPage()
    {
        InitializeComponent();
    }

    private void OnHeadersVisibilityChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is null) return;

        // By index: under Native AOT the selected item may not cast back to RadioButton.
        tableView.HeadersVisibility = headersVisibility.SelectedIndex switch
        {
            1 => TableViewHeadersVisibility.Columns,
            2 => TableViewHeadersVisibility.Rows,
            3 => TableViewHeadersVisibility.None,
            _ => TableViewHeadersVisibility.All
        };
    }
}
