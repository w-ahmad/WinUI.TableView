using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.ObjectModel;
using System.Linq;

namespace WinUI.TableView.Tests;

[TestClass]
public class TableViewTabNavigationTests
{
    [UITestMethod]
    public void NextTabSlot_StepsThroughTheRowThenIntoTheNextRow()
    {
        var tableView = CreateTableView();

        Assert.IsTrue(tableView.TryGetNextTabSlot(new TableViewCellSlot(0, 0), backwards: false, editableOnly: false, wrap: false, out var next));
        Assert.AreEqual(new TableViewCellSlot(0, 1), next);

        Assert.IsTrue(tableView.TryGetNextTabSlot(new TableViewCellSlot(0, 2), backwards: false, editableOnly: false, wrap: false, out next));
        Assert.AreEqual(new TableViewCellSlot(1, 0), next);

        Assert.IsTrue(tableView.TryGetNextTabSlot(new TableViewCellSlot(1, 0), backwards: true, editableOnly: false, wrap: false, out next));
        Assert.AreEqual(new TableViewCellSlot(0, 2), next);
    }

    [UITestMethod]
    public void NextTabSlot_DoesNotWrapAroundTheTable()
    {
        var tableView = CreateTableView();

        Assert.IsFalse(tableView.TryGetNextTabSlot(new TableViewCellSlot(2, 2), backwards: false, editableOnly: false, wrap: false, out _));
        Assert.IsFalse(tableView.TryGetNextTabSlot(new TableViewCellSlot(0, 0), backwards: true, editableOnly: false, wrap: false, out _));
    }

    [UITestMethod]
    public void NextTabSlot_SkipsReadOnlyColumnsWhileEditing()
    {
        var tableView = CreateTableView();
        tableView.Columns[1].IsReadOnly = true;

        Assert.IsTrue(tableView.TryGetNextTabSlot(new TableViewCellSlot(0, 0), backwards: false, editableOnly: true, wrap: false, out var next));
        Assert.AreEqual(new TableViewCellSlot(0, 2), next);

        tableView.Columns[2].IsReadOnly = true;

        Assert.IsTrue(tableView.TryGetNextTabSlot(new TableViewCellSlot(0, 0), backwards: false, editableOnly: true, wrap: false, out next));
        Assert.AreEqual(new TableViewCellSlot(1, 0), next);
        Assert.IsFalse(tableView.TryGetNextTabSlot(new TableViewCellSlot(2, 0), backwards: false, editableOnly: true, wrap: false, out _));
    }

    [UITestMethod]
    public void NextTabSlot_WrapsAroundTheTableWhenAsked()
    {
        var tableView = CreateTableView();

        Assert.IsTrue(tableView.TryGetNextTabSlot(new TableViewCellSlot(2, 2), backwards: false, editableOnly: false, wrap: true, out var next));
        Assert.AreEqual(new TableViewCellSlot(0, 0), next);

        Assert.IsTrue(tableView.TryGetNextTabSlot(new TableViewCellSlot(0, 0), backwards: true, editableOnly: false, wrap: true, out next));
        Assert.AreEqual(new TableViewCellSlot(2, 2), next);

        tableView.Columns[0].IsReadOnly = true;
        tableView.Columns[2].IsReadOnly = true;

        Assert.IsTrue(tableView.TryGetNextTabSlot(new TableViewCellSlot(2, 1), backwards: false, editableOnly: true, wrap: true, out next));
        Assert.AreEqual(new TableViewCellSlot(0, 1), next);
    }

    private static TableView CreateTableView()
    {
        var tableView = new TableView
        {
            AutoGenerateColumns = false,
            ItemsSource = new ObservableCollection<HostItem>(Enumerable.Range(0, 3).Select(i => new HostItem { Id = i, Name = $"Item {i}" }))
        };

        foreach (var property in new[] { nameof(HostItem.Id), nameof(HostItem.Name), nameof(HostItem.Category) })
        {
            tableView.Columns.Add(new TableViewTextColumn
            {
                Header = property,
                Width = new GridLength(150),
                Binding = new Binding { Path = new PropertyPath(property) }
            });
        }

        return tableView;
    }
}
