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
        => VerifyCellDragAsync(hideDuringDrag: false);

    [UITestMethod]
    public Task DragAcrossCells_SelectsRange_WhenRectangleIsHiddenDuringDrag()
        => VerifyCellDragAsync(hideDuringDrag: true);

    private static async Task VerifyCellDragAsync(bool hideDuringDrag)
    {
        var tv = CreateTableView();
        tv.SelectionUnit = TableViewSelectionUnit.Cell;
        tv.ShowDragRectangle = hideDuringDrag;
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tv);

        try
        {
            Point CellCenter(int row, int column)
            {
                var cell = tv.GetCellFromSlot(new TableViewCellSlot(row, column))!;
                return cell.TransformToVisual(tv.DragRectangleCanvas).TransformPoint(
                    new Point(cell.ActualWidth / 2, cell.ActualHeight / 2));
            }

            tv.LastSelectionUnit = TableViewSelectionUnit.Cell;
            tv.SelectionStartCellSlot = new TableViewCellSlot(1, 0);
            tv.StartDragSelection(CellCenter(1, 0));
            tv.MakeSelectionInDragRect();
            await Task.Yield();

            tv.ShowDragRectangle = false;
            tv.UpdateDragRectangleVisual(CellCenter(2, 1));
            tv.MakeSelectionInDragRect();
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
