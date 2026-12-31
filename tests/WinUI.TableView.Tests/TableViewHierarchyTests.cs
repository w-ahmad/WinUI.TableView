using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.System;
using WinUI.TableView.AutomationPeers;
using WinUI.TableView.Extensions;
using static WinUI.TableView.Tests.TableViewRowHostTestHelpers;
using Node = WinUI.TableView.Tests.CollectionViewHierarchyTests.Node;
using TrackedCollection = WinUI.TableView.Tests.CollectionViewHierarchyTests.TrackedCollection;

namespace WinUI.TableView.Tests;

/// <summary>
/// Tests the table as a tree: the expander and the indent its rows show, what expanding and collapsing does to the
/// selection and the current cell, the keys, the events and the methods.
/// </summary>
[TestClass]
public class TableViewHierarchyTests
{
    private const double ExpanderWidth = 28d;
    private const double Indent = 16d;

    [UITestMethod]
    public async Task Rows_ShowAnExpander_OnlyForItemsWithChildren()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);

        Assert.IsTrue(tableView.IsHierarchical);
        Assert.AreEqual("A B C", Describe(tableView));

        Assert.AreEqual(Visibility.Visible, GetExpander(tableView, 0)!.Visibility);
        Assert.IsFalse(GetExpander(tableView, 0)!.IsChecked);
        Assert.AreEqual(Visibility.Collapsed, GetExpander(tableView, 2)!.Visibility, "C has no children");

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Rows_IndentTheTreeColumn_ByTheirLevel()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);

        tableView.ExpandAll();
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B >B1 C", Describe(tableView));

        // Every row leaves the room of the expander, so a leaf lines up with its siblings.
        Assert.AreEqual(ExpanderWidth, GetRow(tableView, 0).Cells[0].HierarchyInset);
        Assert.AreEqual(Indent + ExpanderWidth, GetRow(tableView, 1).Cells[0].HierarchyInset);
        Assert.AreEqual((2 * Indent) + ExpanderWidth, GetRow(tableView, 2).Cells[0].HierarchyInset);
        Assert.AreEqual(ExpanderWidth, GetRow(tableView, 7).Cells[0].HierarchyInset);
        Assert.AreEqual(0d, GetRow(tableView, 1).Cells[1].HierarchyInset, "only the tree's column is indented");

        // The text starts after the indent and the expander.
        var root = GetText(tableView, 0, 0);
        var grandChild = GetText(tableView, 2, 0);
        var rootX = root.TransformToVisual(tableView).TransformPoint(default).X;
        var grandChildX = grandChild.TransformToVisual(tableView).TransformPoint(default).X;
        Assert.AreEqual(2 * Indent, grandChildX - rootX, 0.5d);

        // And the expander sits right before it.
        var expander = GetExpander(tableView, 1)!;
        var expanderX = expander.TransformToVisual(GetRow(tableView, 1).Cells[0]).TransformPoint(default).X;
        Assert.AreEqual(Indent, expanderX, 0.5d);

        tableView.HierarchyIndent = 30d;
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual(60d + ExpanderWidth, GetRow(tableView, 2).Cells[0].HierarchyInset);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Expander_ExpandsAndCollapsesItsRow_AndRaisesTheEvents()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);
        var events = new List<string>();
        tableView.RowExpanding += (_, e) => events.Add($"expanding {e.Item} {e.Level}");
        tableView.RowExpanded += (_, e) => events.Add($"expanded {e.Item} {e.Level}");
        tableView.RowCollapsing += (_, e) => events.Add($"collapsing {e.Item} {e.Level}");
        tableView.RowCollapsed += (_, e) => events.Add($"collapsed {e.Item} {e.Level}");

        GetExpander(tableView, 0)!.IsChecked = true;
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual("A >A1 >A2 B C", Describe(tableView));
        Assert.IsTrue(tableView.IsItemExpanded(roots[0]));
        Assert.IsTrue(GetExpander(tableView, 0)!.IsChecked);

        GetExpander(tableView, 1)!.IsChecked = true;
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B C", Describe(tableView));

        GetExpander(tableView, 0)!.IsChecked = false;
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual("A B C", Describe(tableView));
        Assert.IsFalse(GetExpander(tableView, 0)!.IsChecked);

        CollectionAssert.AreEqual(
            new[] { "expanding A 0", "expanded A 0", "expanding A1 1", "expanded A1 1", "collapsing A 0", "collapsed A 0" },
            events);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task CanceledExpansion_LeavesTheRowAndItsExpanderAsTheyWere()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);
        tableView.RowExpanding += (_, e) => e.Cancel = true;

        GetExpander(tableView, 0)!.IsChecked = true;
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual("A B C", Describe(tableView));
        Assert.IsFalse(GetExpander(tableView, 0)!.IsChecked, "the button follows the row");
        Assert.IsFalse(tableView.ExpandItem(roots[1]));

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task RowExpanding_CanLoadTheChildren()
    {
        var roots = new TrackedCollection { new Node("Lazy"), new Node("Leaf") };
        var tableView = await CreateTableViewAsync(roots, configure: x => x.HasChildrenSelector = item => ((Node)item).Name is "Lazy");

        Assert.AreEqual(Visibility.Visible, GetExpander(tableView, 0)!.Visibility, "it says it has children before it has any");
        Assert.AreEqual(Visibility.Collapsed, GetExpander(tableView, 1)!.Visibility);

        tableView.RowExpanding += (_, e) =>
        {
            var node = (Node)e.Item;

            if (node.Children.Count == 0)
            {
                node.Children.Add(new Node("Lazy1"));
                node.Children.Add(new Node("Lazy2"));
            }
        };

        Assert.IsTrue(tableView.ExpandItem(roots[0]));
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual("Lazy >Lazy1 >Lazy2 Leaf", Describe(tableView));

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Expanding_KeepsTheSelectedRowsSelected()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);
        tableView.SelectedItem = roots[1];
        var changes = 0;
        tableView.SelectionChanged += (_, _) => changes++;

        tableView.ExpandItem(roots[0]);
        await WaitForLayoutAsync(tableView);

        Assert.AreSame(roots[1], tableView.SelectedItem);
        Assert.AreEqual(3, tableView.SelectedIndex);
        Assert.IsTrue(GetRow(tableView, 3).IsSelected);
        Assert.IsFalse(GetRow(tableView, 1).IsSelected);
        Assert.AreEqual(0, changes, "the same item is selected");

        tableView.CollapseItem(roots[0]);
        await WaitForLayoutAsync(tableView);

        Assert.AreSame(roots[1], tableView.SelectedItem);
        Assert.AreEqual(1, tableView.SelectedIndex);
        Assert.IsTrue(GetRow(tableView, 1).IsSelected);
        Assert.AreEqual(0, changes);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Collapsing_DeselectsTheRowsItHides()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);
        tableView.ExpandItem(roots[0]);
        await WaitForLayoutAsync(tableView);

        tableView.SelectRange(new ItemIndexRange(1, 3)); // A1, A2, B
        var removed = new List<object>();
        tableView.SelectionChanged += (_, e) => removed.AddRange(e.RemovedItems);

        tableView.CollapseItem(roots[0]);
        await WaitForLayoutAsync(tableView);

        CollectionAssert.AreEqual(new object[] { roots[1] }, tableView.SelectedItems.ToArray());
        CollectionAssert.AreEqual(new object[] { roots[0].Children[0], roots[0].Children[1] }, removed);
        Assert.IsTrue(GetRow(tableView, 1).IsSelected);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task CurrentCell_MovesWithItsRow_AndToTheParentWhenItsRowIsHidden()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots, configure: x => x.SelectionUnit = TableViewSelectionUnit.Cell);

        tableView.CurrentCellSlot = new TableViewCellSlot(1, 1); // B
        tableView.SelectedCellRanges.Add(new TableViewCellSlotRange(1, 1, 1, 1));
        await WaitForLayoutAsync(tableView);

        tableView.ExpandItem(roots[0]);
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual(new TableViewCellSlot(3, 1), tableView.CurrentCellSlot);
        Assert.IsTrue(GetRow(tableView, 3).Cells[1].IsCurrent);
        Assert.IsTrue(tableView.SelectedCells.Contains(new TableViewCellSlot(3, 1)));
        Assert.IsFalse(tableView.SelectedCells.Contains(new TableViewCellSlot(1, 1)));

        tableView.CurrentCellSlot = new TableViewCellSlot(2, 1); // A2
        await WaitForLayoutAsync(tableView);

        tableView.CollapseItem(roots[0]);
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual(new TableViewCellSlot(0, 1), tableView.CurrentCellSlot, "the row it was below takes over");
        Assert.IsTrue(tableView.SelectedCells.Contains(new TableViewCellSlot(1, 1)), "the selected cell of B is back at its row");

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Keys_WalkTheTree_WhenRowsAreSelected()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);
        tableView.MakeSelection(new TableViewCellSlot(0, -1), shiftKey: false); // a row, as a press on its header selects it
        await WaitForLayoutAsync(tableView);

        Assert.IsTrue(tableView.HandleHierarchyKey(VirtualKey.Right, altKey: false));
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual("A >A1 >A2 B C", Describe(tableView));
        Assert.AreSame(roots[0], tableView.SelectedItem);

        // Right again steps into the children, and Left back to the parent before it collapses it.
        tableView.HandleHierarchyKey(VirtualKey.Right, altKey: false);
        await WaitForLayoutAsync(tableView);
        Assert.AreSame(roots[0].Children[0], tableView.SelectedItem);

        tableView.HandleHierarchyKey(VirtualKey.Left, altKey: false);
        await WaitForLayoutAsync(tableView);
        Assert.AreSame(roots[0], tableView.SelectedItem);
        Assert.AreEqual("A >A1 >A2 B C", Describe(tableView));

        tableView.HandleHierarchyKey(VirtualKey.Left, altKey: false);
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual("A B C", Describe(tableView));

        Assert.IsTrue(tableView.HandleHierarchyKey(VirtualKey.Add, altKey: false));
        Assert.AreEqual("A >A1 >A2 B C", Describe(tableView));
        Assert.IsTrue(tableView.HandleHierarchyKey(VirtualKey.Subtract, altKey: false));
        Assert.AreEqual("A B C", Describe(tableView));

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Keys_LeaveTheArrowsToTheCells_WhenCellsAreSelected()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots, configure: x => x.SelectionUnit = TableViewSelectionUnit.Cell);
        tableView.MakeSelection(new TableViewCellSlot(0, 0), shiftKey: false);
        await WaitForLayoutAsync(tableView);

        Assert.IsFalse(tableView.HandleHierarchyKey(VirtualKey.Right, altKey: false), "the arrow moves to the next cell");
        Assert.AreEqual("A B C", Describe(tableView));

        Assert.IsTrue(tableView.HandleHierarchyKey(VirtualKey.Right, altKey: true));
        Assert.AreEqual("A >A1 >A2 B C", Describe(tableView));

        Assert.IsTrue(tableView.HandleHierarchyKey(VirtualKey.Left, altKey: true));
        Assert.AreEqual("A B C", Describe(tableView));

        tableView.MakeSelection(new TableViewCellSlot(2, 0), shiftKey: false);
        Assert.IsFalse(tableView.HandleHierarchyKey(VirtualKey.Add, altKey: false), "nothing to expand");

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Methods_ExpandAndCollapseTheTree()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);
        var leaf = roots[0].Children[0].Children[1];

        tableView.ExpandToLevel(1);
        Assert.AreEqual("A >A1 >A2 B >B1 C", Describe(tableView));

        tableView.CollapseAll();
        Assert.AreEqual("A B C", Describe(tableView));
        Assert.AreEqual(-1, tableView.GetItemLevel(leaf), "no row shows it");

        Assert.IsTrue(tableView.ExpandToItem(leaf));
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B C", Describe(tableView));
        Assert.AreEqual(2, tableView.GetItemLevel(leaf));
        Assert.AreSame(roots[0].Children[0], tableView.GetParentItem(leaf));
        Assert.IsNull(tableView.GetParentItem(roots[0]));
        Assert.IsTrue(tableView.HasChildItems(roots[0]));
        Assert.IsFalse(tableView.HasChildItems(leaf));

        tableView.ExpandAll();
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B >B1 C", Describe(tableView));

        tableView.DefaultExpandedLevels = 0;
        tableView.CollapseAll();
        tableView.DefaultExpandedLevels = -1;
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B >B1 C", Describe(tableView));

        await WaitForLayoutAsync(tableView);
        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task ChildrenPath_ReadsTheChildren_AndIsExpandedPathTheState()
    {
        var roots = CreateTree();
        roots[1].IsExpanded = true;
        var tableView = await CreateTableViewAsync(roots, configure: x =>
        {
            x.ChildrenSelector = null;
            x.ChildrenPath = nameof(Node.Children);
            x.IsExpandedPath = nameof(Node.IsExpanded);
        });

        Assert.AreEqual("A B >B1 C", Describe(tableView));
        Assert.IsTrue(GetExpander(tableView, 1)!.IsChecked);

        GetExpander(tableView, 0)!.IsChecked = true;
        await WaitForLayoutAsync(tableView);
        Assert.IsTrue(roots[0].IsExpanded, "the table writes the state to the item");

        roots[1].IsExpanded = false;
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual("A >A1 >A2 B C", Describe(tableView));
        Assert.IsFalse(GetExpander(tableView, 3)!.IsChecked, "the button follows the item");

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task TurningTheTreeOff_RemovesTheExpandersAndTheIndent()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);
        tableView.ExpandAll();
        await WaitForLayoutAsync(tableView);

        tableView.ChildrenSelector = null;
        await WaitForLayoutAsync(tableView);

        Assert.IsFalse(tableView.IsHierarchical);
        Assert.AreEqual("A B C", Describe(tableView));

        for (var i = 0; i < 3; i++)
        {
            Assert.AreEqual(0d, GetRow(tableView, i).Cells[0].HierarchyInset);
            Assert.AreNotEqual(Visibility.Visible, GetExpander(tableView, i)?.Visibility);
        }

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task HierarchyColumn_MovesTheTreeToThatColumn()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);
        tableView.ExpandItem(roots[0]);
        await WaitForLayoutAsync(tableView);

        tableView.HierarchyColumn = tableView.Columns[1];
        await WaitForLayoutAsync(tableView);

        var row = GetRow(tableView, 1);
        Assert.AreEqual(0d, row.Cells[0].HierarchyInset);
        Assert.AreEqual(Indent + ExpanderWidth, row.Cells[1].HierarchyInset);

        var expanderX = GetExpander(tableView, 0)!.TransformToVisual(GetRow(tableView, 0).Cells[1]).TransformPoint(default).X;
        Assert.AreEqual(0d, expanderX, 0.5d);

        // A hidden column cannot show the tree, so the first visible one does.
        tableView.Columns[1].Visibility = Visibility.Collapsed;
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual(Indent + ExpanderWidth, GetRow(tableView, 1).Cells[0].HierarchyInset);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Expander_ScrollsWithItsCell_AndIsCutWhereTheCellIs()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots, configure: AddWideColumn);
        tableView.ExpandItem(roots[0]);
        await WaitForLayoutAsync(tableView);

        tableView.SetValue(TableView.HorizontalOffsetProperty, 20d);
        await WaitForLayoutAsync(tableView);

        // The expander of the child row starts 16 into its cell, 4 of which are scrolled out of view.
        var row = GetRow(tableView, 1);
        var expander = GetExpander(tableView, 1)!;
        Assert.AreEqual(Indent, expander.TransformToVisual(row.Cells[0]).TransformPoint(default).X, 0.5d);
        Assert.AreEqual(4d, ((Microsoft.UI.Xaml.Media.RectangleGeometry)expander.Clip).Rect.X, 0.5d);

        tableView.SetValue(TableView.HorizontalOffsetProperty, 200d);
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual(Indent, expander.TransformToVisual(row.Cells[0]).TransformPoint(default).X, 0.5d);
        Assert.AreEqual(0d, ((Microsoft.UI.Xaml.Media.RectangleGeometry)expander.Clip).Rect.Width, "all of it is scrolled out of view");

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Expander_StaysWithAFrozenTreeColumn()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots, configure: x =>
        {
            AddWideColumn(x);
            x.FrozenColumnCount = 1;
        });
        tableView.ExpandItem(roots[0]);
        await WaitForLayoutAsync(tableView);

        var expander = GetExpander(tableView, 1)!;
        var before = expander.TransformToVisual(tableView).TransformPoint(default).X;

        tableView.SetValue(TableView.HorizontalOffsetProperty, 150d);
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual(before, expander.TransformToVisual(tableView).TransformPoint(default).X, 0.5d);
        Assert.AreEqual(Indent, expander.TransformToVisual(GetRow(tableView, 1).Cells[0]).TransformPoint(default).X, 0.5d);
        Assert.IsNull(expander.Clip);

        // A tree column that scrolls is cut by the frozen column it scrolls under.
        tableView.HierarchyColumn = tableView.Columns[1];
        tableView.SetValue(TableView.HorizontalOffsetProperty, 10d);
        await WaitForLayoutAsync(tableView);

        var cell = GetRow(tableView, 1).GetCell(1)!;
        Assert.AreEqual(Indent, expander.TransformToVisual(cell).TransformPoint(default).X, 0.5d);
        Assert.IsNull(expander.Clip, "16 into its cell, of which 10 are under the frozen column");

        tableView.SetValue(TableView.HorizontalOffsetProperty, 30d);
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual(14d, ((Microsoft.UI.Xaml.Media.RectangleGeometry)expander.Clip).Rect.X, 0.5d);

        await UnloadAsync(tableView);
    }

    private static void AddWideColumn(TableView tableView)
    {
        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Wide",
            Width = new GridLength(500),
            Binding = new Binding { Path = new PropertyPath(nameof(Node.Name)) }
        });
    }

    [UITestMethod]
    public async Task ChildrenChanges_UpdateTheExpander_OfACollapsedRow()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);

        roots[2].Children.Add(new Node("C1"));
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual(Visibility.Visible, GetExpander(tableView, 2)!.Visibility);

        roots[2].Children.Clear();
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual(Visibility.Collapsed, GetExpander(tableView, 2)!.Visibility);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task RecycledRows_ShowTheTreeOfTheirNewItem()
    {
        var roots = new TrackedCollection();

        for (var i = 0; i < 300; i++)
        {
            roots.Add(i % 2 == 0 ? new Node($"R{i}", new Node($"R{i}a", new Node($"R{i}a1"))) : new Node($"R{i}"));
        }

        var tableView = await CreateTableViewAsync(roots);
        tableView.ExpandAll();
        await WaitForLayoutAsync(tableView);

        foreach (var offset in new[] { 3_000d, 9_000d, 500d, 12_000d })
        {
            await ScrollToAsync(tableView, offset);

            var rows = tableView.FindDescendants().OfType<TableViewRow>().Where(x => x.Index >= 0).ToList();
            Assert.IsTrue(rows.Count > 0);

            foreach (var row in rows)
            {
                var item = (Node)row.Content!;
                var level = tableView.GetItemLevel(item);
                var expander = row.RowPresenter!.HierarchyExpander!;

                Assert.AreEqual((level * Indent) + ExpanderWidth, row.Cells[0].HierarchyInset, $"indent of {item}");
                Assert.AreEqual(item.Children.Count > 0, expander.Visibility is Visibility.Visible, $"expander of {item}");
                Assert.AreEqual(item.Children.Count > 0, expander.IsChecked is true, $"state of {item}");
            }
        }

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task UnloadedTable_LetsGoOfTheTree_AndTakesItBackWhenLoadedAgain()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);
        tableView.ExpandItem(roots[0]);
        await WaitForLayoutAsync(tableView);

        Assert.IsTrue(roots[0].Children.Subscribers > 0);

        await UnloadAsync(tableView);

        Assert.AreEqual(0, roots.Subscribers);
        Assert.AreEqual(0, roots[0].Children.Subscribers, "an expanded item's children");
        Assert.AreEqual(0, roots[1].Children.Subscribers, "a collapsed item's children, which its row listened to");
        Assert.AreEqual(roots[2].Subscribers, roots[0].Subscribers, "only what listens to any item's properties is left: its row's bindings");

        roots[0].Children.Add(new Node("A3"));

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual("A >A1 >A2 >A3 B C", Describe(tableView));
        Assert.IsTrue(roots[0].Children.Subscribers > 0);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task SortingAColumn_SortsEveryLevel_AndKeepsTheSelection()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);
        tableView.ExpandAll();
        tableView.SelectedItem = roots[1];
        await WaitForLayoutAsync(tableView);

        tableView.SortDescriptions.Add(new SortDescription(nameof(Node.Name), SortDirection.Descending));
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual("C B >B1 A >A2 >A1 >>A1b >>A1a", Describe(tableView));
        Assert.AreEqual(2 * Indent + ExpanderWidth, GetRow(tableView, 6).Cells[0].HierarchyInset);
        Assert.IsTrue(GetExpander(tableView, 3)!.IsChecked);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task FilterValues_ComeFromEveryItemOfTheTree()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);

        var items = tableView.FilterHandler.GetFilterItems(tableView.Columns[0], null);

        CollectionAssert.AreEquivalent(
            new[] { "A", "A1", "A1a", "A1b", "A2", "B", "B1", "C" },
            items.Select(x => x.Value?.ToString()).ToArray());

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Grouped_RowsBelowAGroup_ShowTheirTree()
    {
        var roots = CreateTree();
        roots[0].Kind = roots[2].Kind = "x";
        roots[1].Kind = "y";
        var tableView = await CreateTableViewAsync(roots, configure: x => x.DefaultGroupState = TableViewGroupState.Expanded);
        tableView.GroupDescriptions.Add(new GroupDescription(nameof(Node.Kind)));
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual("A C B", Describe(tableView));

        GetExpander(tableView, 0)!.IsChecked = true;
        await WaitForLayoutAsync(tableView);

        Assert.AreEqual("A >A1 >A2 C B", Describe(tableView));
        Assert.AreEqual(Indent + ExpanderWidth, GetRow(tableView, 1).Cells[0].HierarchyInset);
        Assert.IsTrue(GetExpander(tableView, 0)!.IsChecked);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task RowPeer_ExposesTheTree()
    {
        var roots = CreateTree();
        var tableView = await CreateTableViewAsync(roots);
        tableView.ExpandItem(roots[0]);
        await WaitForLayoutAsync(tableView);

        var parent = (TableViewRowAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(GetRow(tableView, 0));
        var child = (TableViewRowAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(GetRow(tableView, 1));
        var leaf = (TableViewRowAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(GetRow(tableView, 4));

        Assert.IsNotNull(parent.GetPattern(PatternInterface.ExpandCollapse));
        Assert.AreEqual(ExpandCollapseState.Expanded, parent.ExpandCollapseState);
        Assert.AreEqual(ExpandCollapseState.Collapsed, child.ExpandCollapseState);
        Assert.AreEqual(ExpandCollapseState.LeafNode, leaf.ExpandCollapseState);
        Assert.AreEqual(1, parent.GetLevel());
        Assert.AreEqual(2, child.GetLevel());

        ((IExpandCollapseProvider)child).Expand();
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B C", Describe(tableView));

        ((IExpandCollapseProvider)parent).Collapse();
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual("A B C", Describe(tableView));

        Assert.AreEqual(TableViewLocalizedStrings.ExpandRow, AutomationProperties.GetName(GetExpander(tableView, 0)!));

        await UnloadAsync(tableView);
    }

    private static string Describe(TableView tableView)
    {
        return string.Join(' ', tableView.Items.Select(x => new string('>', tableView.GetItemLevel(x)) + ((Node)x).Name));
    }

    private static TableViewRow GetRow(TableView tableView, int index)
    {
        return tableView.ContainerFromIndex(index) as TableViewRow
               ?? throw new AssertFailedException($"Row {index} is not realized.");
    }

    private static ToggleButton? GetExpander(TableView tableView, int index)
    {
        return GetRow(tableView, index).RowPresenter?.HierarchyExpander;
    }

    private static TextBlock GetText(TableView tableView, int row, int column)
    {
        return (TextBlock)GetRow(tableView, row).Cells[column].Content!;
    }

    private static Task UnloadAsync(TableView tableView)
    {
        return UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
    }

    private static TrackedCollection CreateTree()
    {
        return
        [
            new Node("A", new Node("A1", new Node("A1a"), new Node("A1b")), new Node("A2")),
            new Node("B", new Node("B1")),
            new Node("C"),
        ];
    }

    private static async Task<TableView> CreateTableViewAsync(TrackedCollection roots, System.Action<TableView>? configure = null)
    {
        var tableView = new TableView
        {
            Width = 600,
            Height = 400,
            RowHeight = 40,
            AutoGenerateColumns = false,
            SelectionMode = ListViewSelectionMode.Extended,
            ChildrenSelector = item => ((Node)item).Children,
        };

        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Name",
            Width = new GridLength(250),
            Binding = new Binding { Path = new PropertyPath(nameof(Node.Name)) }
        });

        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Kind",
            Width = new GridLength(150),
            Binding = new Binding { Path = new PropertyPath(nameof(Node.Kind)) }
        });

        configure?.Invoke(tableView);
        tableView.ItemsSource = roots;

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await WaitForLayoutAsync(tableView);

        return tableView;
    }
}
