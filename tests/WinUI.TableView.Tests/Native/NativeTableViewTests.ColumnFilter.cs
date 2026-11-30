using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Linq;

namespace WinUI.TableView.Tests;

public partial class NativeTableViewTests
{
    [UITestMethod]
    public void A_Row_Removed_Under_A_Column_Filter_Leaves_The_View()
    {
        var source = CreateSource(6);
        var table = CreateTable(source);
        FilterValueColumn(table, 20, 30, 50);

        CollectionAssert.AreEqual(new[] { 20, 30, 50 }, Values(table));

        // A row the filter shows, then one it hides.
        source.RemoveAt(3);
        CollectionAssert.AreEqual(new[] { 20, 50 }, Values(table));

        source.RemoveAt(0);
        CollectionAssert.AreEqual(new[] { 20, 50 }, Values(table));
        Assert.AreEqual(2, table.Inner.Items.Count);
    }

    [UITestMethod]
    public void Rows_Removed_Under_A_Column_Filter_With_Other_Filters_Sorting_And_Grouping_Leave_The_View()
    {
        var source = CreateSource(10);
        var table = CreateTable(source);
        FilterValueColumn(table, 10, 20, 30, 40, 60, 70, 90);
        table.FilterDescriptions.Add(new Native.FilterDescription { Predicate = item => ((Row)item).Value != 60 });
        table.SortDescriptions.Add(new Native.SortDescription("Value", Native.SortDirection.Descending));

        CollectionAssert.AreEqual(new[] { 90, 70, 40, 30, 20, 10 }, Values(table));

        // A shown row, one the column filter hides and one the other filter hides.
        source.RemoveAt(4);
        source.RemoveAt(0);
        source.RemoveAt(4);
        CollectionAssert.AreEqual(new[] { 90, 70, 30, 20, 10 }, Values(table));

        table.DefaultGroupState = Native.TableViewGroupState.Expanded;
        table.GroupDescriptions.Add(new Native.GroupDescription("Parity", Native.SortDirection.Ascending));
        source.RemoveAt(1);
        source.RemoveAt(source.Count - 1);

        var rows = table.Inner.Items.OfType<Native.RowHandle>().Select(handle => ((Row)handle.Item!).Value).ToArray();
        CollectionAssert.AreEquivalent(new[] { 70, 30, 10 }, rows);
        Assert.IsFalse(table.Inner.Items.OfType<Native.RowHandle>().Any(handle => handle.Index < 0));
    }

    [UITestMethod]
    public void A_Selected_Row_Removed_Under_A_Column_Filter_Is_Reported_And_Deselected()
    {
        var source = CreateSource(6);
        var table = CreateTable(source);
        FilterValueColumn(table, 20, 30, 50);
        table.SelectedItem = source[3];
        var row = source[3];
        var (_, removed) = Changes(table);

        source.RemoveAt(3);

        CollectionAssert.AreEqual(new[] { row }, removed);
        Assert.IsNull(table.SelectedItem);
        CollectionAssert.AreEqual(new[] { 20, 50 }, Values(table));
    }

    [UITestMethod]
    public void A_Selected_Row_Filtered_By_A_Provided_Value_Leaves_The_View_When_Removed()
    {
        var source = CreateSource(6);
        var table = CreateTable(source);

        // The filter sees the provided values, which the rows themselves do not hold.
        table.SetValueProvider(nameof(Row.Value), index => ((Row)source[index]).Value + 1000);
        FilterValueColumn(table, 1020, 1030, 1050);
        CollectionAssert.AreEqual(new[] { 20, 30, 50 }, Values(table));

        table.SelectedItem = source[3];
        var row = source[3];
        var (_, removed) = Changes(table);

        source.RemoveAt(3);

        CollectionAssert.AreEqual(new[] { 20, 50 }, Values(table));
        CollectionAssert.AreEqual(new[] { row }, removed);
        Assert.AreEqual(2, table.Inner.Items.Count);
        Assert.AreEqual(0, table.KeptRowCount);
    }

    // What choosing values in a column's filter flyout does.
    private static void FilterValueColumn(Native.TableView table, params int[] values)
    {
        var column = Native.ColumnMap.Inner(table.Columns[0]);
        table.Inner.FilterHandler.SelectedValues[column] = [.. values.Cast<object?>()];
        table.Inner.FilterHandler.ApplyFilter(column);
    }
}
