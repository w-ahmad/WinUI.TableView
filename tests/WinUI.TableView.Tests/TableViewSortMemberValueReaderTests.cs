using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Linq;

namespace WinUI.TableView.Tests;

/// <summary>
/// Covers <see cref="TableView.SortMemberValueReader"/>: a column's sort member path is read through it instead of by name.
/// </summary>
[TestClass]
public class TableViewSortMemberValueReaderTests
{
    [UITestMethod]
    public void Sorting_By_Sort_Member_Path_Reads_Through_The_Reader()
    {
        var tableView = CreateTableView(out var column, out var paths);

        tableView.SortDescriptions.Add(new ColumnSortDescription(column, "Negated", SortDirection.Ascending));

        CollectionAssert.AreEqual(new[] { 4, 3, 2, 1, 0 }, tableView.Items.Select(x => ((Handle)x).Index).ToArray());
        Assert.IsTrue(paths.Count > 0 && paths.All(x => x == "Negated"));
    }

    [UITestMethod]
    public void Grouping_By_Sort_Member_Path_Reads_Through_The_Reader()
    {
        var tableView = CreateTableView(out var column, out var paths);

        var description = new ColumnGroupDescription(column, "Negated", SortDirection.Ascending);

        Assert.AreEqual(-30, description.GetPropertyValue(new Handle(3)));
        CollectionAssert.AreEqual(new[] { "Negated" }, paths);
        Assert.IsNotNull(tableView);
    }

    [UITestMethod]
    public void Without_A_Reader_The_Sort_Member_Path_Is_Read_By_Name()
    {
        var tableView = new TableView { AutoGenerateColumns = false };
        var column = new TableViewTextColumn { SortMemberPath = nameof(Handle.Index) };
        tableView.Columns.Add(column);

        Assert.AreEqual(7, new ColumnSortDescription(column, nameof(Handle.Index)).GetPropertyValue(new Handle(7)));
    }

    private static TableView CreateTableView(out TableViewTextColumn column, out List<string> paths)
    {
        var readPaths = paths = [];
        var tableView = new TableView { AutoGenerateColumns = false };
        column = new TableViewTextColumn { Header = "Value", SortMemberPath = "Negated", Binding = new Binding { Path = new PropertyPath(nameof(Handle.Index)) } };
        tableView.Columns.Add(column);

        // A handle has no Negated property; only the reader knows it.
        tableView.SortMemberValueReader = (item, path) =>
        {
            readPaths.Add(path);
            return -((Handle)item).Index * 10;
        };
        tableView.ItemsSource = Enumerable.Range(0, 5).Select(i => new Handle(i)).ToList();

        return tableView;
    }

    private sealed class Handle(int index)
    {
        public int Index { get; } = index;
    }
}
