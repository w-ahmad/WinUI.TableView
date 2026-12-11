using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WinUI.TableView.Controls;
using static WinUI.TableView.Tests.TableViewRowHostTestHelpers;

namespace WinUI.TableView.Tests;

[TestClass]
public class TableViewColumnStylesTests
{
    private TableView? _tableView;

    [TestCleanup]
    public async Task CleanupAsync()
    {
        if (_tableView is not null)
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(_tableView);
        }
    }

    [UITestMethod]
    public async Task EveryBuiltInColumn_GivesItsElementsTheDefaultStyles()
    {
        var tableView = await CreateTableViewAsync(
            new TableViewTextColumn { Binding = Bind(nameof(ColumnTestItem.Name)) },
            new TableViewNumberColumn { Binding = Bind(nameof(ColumnTestItem.Amount)) },
            new TableViewComboBoxColumn { Binding = Bind(nameof(ColumnTestItem.SelectedOptionText)), ItemsSource = new List<string> { "A", "B" } },
            new TableViewDateColumn { Binding = Bind(nameof(ColumnTestItem.DueDate)) },
            new TableViewTimeColumn { Binding = Bind(nameof(ColumnTestItem.AppointmentTime)) },
            new TableViewHyperlinkColumn { Binding = Bind(nameof(ColumnTestItem.Link)) },
            new TableViewCheckBoxColumn { Binding = Bind(nameof(ColumnTestItem.IsEnabled)) },
            new TableViewToggleSwitchColumn { Binding = Bind(nameof(ColumnTestItem.IsEnabled)) });

        var elementStyles = new[]
        {
            TableViewColumnStyles.TextBlock,
            TableViewColumnStyles.NumberTextBlock,
            TableViewColumnStyles.TextBlock,
            TableViewColumnStyles.TextBlock,
            TableViewColumnStyles.TextBlock,
            TableViewColumnStyles.HyperlinkButton,
            TableViewColumnStyles.CheckBox,
            TableViewColumnStyles.ToggleSwitch,
        };

        var editingElementStyles = new[]
        {
            TableViewColumnStyles.TextBox,
            TableViewColumnStyles.NumberBox,
            TableViewColumnStyles.ComboBox,
            TableViewColumnStyles.DatePicker,
            TableViewColumnStyles.TimePicker,
            TableViewColumnStyles.TextBox,
        };

        var row = tableView.Rows.First(x => x.Index == 0);

        for (var i = 0; i < elementStyles.Length; i++)
        {
            Assert.IsNotNull(elementStyles[i], $"column {i}");
            Assert.AreSame(elementStyles[i], ((FrameworkElement)row.Cells[i].Content).Style, $"column {i}");
        }

        Assert.AreEqual(new Thickness(12, 0, 12, 0), ((TextBlock)row.Cells[0].Content).Margin);
        Assert.AreEqual(TextAlignment.Right, ((TextBlock)row.Cells[1].Content).TextAlignment);
        Assert.AreEqual(new Thickness(12, 0, 12, 0), ((TextBlock)row.Cells[1].Content).Margin);

        for (var i = 0; i < editingElementStyles.Length; i++)
        {
            var cell = row.Cells[i];
            tableView.CurrentCellSlot = new TableViewCellSlot(0, i);
            cell.PrepareForEdit(new RoutedEventArgs());
            await WaitForLayoutAsync(tableView);

            Assert.IsNotNull(editingElementStyles[i], $"column {i}");
            Assert.AreSame(editingElementStyles[i], ((FrameworkElement)cell.Content).Style, $"editing, column {i}");
            Assert.IsTrue(tableView.EndCellEditing(TableViewEditAction.Cancel, cell));
            tableView.SetIsEditing(false);
            await WaitForLayoutAsync(tableView);

            Assert.AreSame(elementStyles[i], ((FrameworkElement)cell.Content).Style, $"after editing, column {i}");
        }
    }

    [UITestMethod]
    public async Task ColumnStyles_WinOverTheDefaults_AndTheDefaultsComeBack()
    {
        var column = new TableViewTextColumn { Binding = Bind(nameof(ColumnTestItem.Name)) };
        var tableView = await CreateTableViewAsync(column);
        var cell = tableView.Rows.First(x => x.Index == 0).Cells[0];

        var elementStyle = new Style(typeof(TextBlock));
        var editingElementStyle = new Style(typeof(TextBox));
        column.ElementStyle = elementStyle;
        column.EditingElementStyle = editingElementStyle;
        await WaitForLayoutAsync(tableView);

        Assert.AreSame(elementStyle, ((TextBlock)cell.Content).Style);
        Assert.AreEqual(new Thickness(0), ((TextBlock)cell.Content).Margin);

        tableView.CurrentCellSlot = new TableViewCellSlot(0, 0);
        cell.PrepareForEdit(new RoutedEventArgs());
        await WaitForLayoutAsync(tableView);

        Assert.AreSame(editingElementStyle, ((TextBox)cell.Content).Style);

        column.EditingElementStyle = null!;
        Assert.AreSame(TableViewColumnStyles.TextBox, ((TextBox)cell.Content).Style);

        Assert.IsTrue(tableView.EndCellEditing(TableViewEditAction.Cancel, cell));
        tableView.SetIsEditing(false);
        column.ElementStyle = null!;
        await WaitForLayoutAsync(tableView);

        Assert.AreSame(TableViewColumnStyles.TextBlock, ((TextBlock)cell.Content).Style);
    }

    [UITestMethod]
    public async Task AppStyle_CanBeBasedOnADefaultStyle()
    {
        // The test app merges the library's dictionary and bases this style on a default, as an app would.
        var style = (Style)Application.Current.Resources["BoldNumberElementStyle"];
        var column = new TableViewNumberColumn { Binding = Bind(nameof(ColumnTestItem.Amount)), ElementStyle = style };
        var tableView = await CreateTableViewAsync(column);
        var textBlock = (TextBlock)tableView.Rows.First(x => x.Index == 0).Cells[0].Content;

        Assert.AreEqual(Microsoft.UI.Text.FontWeights.Bold.Weight, textBlock.FontWeight.Weight);
        Assert.AreEqual(TextAlignment.Right, textBlock.TextAlignment);
        Assert.AreEqual(new Thickness(12, 0, 12, 0), textBlock.Margin);
    }

    [UITestMethod]
    public async Task DerivedColumn_WithAnotherElement_GetsNoDefaultStyle()
    {
        var tableView = await CreateTableViewAsync(new BorderTextColumn { Binding = Bind(nameof(ColumnTestItem.Name)) });
        var cell = tableView.Rows.First(x => x.Index == 0).Cells[0];

        Assert.IsNull(((Border)cell.Content).Style);

        tableView.CurrentCellSlot = new TableViewCellSlot(0, 0);
        cell.PrepareForEdit(new RoutedEventArgs());
        await WaitForLayoutAsync(tableView);

        Assert.IsNull(((AutoSuggestBox)cell.Content).Style);
        Assert.IsTrue(tableView.EndCellEditing(TableViewEditAction.Cancel, cell));
        tableView.SetIsEditing(false);
    }

    private async Task<TableView> CreateTableViewAsync(params TableViewColumn[] columns)
    {
        var tableView = new TableView
        {
            Width = 1200,
            Height = 300,
            AutoGenerateColumns = false,
            ItemsSource = new List<ColumnTestItem>
            {
                new() { Name = "Alice", Amount = 1, SelectedOptionText = "A", DueDate = new DateOnly(2026, 1, 2), AppointmentTime = new TimeOnly(9, 30), Link = new Uri("https://example.com") },
                new() { Name = "Bob", Amount = 2, SelectedOptionText = "B", DueDate = new DateOnly(2026, 3, 4), AppointmentTime = new TimeOnly(10, 0), Link = new Uri("https://example.org") },
            }
        };

        foreach (var column in columns)
        {
            column.Width = new GridLength(140);
            tableView.Columns.Add(column);
        }

        _tableView = tableView;
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await WaitForLayoutAsync(tableView);

        return tableView;
    }

    private static Binding Bind(string path) => new() { Path = new PropertyPath(path) };

    private sealed partial class BorderTextColumn : TableViewTextColumn
    {
        public override FrameworkElement GenerateElement(TableViewCell cell, object? dataItem) => new Border();

        public override FrameworkElement GenerateEditingElement(TableViewCell cell, object? dataItem) => new AutoSuggestBox();
    }
}
