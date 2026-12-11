using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using Windows.Foundation;
using WinUI.TableView.Extensions;

namespace WinUI.TableView.Tests;

[TestClass]
public class TableViewColumnReorderTests
{
    private TableView? _tableView;

    public TestContext TestContext { get; set; } = null!;

    [TestCleanup]
    public async Task CleanupAsync()
    {
        if (_tableView is not null)
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(_tableView);
        }
    }

    [UITestMethod]
    public async Task Move_ToSameIndex_KeepsColumnPropertyNotifications()
    {
        var tableView = await CreateTableViewAsync();
        var column = tableView.Columns[1];

        tableView.Columns.Move(1, 1);

        var changes = CaptureColumnPropertyChanges(tableView);
        column.ActualWidth += 40;

        Assert.Contains(nameof(TableViewColumn.ActualWidth), changes,
            "Moving a column onto its own index must not switch off ColumnPropertyChanged");
    }

    [UITestMethod]
    public async Task Move_ToSameIndex_KeepsCollectionNotifications()
    {
        var tableView = await CreateTableViewAsync();
        var headerRow = tableView.FindDescendant<TableViewHeaderRow>()!;

        tableView.Columns.Move(1, 1);

        var added = new TableViewTextColumn
        {
            Header = "Added",
            Binding = new Binding { Path = new PropertyPath(nameof(ReorderTestItem.Name)) }
        };
        tableView.Columns.Add(added);

        Assert.AreSame(tableView, added.TableView,
            "A column added after a same-index move must still be attached to the table");
        Assert.Contains(h => h.Column == added, headerRow.Headers,
            "A column added after a same-index move must still get a header");
    }

    [UITestMethod]
    public async Task Move_WithInvalidIndex_KeepsColumnPropertyNotifications()
    {
        var tableView = await CreateTableViewAsync();
        var column = tableView.Columns[0];

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => tableView.Columns.Move(0, 99));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => tableView.Columns.Move(-1, 0));

        var changes = CaptureColumnPropertyChanges(tableView);
        column.ActualWidth += 40;

        Assert.Contains(nameof(TableViewColumn.ActualWidth), changes,
            "A rejected move must not switch off ColumnPropertyChanged");
    }

    [UITestMethod]
    public async Task Move_WhenCollectionChangedHandlerThrows_KeepsColumnPropertyNotifications()
    {
        var tableView = await CreateTableViewAsync();
        var column = tableView.Columns[0];

        void ThrowOnMove(object? sender, NotifyCollectionChangedEventArgs e) => throw new InvalidOperationException();

        tableView.Columns.CollectionChanged += ThrowOnMove;
        Assert.ThrowsExactly<InvalidOperationException>(() => tableView.Columns.Move(0, 2));
        tableView.Columns.CollectionChanged -= ThrowOnMove;

        var changes = CaptureColumnPropertyChanges(tableView);
        column.ActualWidth += 40;

        Assert.Contains(nameof(TableViewColumn.ActualWidth), changes,
            "A move that failed part-way must not switch off ColumnPropertyChanged");
    }

    [UITestMethod]
    public async Task Move_ToDifferentIndex_KeepsHeaderControl()
    {
        var tableView = await CreateTableViewAsync();
        var headerRow = tableView.FindDescendant<TableViewHeaderRow>()!;
        var column = tableView.Columns[0];
        var header = column.HeaderControl;
        var style = new Style(typeof(TableViewColumnHeader));
        header!.Style = style;

        tableView.Columns.Move(0, 2);

        Assert.AreSame(column, tableView.Columns[2], "Precondition: the column moved");
        Assert.IsNotNull(header, "Precondition: the column had a header");
        Assert.AreSame(header, column.HeaderControl,
            "A moved column must keep pointing at its header");
        Assert.AreSame(style, header.Style,
            "Moving a column must not replace a style set on its header");
        Assert.AreSame(header, headerRow.Headers[2],
            "The moved column's header must sit at the column's new position");
    }

    [UITestMethod]
    public async Task Drop_WithLeadingColumnCollapsed_MovesDraggedColumn()
    {
        var tableView = await CreateTableViewAsync();
        var (hidden, first, second) = (tableView.Columns[0], tableView.Columns[1], tableView.Columns[2]);
        hidden.Visibility = Visibility.Collapsed;
        tableView.UpdateLayout();

        TableViewColumn? reordered = null;
        tableView.ColumnReordered += (_, e) => reordered = e.Column;

        DragHeaderOnto(tableView, second, first, offsetFromCenter: -6);

        CollectionAssert.AreEqual(new[] { hidden, second, first }, tableView.Columns.ToArray(),
            "The dragged column must move, and the collapsed column must stay in place");
        Assert.AreSame(second, reordered, "ColumnReordered must report the dragged column");
    }

    [UITestMethod]
    public async Task Drop_AcrossCollapsedMiddleColumn_MovesDraggedColumn()
    {
        var tableView = await CreateTableViewAsync();
        var (first, hidden, last) = (tableView.Columns[0], tableView.Columns[1], tableView.Columns[2]);
        hidden.Visibility = Visibility.Collapsed;
        tableView.UpdateLayout();

        DragHeaderOnto(tableView, first, last, offsetFromCenter: 6);

        CollectionAssert.AreEqual(new[] { last, first }, tableView.Columns.VisibleColumns.ToArray(),
            "Dragging right across a collapsed column must reorder the visible columns");
        tableView.UpdateLayout();

        DragHeaderOnto(tableView, first, last, offsetFromCenter: -6);

        CollectionAssert.AreEqual(new[] { first, last }, tableView.Columns.VisibleColumns.ToArray(),
            "Dragging left across a collapsed column must reorder the visible columns");
    }

    [UITestMethod]
    public async Task Drop_OnHeaderLeftPadding_MovesDraggedColumn()
    {
        var tableView = await CreateTableViewAsync();
        var (target, dragged) = (tableView.Columns[0], tableView.Columns[2]);

        DragHeaderOnto(tableView, dragged, target, offsetFromCenter: 2 - (target.HeaderControl!.ActualWidth / 2));

        Assert.AreSame(dragged, tableView.Columns[0],
            "Dropping on a header's left padding must move the dragged column before it");
    }

    [UITestMethod]
    public async Task Drop_OnFrozenHeaderOverScrolledHeader_UsesFrozenHeader()
    {
        // Frozen header spans x 0-300; scrolled by 400, column 1 spans x -100-200 and lies under it.
        // The drop point is left of the frozen header's midpoint but right of the scrolled header's, so only the frozen header wins.
        var tableView = await CreateTableViewAsync(columnCount: 4, columnWidth: 300, frozenColumnCount: 1);
        var (frozen, scrolled, dragged) = (tableView.Columns[0], tableView.Columns[1], tableView.Columns[3]);

        tableView.SetValue(TableView.HorizontalOffsetProperty, 400d);
        tableView.UpdateLayout();

        var headerRow = tableView.FindDescendant<TableViewHeaderRow>()!;
        var frozenLeft = frozen.HeaderControl!.TransformToVisual(headerRow).TransformPoint(new Point(0, 0)).X;
        var frozenMid = frozenLeft + (frozen.HeaderControl.ActualWidth / 2);
        var scrolledLeft = scrolled.HeaderControl!.TransformToVisual(headerRow).TransformPoint(new Point(0, 0)).X;
        var scrolledMid = scrolledLeft + (scrolled.HeaderControl.ActualWidth / 2);
        var dropX = frozenMid - 50;

        Assert.IsTrue(tableView.HorizontalOffset > 0d, "Precondition: the table scrolled horizontally");
        Assert.IsTrue(scrolledMid < dropX, "Precondition: the drop point lies past the scrolled header's midpoint");
        Assert.IsTrue(dropX < frozenMid, "Precondition: the drop point lies before the frozen header's midpoint");

        DragHeaderOnto(tableView, dragged, frozen, offsetFromCenter: -50);

        Assert.AreSame(dragged, tableView.Columns[0],
            "A drop over a frozen header must use the frozen header, not the scrolled one under it");
    }

    [UITestMethod]
    public async Task DropIndicator_WhileScrolled_KeepsHeadersScrolled()
    {
        var tableView = await CreateTableViewAsync(columnCount: 4, columnWidth: 300);
        tableView.SetValue(TableView.HorizontalOffsetProperty, 400d);
        tableView.UpdateLayout();

        var headerRow = tableView.FindDescendant<TableViewHeaderRow>()!;
        var header = tableView.Columns[2].HeaderControl!;
        double HeaderX() => header.TransformToVisual(headerRow).TransformPoint(new Point(0, 0)).X;
        var scrolledX = HeaderX();

        Assert.IsTrue(tableView.HorizontalOffset > 0d, "Precondition: the table scrolled horizontally");

        headerRow.ShowColumnDropIndicator(scrolledX + (header.ActualWidth / 2) + 6, new RenderTargetBitmap());
        tableView.UpdateLayout();

        Assert.AreEqual(scrolledX, HeaderX(), 0.5, "Showing the drop indicator must keep the headers scrolled");

        headerRow.ColumnDropCompleted(tableView.Columns[1], applyDrop: false);
        tableView.UpdateLayout();

        Assert.AreEqual(scrolledX, HeaderX(), 0.5, "Hiding the drop indicator must keep the headers scrolled");
    }

    private static void DragHeaderOnto(TableView tableView, TableViewColumn dragged, TableViewColumn target, double offsetFromCenter)
    {
        var headerRow = tableView.FindDescendant<TableViewHeaderRow>()!;
        var targetHeader = target.HeaderControl!;
        var targetX = targetHeader.TransformToVisual(headerRow).TransformPoint(new Point(0, 0)).X;
        var position = targetX + (targetHeader.ActualWidth / 2) + offsetFromCenter;

        headerRow.ShowColumnDropIndicator(position, new RenderTargetBitmap());
        headerRow.ColumnDropCompleted(dragged, applyDrop: true);
    }

