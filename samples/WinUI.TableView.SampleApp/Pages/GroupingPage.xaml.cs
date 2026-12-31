using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class GroupingPage : Page
{
    public GroupingPage()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        FocusManager.GotFocus += OnFocusChanged;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        FocusManager.GotFocus -= OnFocusChanged;
    }

    private void OnFocusChanged(object? sender, FocusManagerGotFocusEventArgs e)
    {
        focusedGroupText.Text = e.NewFocusedElement is TableViewGroupHeaderRow { GroupInfo: { } group }
            ? $"{group.Key} ({group.Count} rows)"
            : "none";
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is not ExampleViewModel viewModel) return;

        viewModel.Items = [.. ExampleViewModel.ItemsList.Take(300)];
        ApplyGrouping();
    }

    private void OnGroupByChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyGrouping();
    }

    private void OnLargestFirstToggled(object sender, RoutedEventArgs e)
    {
        ApplyGrouping();
    }

    private void ApplyGrouping()
    {
        if (tableView is null || largestFirst is null) return;

        string[] properties = groupBy.SelectedIndex switch
        {
            0 => [nameof(ExampleModel.Department)],
            1 => [nameof(ExampleModel.Designation)],
            2 => [nameof(ExampleModel.Department), nameof(ExampleModel.Designation)],
            _ => []
        };

        tableView.UngroupAll();

        foreach (var property in properties)
        {
            tableView.GroupDescriptions.Add(largestFirst.IsOn
                ? new GroupDescription(property, SortDirection.Descending) { SortMode = GroupSortMode.Count }
                : new GroupDescription(property));
        }
    }

    private void OnExpandAllClicked(object sender, RoutedEventArgs e)
    {
        SetGroupState(TableViewGroupState.Expanded);
    }

    private void OnCollapseAllClicked(object sender, RoutedEventArgs e)
    {
        SetGroupState(TableViewGroupState.Collapsed);
    }

    private void SetGroupState(TableViewGroupState state)
    {
        var groupings = tableView.GroupDescriptions.ToList();

        tableView.DefaultGroupState = state;

        // Grouping again drops what was expanded or collapsed by hand, so every group takes the new default.
        tableView.GroupDescriptions.Clear();

        foreach (var grouping in groupings)
        {
            tableView.GroupDescriptions.Add(grouping);
        }
    }
}
