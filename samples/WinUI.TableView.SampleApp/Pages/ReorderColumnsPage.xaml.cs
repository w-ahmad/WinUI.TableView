using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class ReorderColumnsPage : Page
{
    private readonly List<TableViewColumn> _initialOrder = [];

    public ReorderColumnsPage()
    {
        InitializeComponent();
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is not ExampleViewModel viewModel) return;

        viewModel.Items = [.. ExampleViewModel.ItemsList.Take(100)];
    }

    private void OnColumnReordering(object sender, TableViewColumnReorderingEventArgs e)
    {
        RememberInitialOrder();

        if (keepIdFirst.IsOn && (e.Column.Header is "Id" || e.DropIndex == 0))
        {
            e.Cancel = true;
            lastMove.Text = $"Refused to move {e.Column.Header}: Id stays first.";
        }
    }

    private void OnColumnReordered(object sender, TableViewColumnReorderedEventArgs e)
    {
        lastMove.Text = $"{e.Column.Header} is now column {e.Index + 1}.";
    }

    private void OnSortColumnsClicked(object sender, RoutedEventArgs e)
    {
        RememberInitialOrder();
        SetOrder(tableView.Columns
            .OrderBy(column => keepIdFirst.IsOn && column.Header is "Id" ? 0 : 1)
            .ThenBy(column => column.Header?.ToString()));
        lastMove.Text = "Sorted the columns by name.";
    }

    private void OnResetClicked(object sender, RoutedEventArgs e)
    {
        SetOrder(_initialOrder);
        lastMove.Text = "Back to the initial order.";
    }

    private static void SetOrder(IEnumerable<TableViewColumn> columns)
    {
        var order = 0;

        foreach (var column in columns.ToList())
        {
            column.Order = order++;
        }
    }

    private void RememberInitialOrder()
    {
        if (_initialOrder.Count == 0)
        {
            _initialOrder.AddRange(tableView.Columns.VisibleColumns);
        }
    }
}