#if WINDOWS
    [UITestMethod]
    public async Task DropOnOriginalPosition_ThenResize_CellsFollowHeaderWidth()
    {
        var tableView = await CreateTableViewAsync();
        var column = tableView.Columns[1];

        var reorderEvents = 0;
        tableView.ColumnReordering += (_, _) => reorderEvents++;
        tableView.ColumnReordered += (_, _) => reorderEvents++;

        DragHeaderOnto(tableView, column, column, offsetFromCenter: 6);

        Assert.AreSame(column, tableView.Columns[1], "Precondition: the drop left the column where it was");
        Assert.AreEqual(0, reorderEvents, "A drop that moves nothing must not raise the reorder events");

        var newWidth = column.ActualWidth + 60;
        column.HeaderControl!.Width = newWidth;

        AssertCellsMatchWidth(tableView, column, newWidth);
    }

    [UITestMethod]
    public async Task DropOnOriginalPosition_ThenLiveResizeDrag_CellsFollowHeaderWidth()
    {
        var tableView = await CreateTableViewAsync();
        var column = tableView.Columns[1];

        DragHeaderOnto(tableView, column, column, offsetFromCenter: -6);

        var newWidth = column.ActualWidth + 60;
        tableView.BeginColumnResizeLive(column);
        tableView.UpdateColumnResizeLive(newWidth);
        AssertCellsMatchWidth(tableView, column, newWidth);
        tableView.EndColumnResizeLive(newWidth);

        AssertCellsMatchWidth(tableView, column, newWidth);
        Assert.AreEqual(newWidth, column.HeaderControl!.Width, 0.01,
            "The header must keep the committed width");
    }

    [UITestMethod]
    public async Task DropOnOtherColumn_ThenResize_CellsFollowHeaderWidth()
    {
        var tableView = await CreateTableViewAsync();
        var column = tableView.Columns[0];
        var target = tableView.Columns[2];

        DragHeaderOnto(tableView, column, target, offsetFromCenter: 6);

        Assert.AreSame(column, tableView.Columns[2], "Precondition: the drop moved the column to the end");

        await Task.Delay(100, TestContext.CancellationToken);

        const double newWidth = 240d;
        column.Width = new GridLength(newWidth, GridUnitType.Pixel);

        Assert.IsNotNull(column.HeaderControl, "A moved column must keep its header");
        Assert.AreEqual(newWidth, column.HeaderControl.Width, 0.01,
            "Setting a moved column's Width must resize its header");
        AssertCellsMatchWidth(tableView, column, newWidth);
    }

    private static void AssertCellsMatchWidth(TableView tableView, TableViewColumn column, double expectedWidth)
    {
        var cells = tableView.FindDescendants().OfType<TableViewRow>()
            .Where(r => r.IsLoaded)
            .Select(r => r.Cells.FirstOrDefault(c => c.Column == column))
            .OfType<TableViewCell>()
            .ToList();

        Assert.IsNotEmpty(cells, "Precondition: at least one realized cell for the column");

        foreach (var cell in cells)
        {
            Assert.AreEqual(expectedWidth, cell.Width, 0.01,
                $"Cell width must match the header width for column '{column.Header}'");
        }
    }
