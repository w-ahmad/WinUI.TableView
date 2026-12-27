using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class ColumnVisibilityPage : Page
{
    private static readonly string[][] _columnSets =
    [
        ["Id", "First Name", "Last Name", "Email", "Address", "Department", "Designation", "Is Active"],
        ["Id", "First Name", "Last Name", "Email", "Address"],
        ["Id", "First Name", "Last Name", "Department", "Designation", "Is Active"]
    ];

    public ColumnVisibilityPage()
    {
        InitializeComponent();
        ShowSummary();
    }

    private void OnChooserOpening(object sender, object e)
    {
        chooser.ItemsSource = tableView.Columns.Select(column => new ColumnChoice(column)).ToList();
    }

    private void OnChoiceClicked(object sender, RoutedEventArgs e)
    {
        columnSet.SelectedIndex = -1;
        ShowSummary();
    }

    private void OnColumnSetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (columnSet.SelectedIndex < 0) return;

        var shown = _columnSets[columnSet.SelectedIndex];

        foreach (var column in tableView.Columns)
        {
            column.Visibility = shown.Contains(column.Header as string) ? Visibility.Visible : Visibility.Collapsed;
        }

        ShowSummary();
    }

    private void ShowSummary()
    {
        summary.Text = $"{tableView.Columns.VisibleColumns.Count} of {tableView.Columns.Count} columns shown";
    }
}

/// <summary>
/// A column in the chooser. Checking it shows the column.
/// </summary>
public sealed partial class ColumnChoice(TableViewColumn column)
{
    public string Name { get; } = $"{column.Header}";

    public bool? IsVisible
    {
        get => column.Visibility == Visibility.Visible;
        set => column.Visibility = value is true ? Visibility.Visible : Visibility.Collapsed;
    }
}
