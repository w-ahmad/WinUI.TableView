using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Linq;

namespace WinUI.TableView.Tests;

public partial class NativeTableViewTests
{
    [UITestMethod]
    public void Removing_A_Selected_Row_Reports_The_Row_And_Lets_Go_Of_It()
    {
        var source = CreateSource(5);
        var table = CreateTable(source);
        table.SelectedIndex = 2;
        var row = source[2];
        var handle = (Native.RowHandle)table.Inner.Items[2];
        var (added, removed) = Changes(table);

        source.RemoveAt(2);

        CollectionAssert.AreEqual(new[] { row }, removed);
        Assert.AreEqual(0, added.Count);
        Assert.IsNull(handle.Item);
        Assert.IsNull(table.SelectedItem);
    }

    [UITestMethod]
    public void Replacing_A_Selected_Row_Reports_The_Row_It_Was()
    {
        var source = CreateSource(4);
        var table = CreateTable(source);
        table.SelectedIndex = 1;
        var original = source[1];
        var (_, removed) = Changes(table);

        source[1] = new Row("Replacement", 99);

        CollectionAssert.AreEqual(new[] { original }, removed);
    }

    [UITestMethod]
    public void A_Reset_Reports_Every_Selected_Row()
    {
        var source = CreateSource(6);
        var table = CreateTable(source);
        table.Inner.SelectRange(new ItemIndexRange(1, 3));
        var rows = source.Skip(1).Take(3).ToArray();
        var (_, removed) = Changes(table);

        source.Clear();

        CollectionAssert.AreEquivalent(rows, removed);
    }

    [UITestMethod]
    public void A_New_Items_Source_Reports_The_Rows_That_Were_Selected()
    {
        var source = CreateSource(5);
        var table = CreateTable(source);
        table.Inner.SelectRange(new ItemIndexRange(0, 1));
        table.Inner.SelectRange(new ItemIndexRange(3, 1));
        var rows = new[] { source[0], source[3] };
        var (_, removed) = Changes(table);

        table.ItemsSource = CreateSource(2);

        CollectionAssert.AreEquivalent(rows, removed);
    }

    [UITestMethod]
    public void Rows_Are_Held_Only_While_They_Are_Selected()
    {
        var source = CreateSource(5);
        var table = CreateTable(source);
        var handle = (Native.RowHandle)table.Inner.Items[1];

        table.SelectedIndex = 1;
        Assert.AreSame(source[1], table.KeptRow(handle));

        table.SelectedIndex = 3;
        Assert.IsNull(table.KeptRow(handle));

        table.Inner.DeselectAll();
        Assert.AreEqual(0, table.KeptRowCount);
    }

    [UITestMethod]
    public void A_Large_Selection_Holds_No_Rows_And_Reports_Them_Without_Copying()
    {
        var source = CreateSource(1_500);
        var table = CreateTable(source);
        table.SelectedIndex = 4;
        var (added, _) = Changes(table);

        table.Inner.SelectAll();

        Assert.AreEqual(0, table.KeptRowCount);
        Assert.AreEqual(1_499, added.Count);
        Assert.AreSame(source[0], added[0]);
        Assert.AreSame(source[1_499], added[^1]);

        table.Inner.DeselectAll();
        table.SelectedIndex = 7;

        Assert.AreSame(source[7], table.KeptRow((Native.RowHandle)table.Inner.Items[7]));
        Assert.AreEqual(1, table.KeptRowCount);
    }

    [UITestMethod]
    public void Selected_Rows_Removed_One_After_Another_Are_Each_Reported()
    {
        var source = CreateSource(6);
        var table = CreateTable(source);
        table.Inner.SelectRange(new ItemIndexRange(1, 3));
        var second = source[2];
        var first = source[1];
        var (_, removed) = Changes(table);

        source.RemoveAt(2);
        source.RemoveAt(1);

        CollectionAssert.AreEqual(new[] { second, first }, removed);
        Assert.AreEqual(1, table.KeptRowCount);
    }

    [UITestMethod]
    public void A_Handler_That_Removes_Another_Selected_Row_Gets_Both()
    {
        var source = CreateSource(6);
        var table = CreateTable(source);
        table.Inner.SelectRange(new ItemIndexRange(1, 2));
        var rows = new[] { source[1], source[2] };
        var removed = new List<object>();
        table.SelectionChanged += (_, e) =>
        {
            removed.AddRange(e.RemovedItems);

            if (removed.Count == 1)
            {
                source.RemoveAt(1);
            }
        };

        source.RemoveAt(2);

        CollectionAssert.AreEquivalent(rows, removed);
        Assert.AreEqual(0, table.SelectedItems.Count);
        Assert.AreEqual(0, table.KeptRowCount);
    }

    [UITestMethod]
    public void Beyond_The_Limit_A_Row_That_Leaves_Is_Left_Out_Not_Reported_As_Null()
    {
        var source = CreateSource(1_500);
        var table = CreateTable(source);
        table.Inner.SelectAll();
        var (_, removed) = Changes(table);

        source.RemoveAt(0);
        Assert.AreEqual(0, removed.Count);

        source.Clear();
        Assert.IsFalse(removed.Any(row => row is null));
        Assert.AreEqual(0, table.SelectedItems.Count);
    }

    private static (List<object> Added, List<object> Removed) Changes(Native.TableView table)
    {
        var added = new List<object>();
        var removed = new List<object>();

        table.SelectionChanged += (_, e) =>
        {
            added.AddRange(e.AddedItems);
            removed.AddRange(e.RemovedItems);
        };

        return (added, removed);
    }
}
