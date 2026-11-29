using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class SemanticZoomPage : Page
{
    public SemanticZoomPage()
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

        // CollectionGroups is null while ungrouped, and a new collection once grouped again.
        groupsView.ItemsSource = tableView.CollectionView.CollectionGroups;
    }

    private void OnGroupByChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is not null)
        {
            ApplyGrouping();
        }
    }

    private void OnToggleViewClicked(object sender, RoutedEventArgs e)
    {
        semanticZoom.ToggleActiveView();
    }
}

public static class GroupTiles
{
    public static string Label(object? group) => GroupVisuals.Label((group as TableViewGroupInfo)?.Key);

    public static string People(object? group) => GroupVisuals.People((group as TableViewGroupInfo)?.Count ?? 0);
}
