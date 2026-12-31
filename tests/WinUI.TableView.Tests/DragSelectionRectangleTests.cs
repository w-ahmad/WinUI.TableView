using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Linq;
using System.Threading.Tasks;
using Windows.Foundation;

namespace WinUI.TableView.Tests;

[TestClass]
public class DragSelectionRectangleTests
{
    private static TableView CreateTableView(ListViewSelectionMode selectionMode = ListViewSelectionMode.Extended)
    {
        var tv = new TableView
        {
            ItemsSource = Enumerable.Range(0, 20).ToList(),
            SelectionMode = selectionMode,
        };
        tv.Columns.Add(new TableViewTextColumn { Header = "Col1" });
        tv.Columns.Add(new TableViewTextColumn { Header = "Col2" });
        return tv;
    }

    [UITestMethod]
    public Task DragAcrossCells_SelectsRange_WhenShowDragRectangleIsFalse()
        => VerifyCellDragAsync(startWithRectangleShown: false);

    [UITestMethod]
    public Task DragAcrossCells_SelectsRange_WhenRectangleIsHiddenDuringDrag()
        => VerifyCellDragAsync(startWithRectangleShown: true);

    private static async Task VerifyCellDragAsync(bool startWithRectangleShown)
    {
        var tv = await CreateAndLoadTableView();
        tv.SelectionUnit = TableViewSelectionUnit.Cell;
        tv.ShowDragRectangle = startWithRectangleShown;

        try
        {
            tv.LastSelectionUnit = TableViewSelectionUnit.Cell;
            tv.SelectionStartCellSlot = new TableViewCellSlot(1, 0);
            DragTo(tv, CellCenter(tv, 1, 0), start: true);
            await Task.Yield();

            tv.ShowDragRectangle = false;
            DragTo(tv, CellCenter(tv, 2, 1));
            await Task.Yield();

            CollectionAssert.AreEquivalent(
                new TableViewCellSlot[] { new(1, 0), new(1, 1), new(2, 0), new(2, 1) },
                tv.SelectedCells.ToArray());
        }
        finally
        {
            tv.EndDragSelection();
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
        }
    }

