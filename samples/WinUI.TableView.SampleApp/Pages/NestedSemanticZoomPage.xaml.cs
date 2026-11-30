using Microsoft.UI.Xaml;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Controls;
using Windows.UI.Text;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class NestedSemanticZoomPage : Page
{
    public NestedSemanticZoomPage()
    {
        InitializeComponent();
        ApplyGrouping();
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is ExampleViewModel viewModel)
        {
            viewModel.Items = [.. ExampleViewModel.ItemsList.Take(2000)];
        }
    }

    private void ApplyGrouping()
    {
        tableView.UngroupAll();
        tableView.GroupDescriptions.Add(new GroupDescription(groupBy.SelectedItem as string));

        if (thenBy.SelectedIndex > 0 && !Equals(thenBy.SelectedItem, groupBy.SelectedItem))
        {
            tableView.GroupDescriptions.Add(new GroupDescription(thenBy.SelectedItem as string));
        }

        // CollectionGroups is null while ungrouped, and a new collection once grouped again.
        groupsView.ItemsSource = tableView.CollectionView.CollectionGroups;
    }

    private void OnGroupByChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is not null && thenBy is not null)
        {
            ApplyGrouping();
        }
    }

    private void OnToggleViewClicked(object sender, RoutedEventArgs e)
    {
        semanticZoom.ToggleActiveView();
    }
}

public static class NestedGroupTiles
{
    public static Thickness Indent(object? group) => new(((group as TableViewGroupInfo)?.Level ?? 0) * 24, 0, 0, 0);

    public static FontWeight Weight(object? group) => (group as TableViewGroupInfo)?.Level is > 0 ? FontWeights.Normal : FontWeights.SemiBold;
}
