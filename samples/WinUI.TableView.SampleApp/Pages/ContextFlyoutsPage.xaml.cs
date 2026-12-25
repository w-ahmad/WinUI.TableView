using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;
using Windows.ApplicationModel.DataTransfer;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class ContextFlyoutsPage : Page
{
    public ObservableCollection<ExampleModel> Items => (ObservableCollection<ExampleModel>)tableView.ItemsSource!;

    public ContextFlyoutsPage()
    {
        InitializeComponent();
    }

    private void OnCellContextFlyoutOpening(object sender, TableViewCellContextFlyoutEventArgs e)
    {
        lastFlyout.Text = $"Cell flyout: row {e.Slot.Row + 1}, {e.Cell.Column?.Header}";

        if (e.Flyout is MenuFlyout flyout)
        {
            foreach (var item in flyout.Items)
            {
                // The slot, not the cell element: on Uno, putting an element of the visual tree into another
                // element's Tag moves its DataContext inheritance to that element, and the cell goes blank.
                item.Tag = e.Slot;
            }
        }
    }

    private void OnCellMenuItemClicked(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var menuItem = sender as MenuFlyoutItem;

        if ((menuItem == copyCell || menuItem == copyCellWithHeader) && menuItem.Tag is TableViewCellSlot slot)
        {
            var content = tableView.GetCellsContent([slot], menuItem == copyCellWithHeader);

            CopyToClipboard(content);
        }
        else if (menuItem == deleteRow2)
        {
            tableView.CollectionView.Remove(deleteRow2.DataContext);
        }
    }

    private void OnRowContextFlyoutOpening(object sender, TableViewRowContextFlyoutEventArgs e)
    {
        var index = tableView.Items.IndexOf(e.Item);

        lastFlyout.Text = $"Row flyout: row {index + 1}";
        moveRowUp.IsEnabled = index > 0;
        moveRowDown.IsEnabled = index < tableView.Items.Count - 1;
    }

    private void OnRowMenuItemClicked(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var menuItem = sender as MenuFlyoutItem;

        if (menuItem == copyRow || menuItem == copyRowWithHeader)
        {
            var index = tableView.CollectionView.IndexOf(moveRowUp.DataContext);
            var content = tableView.GetRowsContent([index], menuItem == copyRowWithHeader);

            CopyToClipboard(content);
        }
        else if (menuItem == moveRowUp || menuItem == moveRowDown)
        {
            var oldIndex = tableView.CollectionView.IndexOf(moveRowUp.DataContext);
            var newIndex = oldIndex + (menuItem == moveRowUp ? -1 : +1);

            tableView.CollectionView.RemoveAt(oldIndex);
            tableView.CollectionView.Insert(newIndex, moveRowUp.DataContext);
        }
        else if (menuItem == deleteRow)
        {
            tableView.CollectionView.Remove(deleteRow.DataContext);
        }
    }

    private static void CopyToClipboard(string content)
    {
        var package = new DataPackage();

        package.SetText(content);
        Clipboard.SetContent(package);
    }
}
