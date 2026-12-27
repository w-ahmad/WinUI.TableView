using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class SaveLayoutPage : Page
{
    private string _defaultLayout = string.Empty;

    public SaveLayoutPage()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _defaultLayout = SaveLayout();
        savedLayout.Text = _defaultLayout;
    }

    private string SaveLayout()
    {
        // The first sort decides the order, and each next one the order of the rows that are equal so far.
        var sorts = tableView.SortDescriptions.Select(sort => sort.PropertyName).ToList();
        var layout = tableView.Columns
            .OrderBy(column => column.Order ?? 0)
            .Select(column => new ColumnLayout
            {
                Name = $"{column.Header}",
                Width = column.Width.Value,
                Unit = column.Width.GridUnitType,
                IsVisible = column.Visibility == Visibility.Visible,
                Sort = column.SortDirection,
                SortOrder = column.SortDirection is null ? null : sorts.IndexOf(GetPropertyName(column))
            })
            .ToList();

        return JsonSerializer.Serialize(layout, LayoutJsonContext.Default.ListColumnLayout);
    }

    private void RestoreLayout(string json)
    {
        var layout = JsonSerializer.Deserialize(json, LayoutJsonContext.Default.ListColumnLayout) ?? [];

        tableView.ClearAllSorting();

        for (var i = 0; i < layout.Count; i++)
        {
            var saved = layout[i];

            if (tableView.Columns.FirstOrDefault(column => $"{column.Header}" == saved.Name) is not { } column) continue;

            column.Order = i;
            column.Width = new GridLength(saved.Width, saved.Unit);
            column.Visibility = saved.IsVisible ? Visibility.Visible : Visibility.Collapsed;
        }

        foreach (var saved in layout.Where(saved => saved.Sort is not null).OrderBy(saved => saved.SortOrder))
        {
            if (tableView.Columns.FirstOrDefault(column => $"{column.Header}" == saved.Name) is not { } column) continue;

            column.SortDirection = saved.Sort;
            tableView.SortDescriptions.Add(new RestoredSort(column, GetPropertyName(column), saved.Sort!.Value));
        }
    }

    private static string? GetPropertyName(TableViewColumn column)
    {
        return (column as TableViewBoundColumn)?.Binding.Path.Path;
    }

    private void OnClearSorting(object? sender, TableViewClearSortingEventArgs e)
    {
        // A column header only removes the sort it added itself, so remove the restored one once the arrow is gone.
        DispatcherQueue.TryEnqueue(() =>
        {
            foreach (var sort in tableView.SortDescriptions.OfType<RestoredSort>().Where(sort => sort.IsStale).ToList())
            {
                tableView.SortDescriptions.Remove(sort);
            }
        });
    }

    private void OnSaveClicked(object sender, RoutedEventArgs e)
    {
        savedLayout.Text = SaveLayout();
    }

    private void OnRestoreClicked(object sender, RoutedEventArgs e)
    {
        RestoreLayout(savedLayout.Text);
    }

    private void OnResetClicked(object sender, RoutedEventArgs e)
    {
        RestoreLayout(_defaultLayout);
    }

    private void OnMixUpClicked(object sender, RoutedEventArgs e)
    {
        var columns = tableView.Columns.ToArray();
        var hidden = Random.Shared.Next(columns.Length);

        Random.Shared.Shuffle(columns);

        for (var i = 0; i < columns.Length; i++)
        {
            columns[i].Order = i;
            columns[i].Width = new GridLength(Random.Shared.Next(100, 260));
            columns[i].Visibility = i == hidden ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}

/// <summary>
/// A sort that was restored for a column.
/// </summary>
public sealed class RestoredSort(TableViewColumn column, string? propertyName, SortDirection direction) : SortDescription(propertyName, direction)
{
    public bool IsStale => column.SortDirection != Direction;
}

public sealed class ColumnLayout
{
    public string Name { get; set; } = string.Empty;

    public double Width { get; set; }

    public GridUnitType Unit { get; set; }

    public bool IsVisible { get; set; }

    public SortDirection? Sort { get; set; }

    public int? SortOrder { get; set; }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(List<ColumnLayout>))]
internal sealed partial class LayoutJsonContext : JsonSerializerContext;
