using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class SelectionPage : Page
{
    private int _selectedCells;
    private ResourceDictionary? _indicatorResources;

    public SelectionPage()
    {
        InitializeComponent();

        selectionModes.ItemsSource = Enum.GetNames<ListViewSelectionMode>();
    }

    private void OnIndicatorToggled(object sender, RoutedEventArgs e)
    {
        if (hideIndicator.IsOn)
        {
            _indicatorResources = (ResourceDictionary)XamlReader.Load("""
                <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                    <x:Boolean x:Key="TableViewRowSelectionIndicatorVisualEnabled">False</x:Boolean>
                </ResourceDictionary>
                """);
            tableView.Resources.MergedDictionaries.Add(_indicatorResources);
        }
        else if (_indicatorResources is not null)
        {
            tableView.Resources.MergedDictionaries.Remove(_indicatorResources);
            _indicatorResources = null;
        }

        // Refresh ThemeResource references on rows that already have a template.
        var theme = tableView.RequestedTheme;
        tableView.RequestedTheme = tableView.ActualTheme == ElementTheme.Light ? ElementTheme.Dark : ElementTheme.Light;
        tableView.RequestedTheme = theme;
    }

    private void OnSelectionModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Enum.TryParse<ListViewSelectionMode>(selectionModes.SelectedItem as string, out var selectionMode))
        {
            tableView.SelectionMode = selectionMode;
        }
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        selectedRows.Text = tableView.SelectedItems.Count.ToString("N0");
        selectedItem.Text = tableView.SelectedItem is ExampleModel item ? $"#{item.Id} {item.FullName}" : "none";
    }

    private void OnCellSelectionChanged(object? sender, TableViewCellSelectionChangedEventArgs e)
    {
        _selectedCells += e.AddedCells.Count - e.RemovedCells.Count;
        selectedCells.Text = Math.Max(0, _selectedCells).ToString("N0");
    }

    private void OnSelectAllClicked(object sender, RoutedEventArgs e)
    {
        tableView.SelectAll();
    }

    private void OnClearSelectionClicked(object sender, RoutedEventArgs e)
    {
        tableView.DeselectAll();
    }
}
