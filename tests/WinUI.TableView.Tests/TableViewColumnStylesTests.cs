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
    public void DefaultStyles_HoldTheValuesTheColumnsSetInCode()
    {
        var item = new ColumnTestItem();
        var cell = new TableViewCell();

        AssertSameDefaults(new TableViewTextColumn().GenerateElement(cell, item), new TextBlock { Style = TableViewColumnStyles.Load("DefaultTableViewTextBlockElementStyle") });
        AssertSameDefaults(new TableViewComboBoxColumn().GenerateElement(cell, item), new TextBlock { Style = TableViewColumnStyles.Load("DefaultTableViewTextBlockElementStyle") });
        AssertSameDefaults(new TableViewDateColumn().GenerateElement(cell, item), new TextBlock { Style = TableViewColumnStyles.Load("DefaultTableViewTextBlockElementStyle") });
        AssertSameDefaults(new TableViewTimeColumn().GenerateElement(cell, item), new TextBlock { Style = TableViewColumnStyles.Load("DefaultTableViewTextBlockElementStyle") });
        AssertSameDefaults(new TableViewNumberColumn().GenerateElement(cell, item), new TextBlock { Style = TableViewColumnStyles.Load("DefaultTableViewNumberTextBlockElementStyle") });
        AssertSameDefaults(new TableViewToggleSwitchColumn().GenerateElement(cell, item), new ToggleSwitch { Style = TableViewColumnStyles.Load("DefaultTableViewToggleSwitchElementStyle") });
        AssertSameDefaults(new TableViewHyperlinkColumn().GenerateElement(cell, item), new HyperlinkButton { Style = TableViewColumnStyles.Load("DefaultTableViewHyperlinkButtonElementStyle") });

        AssertSameDefaults(new TableViewTextColumn().GenerateEditingElement(cell, item), new TextBox { Style = TableViewColumnStyles.Load("DefaultTableViewTextBoxEditingElementStyle") });
        AssertSameDefaults(new TableViewHyperlinkColumn().GenerateEditingElement(cell, item), new TextBox { Style = TableViewColumnStyles.Load("DefaultTableViewTextBoxEditingElementStyle") });
        AssertSameDefaults(new TableViewNumberColumn().GenerateEditingElement(cell, item), new NumberBox { Style = TableViewColumnStyles.Load("DefaultTableViewNumberBoxEditingElementStyle") });
        AssertSameDefaults(new TableViewComboBoxColumn().GenerateEditingElement(cell, item), new ComboBox { Style = TableViewColumnStyles.Load("DefaultTableViewComboBoxEditingElementStyle") });
        AssertSameDefaults(new TableViewDateColumn().GenerateEditingElement(cell, item), new TableViewDatePicker { Style = TableViewColumnStyles.Load("DefaultTableViewDatePickerEditingElementStyle") });
        AssertSameDefaults(new TableViewTimeColumn().GenerateEditingElement(cell, item), new TableViewTimePicker { Style = TableViewColumnStyles.Load("DefaultTableViewTimePickerEditingElementStyle") });
    }

    [UITestMethod]
    public void ColumnWithAStyle_LeavesTheDefaultsToIt()
    {
        var item = new ColumnTestItem();
        var cell = new TableViewCell();

        var text = (TextBlock)new TableViewTextColumn { ElementStyle = new Style(typeof(TextBlock)) }.GenerateElement(cell, item);
        var number = (TextBlock)new TableViewNumberColumn { ElementStyle = new Style(typeof(TextBlock)) }.GenerateElement(cell, item);
        var toggle = (ToggleSwitch)new TableViewToggleSwitchColumn { ElementStyle = new Style(typeof(ToggleSwitch)) }.GenerateElement(cell, item);
        var link = (HyperlinkButton)new TableViewHyperlinkColumn { ElementStyle = new Style(typeof(HyperlinkButton)) }.GenerateElement(cell, item);
        var comboBox = (ComboBox)new TableViewComboBoxColumn { EditingElementStyle = new Style(typeof(ComboBox)) }.GenerateEditingElement(cell, item);

        Assert.AreEqual(DependencyProperty.UnsetValue, text.ReadLocalValue(FrameworkElement.MarginProperty));
        Assert.AreEqual(DependencyProperty.UnsetValue, number.ReadLocalValue(FrameworkElement.MarginProperty));
        Assert.AreEqual(DependencyProperty.UnsetValue, number.ReadLocalValue(TextBlock.TextAlignmentProperty));
        Assert.AreEqual(DependencyProperty.UnsetValue, toggle.ReadLocalValue(FrameworkElement.MarginProperty));
        Assert.AreEqual(DependencyProperty.UnsetValue, link.ReadLocalValue(FrameworkElement.MarginProperty));
        Assert.AreEqual(DependencyProperty.UnsetValue, link.ReadLocalValue(FrameworkElement.HorizontalAlignmentProperty));
        Assert.AreEqual(DependencyProperty.UnsetValue, comboBox.ReadLocalValue(FrameworkElement.HorizontalAlignmentProperty));
    }

    [UITestMethod]
    public async Task ColumnStyle_ReplacesTheDefaults_AndTheyComeBackWhenItIsCleared()
    {
        var column = new TableViewTextColumn { Binding = Bind(nameof(ColumnTestItem.Name)) };
        var checkBoxColumn = new TableViewCheckBoxColumn { Binding = Bind(nameof(ColumnTestItem.IsEnabled)) };
        var tableView = await CreateTableViewAsync(column, checkBoxColumn);
        var row = tableView.Rows.First(x => x.Index == 0);

        Assert.IsNull(((TextBlock)row.Cells[0].Content).Style);
        Assert.AreEqual(new Thickness(12, 0, 12, 0), ((TextBlock)row.Cells[0].Content).Margin);
        Assert.AreSame(TableViewColumnStyles.CheckBox, ((CheckBox)row.Cells[1].Content).Style);

        var style = new Style(typeof(TextBlock));
        column.ElementStyle = style;
        await WaitForLayoutAsync(tableView);

        Assert.AreSame(style, ((TextBlock)row.Cells[0].Content).Style);
        Assert.AreEqual(new Thickness(0), ((TextBlock)row.Cells[0].Content).Margin);
        Assert.AreEqual("Alice", ((TextBlock)row.Cells[0].Content).Text);

        column.ElementStyle = null!;
        await WaitForLayoutAsync(tableView);

        Assert.IsNull(((TextBlock)row.Cells[0].Content).Style);
        Assert.AreEqual(new Thickness(12, 0, 12, 0), ((TextBlock)row.Cells[0].Content).Margin);
        Assert.AreEqual("Alice", ((TextBlock)row.Cells[0].Content).Text);

        var editingStyle = new Style(typeof(TextBox));
        column.EditingElementStyle = editingStyle;
        tableView.CurrentCellSlot = new TableViewCellSlot(0, 0);
        row.Cells[0].PrepareForEdit(new RoutedEventArgs());
        await WaitForLayoutAsync(tableView);

        Assert.AreSame(editingStyle, ((TextBox)row.Cells[0].Content).Style);
        Assert.IsTrue(tableView.EndCellEditing(TableViewEditAction.Cancel, row.Cells[0]));
        tableView.SetIsEditing(false);
    }

    [UITestMethod]
    public async Task CellTakingOverAnotherTextColumn_GetsThatColumnsStyleOrDefaults()
    {
        var style = new Style(typeof(TextBlock));
        var styled = new TableViewTextColumn { Binding = Bind(nameof(ColumnTestItem.Name)), ElementStyle = style };
        var plain = new TableViewTextColumn { Binding = Bind(nameof(ColumnTestItem.Name)) };
        var tableView = await CreateTableViewAsync(styled, plain, new TableViewTextColumn { Binding = Bind(nameof(ColumnTestItem.Name)), ElementStyle = style });

        AssertTextCells(tableView, style);

        tableView.Columns.Move(0, 1);
        await WaitForLayoutAsync(tableView);
        AssertTextCells(tableView, style);

        tableView.Columns.RemoveAt(0);
        await WaitForLayoutAsync(tableView);
        AssertTextCells(tableView, style);

        tableView.Columns.RemoveAt(0);
        tableView.Columns.Insert(0, plain);
        await WaitForLayoutAsync(tableView);
        AssertTextCells(tableView, style);
    }

    private static void AssertTextCells(TableView tableView, Style style)
    {
        foreach (var cell in tableView.Rows.First(x => x.Index == 0).Cells)
        {
            var textBlock = (TextBlock)cell.Content;
            var hasStyle = ((TableViewTextColumn)cell.Column!).ElementStyle is not null;

            Assert.AreSame(hasStyle ? style : null, textBlock.Style);
            Assert.AreEqual(hasStyle ? new Thickness(0) : new Thickness(12, 0, 12, 0), textBlock.Margin);
            Assert.AreEqual("Alice", textBlock.Text);
        }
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
        var tableView = await CreateTableViewAsync(new BorderCheckBoxColumn { Binding = Bind(nameof(ColumnTestItem.IsEnabled)) });

        Assert.IsNull(((Border)tableView.Rows.First(x => x.Index == 0).Cells[0].Content).Style);
    }

    private static void AssertSameDefaults(FrameworkElement fromColumn, FrameworkElement styled)
    {
        var name = fromColumn.GetType().Name;

        Assert.AreSame(styled.GetType(), fromColumn.GetType());
        Assert.IsNotNull(styled.Style, name);
        Assert.AreEqual(styled.Margin, fromColumn.Margin, name);
        Assert.AreEqual(styled.HorizontalAlignment, fromColumn.HorizontalAlignment, name);
        Assert.AreEqual(styled.VerticalAlignment, fromColumn.VerticalAlignment, name);

        if (fromColumn is TextBlock textBlock)
        {
            Assert.AreEqual(((TextBlock)styled).TextAlignment, textBlock.TextAlignment, name);
        }

        if (fromColumn is Control control)
        {
            Assert.AreEqual(((Control)styled).HorizontalContentAlignment, control.HorizontalContentAlignment, name);
            Assert.AreEqual(((Control)styled).UseSystemFocusVisuals, control.UseSystemFocusVisuals, name);
        }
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
                new() { Name = "Alice", Amount = 1 },
                new() { Name = "Bob", Amount = 2 },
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

    private sealed partial class BorderCheckBoxColumn : TableViewCheckBoxColumn
    {
        public override FrameworkElement GenerateElement(TableViewCell cell, object? dataItem) => new Border();
    }
}