    [UITestMethod]
    public async Task DragAcrossRows_SelectsRange_WhenShowDragRectangleIsFalse()
    {
        var tv = await CreateAndLoadTableView();
        tv.SelectionUnit = TableViewSelectionUnit.Row;
        tv.ShowDragRectangle = false;

        try
        {
            tv.LastSelectionUnit = TableViewSelectionUnit.Row;
            tv.SelectionStartRowIndex = 1;
            DragTo(tv, CellCenter(tv, 1, 0), start: true);
            DragTo(tv, CellCenter(tv, 3, 1));
            await Task.Yield();

            CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, tv.SelectedItems.Cast<int>().ToArray());
        }
        finally
        {
            tv.EndDragSelection();
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
        }
    }

    [UITestMethod]
    public async Task ShowDragRectangle_SetTrueDuringDrag_ShowsRectangleOverTheDraggedArea()
    {
        var tv = await CreateAndLoadTableView();
        tv.ShowDragRectangle = false;
        var dragRectangle = GetDragRectangle(tv);

        var start = CellCenter(tv, 1, 0);
        var end = CellCenter(tv, 2, 1);
        DragTo(tv, start, start: true);
        DragTo(tv, end);
        Assert.AreEqual(Visibility.Collapsed, dragRectangle.Visibility);

        tv.ShowDragRectangle = true;

        Assert.AreEqual(Visibility.Visible, dragRectangle.Visibility);
        Assert.AreEqual(start.X, Canvas.GetLeft(dragRectangle), 0.5);
        Assert.AreEqual(start.Y, Canvas.GetTop(dragRectangle), 0.5);
        Assert.AreEqual(end.X - start.X, dragRectangle.Width, 0.5);
        Assert.AreEqual(end.Y - start.Y, dragRectangle.Height, 0.5);

        tv.EndDragSelection();
        Assert.AreEqual(Visibility.Collapsed, dragRectangle.Visibility);

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }

    [UITestMethod]
    public async Task ShowDragRectangle_SetTrueWithoutDrag_KeepsRectangleHidden()
    {
        var tv = await CreateAndLoadTableView();
        tv.ShowDragRectangle = false;

        tv.ShowDragRectangle = true;

        Assert.AreEqual(Visibility.Collapsed, GetDragRectangle(tv).Visibility);

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }

    private static Point CellCenter(TableView tv, int row, int column)
    {
        var cell = tv.GetCellFromSlot(new TableViewCellSlot(row, column))!;
        return cell.TransformToVisual(tv.DragRectangleCanvas).TransformPoint(
            new Point(cell.ActualWidth / 2, cell.ActualHeight / 2));
    }

    // What the table's pointer handlers do with the canvas point.
    private static void DragTo(TableView tv, Point point, bool start = false)
    {
        if (start)
            tv.StartDragSelection(point);
        else
            tv.UpdateDragRectangleVisual(point);

        tv.MakeSelectionInDragRect();
    }

    private static Border GetDragRectangle(TableView tv)
        => ((Panel)tv.DragRectangleCanvas!).Children.OfType<Border>().Single();

    [UITestMethod]
    public async Task LosingPointerCapture_EndsDragSelection()
    {
        var tv = await CreateAndLoadTableView(ListViewSelectionMode.Extended);
        tv.StartDragSelection(new Point(10, 10));
        Assert.IsTrue(tv.IsDragSelecting);

        // What the table's PointerCaptureLost does: on the platforms where the table captures the pointer itself,
        // nothing else would end the drag.
        tv.EndDragSelectionOnCaptureLost();

        Assert.IsFalse(tv.IsDragSelecting, "a lost capture should end the drag selection");

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }

    [UITestMethod]
    public async Task DragOverARowHeader_MakesItsRowTheCurrentRow()
    {
        var tv = await CreateAndLoadTableView(ListViewSelectionMode.Extended);
        await TableViewRowHostTestHelpers.WaitForLayoutAsync(tv);
        var top = tv.Rows.First(x => x.Index == 5).TransformToVisual(tv.Rows.First(x => x.Index == 0)).TransformPoint(default).Y;
        tv.LastSelectionUnit = TableViewSelectionUnit.Row;
        tv.CurrentRowIndex = 3;

        tv.StartDragSelection(new Point(2, top + 4));
        tv.EndDragSelection();

        Assert.AreEqual(5, tv.CurrentRowIndex, "the arrow keys should carry on from the row that was pressed");

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }

    [UITestMethod]
    public async Task EndDragSelection_OverARowHeader_CanBeReentered()
    {
        var tv = await CreateAndLoadTableView(ListViewSelectionMode.Extended);
        await TableViewRowHostTestHelpers.WaitForLayoutAsync(tv);
        var top = tv.Rows.First(x => x.Index == 5).TransformToVisual(tv.Rows.First(x => x.Index == 0)).TransformPoint(default).Y;
        tv.LastSelectionUnit = TableViewSelectionUnit.Row;
        tv.CurrentRowIndex = 3;
        tv.StartDragSelection(new Point(2, top + 4));
        tv.UpdateDragRectangleVisual(new Point(2, top + 6));

        // Stands in for the PointerCaptureLost that releasing the pointer raises.
        var reentered = false;
        GetDragRectangle(tv).RegisterPropertyChangedCallback(UIElement.VisibilityProperty, (_, _) =>
        {
            reentered = true;
            tv.EndDragSelection();
        });

        tv.EndDragSelection();

        Assert.IsTrue(reentered);
        Assert.IsFalse(tv.IsDragSelecting);
        Assert.AreEqual(5, tv.CurrentRowIndex);

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }

    private static async Task<TableView> CreateAndLoadTableView(ListViewSelectionMode selectionMode = ListViewSelectionMode.Extended)
    {
        var tv = CreateTableView(selectionMode);
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tv);
        return tv;
    }

    [UITestMethod]
    public void ShowDragRectangle_DefaultsToTrue()
    {
        var tv = new TableView();
        Assert.IsTrue(tv.ShowDragRectangle);
    }

    [UITestMethod]
    public void ShowDragRectangle_CanBeSetToFalse()
    {
        var tv = new TableView();
        tv.ShowDragRectangle = false;
        Assert.IsFalse(tv.ShowDragRectangle);
    }

    [UITestMethod]
    public async Task StartDragSelection_SetsIsDragging_WhenExtendedMode()
    {
        var tv = await CreateAndLoadTableView(ListViewSelectionMode.Extended);
        Assert.IsFalse(tv.IsDragSelecting);

        tv.StartDragSelection(new Point(10, 10));

        Assert.IsTrue(tv.IsDragSelecting);

        tv.EndDragSelection();
        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }

    [UITestMethod]
    public void StartDragSelection_DoesNotStart_WhenSingleMode()
    {
        var tv = CreateTableView(ListViewSelectionMode.Single);

        tv.StartDragSelection(new Point(10, 10));

        Assert.IsFalse(tv.IsDragSelecting);
    }

    [UITestMethod]
    public void StartDragSelection_DoesNotStart_WhenNoneMode()
    {
        var tv = CreateTableView(ListViewSelectionMode.None);

        tv.StartDragSelection(new Point(10, 10));

        Assert.IsFalse(tv.IsDragSelecting);
    }

    [UITestMethod]
    public async Task StartDragSelection_StartsButNoRectangle_WhenShowDragRectangleIsFalse()
    {
        var tv = await CreateAndLoadTableView(ListViewSelectionMode.Extended);
        tv.ShowDragRectangle = false;

        tv.StartDragSelection(new Point(10, 10));

        // Drag selection and auto-scroll are active, but rectangle visual is not shown
        Assert.IsTrue(tv.IsDragSelecting);
        Assert.AreEqual(Visibility.Collapsed, (tv.DragRectangleCanvas as Panel)?.Children.OfType<Border>().FirstOrDefault()?.Visibility);

        tv.EndDragSelection();
        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }

    [UITestMethod]
    public async Task StartDragSelection_Starts_InMultipleMode()
    {
        var tv = await CreateAndLoadTableView(ListViewSelectionMode.Multiple);

        tv.StartDragSelection(new Point(10, 10));

        Assert.IsTrue(tv.IsDragSelecting);

        tv.EndDragSelection();
        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }

    [UITestMethod]
    public async Task EndDragSelection_ResetsIsDragging()
    {
        var tv = await CreateAndLoadTableView(ListViewSelectionMode.Extended);
        tv.StartDragSelection(new Point(10, 10));
        Assert.IsTrue(tv.IsDragSelecting);

        tv.EndDragSelection();

        Assert.IsFalse(tv.IsDragSelecting);

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }

    [UITestMethod]
    public void EndDragSelection_IsIdempotent()
    {
        var tv = CreateTableView(ListViewSelectionMode.Extended);
        tv.StartDragSelection(new Point(10, 10));

        tv.EndDragSelection();
        tv.EndDragSelection(); // second call should not throw

        Assert.IsFalse(tv.IsDragSelecting);
    }

    [UITestMethod]
    public async Task ShowDragRectangle_SetFalse_HidesRectangleButKeepsDragActive()
    {
        var tv = await CreateAndLoadTableView(ListViewSelectionMode.Extended);
        tv.StartDragSelection(new Point(10, 10));
        Assert.IsTrue(tv.IsDragSelecting);

        tv.ShowDragRectangle = false;

        // Drag selection and auto-scroll remain active, but rectangle visual is hidden
        Assert.IsTrue(tv.IsDragSelecting);

        tv.EndDragSelection();
        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }

    [UITestMethod]
    public void ShowDragRectangleProperty_IsRegistered()
    {
        var tv = new TableView();
        var value = tv.GetValue(TableView.ShowDragRectangleProperty);
        Assert.IsInstanceOfType(value, typeof(bool));
        Assert.IsTrue((bool)value);
    }

    [UITestMethod]
    public void ShowDragRectangleProperty_CanBeSetViaDP()
    {
        var tv = new TableView();
        tv.SetValue(TableView.ShowDragRectangleProperty, false);
        Assert.IsFalse(tv.ShowDragRectangle);
    }

    [UITestMethod]
    public void StartDragSelection_StartsEvenWhenCanvasIsNull()
    {
        // Before OnApplyTemplate, DragRectangleCanvas is null
        var tv = CreateTableView(ListViewSelectionMode.Extended);
        Assert.IsNull(tv.DragRectangleCanvas);

        tv.StartDragSelection(new Point(10, 10));

        // Drag selection and auto-scroll start even without canvas (rectangle visual just won't show)
        Assert.IsTrue(tv.IsDragSelecting);

        tv.EndDragSelection();
    }

    [UITestMethod]
    public void UpdateDragRectangleVisual_DoesNotCrash_WhenNotDragging()
    {
        var tv = CreateTableView();

        // Should be a no-op, not throw
        tv.UpdateDragRectangleVisual(new Point(50, 50));

        Assert.IsFalse(tv.IsDragSelecting);
    }

    [UITestMethod]
    public async Task SelectCellRange_SelectsTheProvidedRangeAndRaisesOneSelectionChangedEvent()
    {
        var tv = await CreateAndLoadTableView();
        var eventCount = 0;
        tv.CellSelectionChanged += (_, _) => eventCount++;

        tv.SelectCellRange(TableViewCellSlotRange.FromCoordinates(0, 0, 1, 1));

        Assert.AreEqual(4, tv.SelectedCells.Count);
        Assert.IsTrue(tv.SelectedCells.Contains(new TableViewCellSlot(0, 0)));
        Assert.IsTrue(tv.SelectedCells.Contains(new TableViewCellSlot(0, 1)));
        Assert.IsTrue(tv.SelectedCells.Contains(new TableViewCellSlot(1, 0)));
        Assert.IsTrue(tv.SelectedCells.Contains(new TableViewCellSlot(1, 1)));
        Assert.AreEqual(1, eventCount);

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }

    [UITestMethod]
    public async Task DeselectCellRange_DeselectsTheProvidedRangeAndRaisesOneSelectionChangedEvent()
    {
        var tv = await CreateAndLoadTableView();
        tv.SelectCellRange(TableViewCellSlotRange.FromCoordinates(0, 0, 1, 1));

        var eventCount = 0;
        tv.CellSelectionChanged += (_, _) => eventCount++;

        tv.DeselectCellRange(TableViewCellSlotRange.FromCoordinates(0, 0, 1, 1));

        Assert.AreEqual(0, tv.SelectedCells.Count);
        Assert.AreEqual(1, eventCount);

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tv);
    }
}
