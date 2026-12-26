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
        var layout = tableView.Columns
            .OrderBy(column => column.Order ?? 0)
            .Select(column => new ColumnLayout
            {
                Name = $"{column.Header}",
                Width = column.Width.Value,
                Unit = column.Width.GridUnitType,
                IsVisible = column.Visibility == Visibility.Visible,
                Sort = column.SortDirection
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

            if (saved.Sort is { } direction && column is TableViewBoundColumn { Binding.Path.Path: var path })
            {
                column.SortDirection = direction;
                tableView.SortDescriptions.Add(new SortDescription(path, direction));
            }
        }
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

public sealed class ColumnLayout
{
    public string Name { get; set; } = string.Empty;

    public double Width { get; set; }

    public GridUnitType Unit { get; set; }

    public bool IsVisible { get; set; }

    public SortDirection? Sort { get; set; }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(List<ColumnLayout>))]
internal sealed partial class LayoutJsonContext : JsonSerializerContext;
