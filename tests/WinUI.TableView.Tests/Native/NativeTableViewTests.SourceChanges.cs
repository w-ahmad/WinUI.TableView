using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Linq;

namespace WinUI.TableView.Tests;

public partial class NativeTableViewTests
{
    [UITestMethod]
    public void A_Removed_Row_Leaves_A_Filtered_View()
    {
        var source = CreateSource(6);
        var table = CreateTable(source);
        table.FilterDescriptions.Add(new Native.FilterDescription { Predicate = item => ((Row)item).Value >= 20 });

        source.RemoveAt(3);
        CollectionAssert.AreEqual(new[] { 20, 40, 50 }, Values(table));

        // A row the filter hides.
        source.RemoveAt(0);
        CollectionAssert.AreEqual(new[] { 20, 40, 50 }, Values(table));
        Assert.AreEqual(3, table.Inner.Items.Count);
    }

    [UITestMethod]
    public void Index_Callbacks_Are_Never_Asked_About_A_Row_That_Left()
    {
        var source = CreateSource(6);
        var table = CreateTable(source);
        var asked = new List<int>();
        table.FilterDescriptions.Add(new Native.FilterDescription { IndexPredicate = index => Asked(asked, index) && ((Row)source[index]).Value != 10 });
        table.SortDescriptions.Add(new Native.SortDescription { Direction = Native.SortDirection.Descending, IndexValueProvider = index => Asked(asked, index) ? ((Row)source[index]).Value : 0 });
        table.GroupDescriptions.Add(new Native.GroupDescription { IndexValueProvider = index => Asked(asked, index) ? ((Row)source[index]).Parity : null! });
        table.SetValueProvider("Value", index => Asked(asked, index) ? ((Row)source[index]).Value : 0);

        source.RemoveAt(2);
        source.RemoveAt(0);
        source[1] = new Row("Replaced", 70);
        source.Insert(0, new Row("First", 90));
        source.Clear();

        Assert.IsFalse(asked.Any(index => index < 0), "an index callback was called for a row that left the vector");
        Assert.AreEqual(0, table.Inner.Items.Count);
    }

    [UITestMethod]
    public void Index_Sorting_Filtering_And_Grouping_Follow_Every_Kind_Of_Change()
    {
        var source = CreateSource(8);
        var table = CreateTable(source);
        table.FilterDescriptions.Add(new Native.FilterDescription { IndexPredicate = index => ((Row)source[index]).Value != 30 });
        table.SortDescriptions.Add(new Native.SortDescription { Direction = Native.SortDirection.Descending, IndexValueProvider = index => ((Row)source[index]).Value });

        AssertView(table, source, "step 1");

        source.Insert(0, new Row("Front", 35));
        AssertView(table, source, "step 2");

        source.Insert(4, new Row("Middle", 30));
        AssertView(table, source, "step 3");

        source.Add(new Row("End", 5));
        AssertView(table, source, "step 4");

        source.RemoveAt(0);
        AssertView(table, source, "step 5");

        source.RemoveAt(3);
        AssertView(table, source, "step 6");

        source[2] = new Row("Replaced", 65);
        AssertView(table, source, "step 7");

        table.DefaultGroupState = Native.TableViewGroupState.Expanded;
        table.GroupDescriptions.Add(new Native.GroupDescription { IndexValueProvider = index => ((Row)source[index]).Parity });
        source.Insert(1, new Row("Grouped", 15));
        source.RemoveAt(5);
        AssertView(table, source, "step 8");

        source.Clear();
        AssertView(table, source, "step 9");

        source.Add(new Row("Again", 10));
        source.Add(new Row("Again", 20));
        AssertView(table, source, "step 10");
    }

    [UITestMethod]
    public void A_Filter_By_Position_Is_Applied_Again_By_A_Refresh()
    {
        var source = CreateSource(6);
        var table = CreateTable(source);
        table.FilterDescriptions.Add(new Native.FilterDescription { IndexPredicate = index => index % 2 == 0 });

        source.Insert(0, new Row("Front", 5));

        // The inserted row is asked about; the rows it moved keep their answer until the filter runs again.
        CollectionAssert.AreEqual(new[] { 5, 0, 20, 40 }, Values(table));

        table.RefreshFilter();

        CollectionAssert.AreEqual(new[] { 5, 10, 30, 50 }, Values(table));
    }

    private static bool Asked(List<int> asked, int index)
    {
        asked.Add(index);

        return index >= 0;
    }

    // What the view holds is what its filter and sort make of the vector as it is now.
    private static void AssertView(Native.TableView table, TestVector source, string step)
    {
        var expected = source.Cast<Row>().Where(row => row.Value != 30);
        var grouped = table.GroupDescriptions.Count > 0;

        expected = grouped
            ? expected.OrderBy(row => row.Parity).ThenByDescending(row => row.Value)
            : expected.OrderByDescending(row => row.Value);

        var actual = table.Inner.Items.Where(item => item is Native.RowHandle).Select(item => (Row)((Native.RowHandle)item!).Item!);

        var want = expected.Select(row => row.Value).ToArray();
        var have = actual.Select(row => row.Value).ToArray();

        CollectionAssert.AreEqual(want, have, $"{step}: [{string.Join(", ", have)}] instead of [{string.Join(", ", want)}]");
    }
}