#endif

    private static List<string> CaptureColumnPropertyChanges(TableView tableView)
    {
        var changes = new List<string>();
        tableView.Columns.ColumnPropertyChanged += (_, e) => changes.Add(e.PropertyName);
        return changes;
    }

    private async Task<TableView> CreateTableViewAsync(int columnCount = 3, double? columnWidth = null, int frozenColumnCount = 0)
    {
        var tableView = new TableView
        {
            Width = 800,
            Height = 400,
            AutoGenerateColumns = false,
            FrozenColumnCount = frozenColumnCount
        };

        var paths = new[] { nameof(ReorderTestItem.Name), nameof(ReorderTestItem.Value), nameof(ReorderTestItem.Description) };

        for (var i = 0; i < columnCount; i++)
        {
            var column = new TableViewTextColumn
            {
                Header = i < paths.Length ? paths[i] : $"{paths[i % paths.Length]}{i}",
                Binding = new Binding { Path = new PropertyPath(paths[i % paths.Length]) }
            };

            if (columnWidth is { } width)
            {
                column.Width = new GridLength(width);
            }

            tableView.Columns.Add(column);
        }

        tableView.ItemsSource = new[]
        {
            new ReorderTestItem { Name = "Alpha", Value = 3, Description = "First item" },
            new ReorderTestItem { Name = "Beta",  Value = 1, Description = "Second item" },
            new ReorderTestItem { Name = "Gamma", Value = 2, Description = "Third item" }
        };

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        _tableView = tableView;

        return tableView;
    }

    private sealed class ReorderTestItem
    {
        public string Name { get; set; } = string.Empty;
        public int Value { get; set; }
        public string Description { get; set; } = string.Empty;
    }
}
