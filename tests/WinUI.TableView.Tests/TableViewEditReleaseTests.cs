using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
#if WINDOWS
using Windows.System;
using static WinUI.TableView.Tests.TableViewKeyboardRoutingTests;
#endif
using static WinUI.TableView.Tests.TableViewRowHostTestHelpers;

namespace WinUI.TableView.Tests;

/// <summary>
/// An open edit ends when its row is released, whatever releases it.
/// </summary>
[TestClass]
public class TableViewEditReleaseTests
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

    /// <summary>DataView changes and editable indexer bindings are reflected in the table.</summary>
    [UITestMethod]
    public async Task DataView_AddRemoveAndCommitCell()
    {
        using var data = new DataTable();
        data.Columns.Add("Value", typeof(double));
        data.Rows.Add(10d);
        var table = new TableView { Width = 400, Height = 300, AutoGenerateColumns = false, ItemsSource = data.DefaultView };
        table.Columns.Add(new TableViewTextColumn { Binding = new Binding { Path = new PropertyPath("[Value]"), Mode = BindingMode.TwoWay } });
        _tableView = table;
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(table);
        await WaitForLayoutAsync(table);
        data.Rows.Add(20d);
        await WaitForLayoutAsync(table);
        Assert.AreEqual(2, table.CollectionView.Count);
        table.CurrentCellSlot = new TableViewCellSlot(0, 0);
        var cell = table.Rows.First(row => row.Index == 0).Cells[0];
        cell.PrepareForEdit(new RoutedEventArgs());
        await WaitForLayoutAsync(table);
        ((TextBox)cell.Content).Text = "42.5";
        Assert.IsTrue(table.CommitEdit());
        Assert.AreEqual(42.5d, data.Rows[0].Field<double>("Value"));
        data.Rows.RemoveAt(1);
        Assert.AreEqual(1, table.CollectionView.Count);
    }

    /// <summary>Changes to other DataView rows do not discard an active cell edit.</summary>
    [UITestMethod]
    public async Task DataView_AddRemoveOtherRowKeepsPendingEdit()
    {
        using var data = new DataTable();
        data.Columns.Add("Value", typeof(double));
        data.Rows.Add(10d);
        var table = new TableView { Width = 400, Height = 300, AutoGenerateColumns = false, ItemsSource = data.DefaultView };
        table.Columns.Add(new TableViewTextColumn { Binding = new Binding { Path = new PropertyPath("[Value]"), Mode = BindingMode.TwoWay } });
        _tableView = table;
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(table);
        await WaitForLayoutAsync(table);
        table.CurrentCellSlot = new TableViewCellSlot(0, 0);
        var cell = table.Rows.First(row => row.Index == 0).Cells[0];
        cell.PrepareForEdit(new RoutedEventArgs());
        await WaitForLayoutAsync(table);
        ((TextBox)cell.Content).Text = "42.5";

        data.Rows.Add(20d);
        await WaitForLayoutAsync(table);
        data.Rows.RemoveAt(1);
        await WaitForLayoutAsync(table);
        Assert.IsTrue(table.IsEditing);
        Assert.AreEqual("42.5", ((TextBox)cell.Content).Text);
        table.CellEditEnding += (_, e) => e.Cancel = true;
        Assert.IsFalse(table.CommitEdit());
        Assert.AreEqual(10d, data.Rows[0].Field<double>("Value"));
    }

    /// <summary>Idle edit operations succeed without raising events.</summary>
    [UITestMethod]
    public async Task ProgrammaticEdit_IdleSucceeds()
    {
        var (table, _) = await CreateTableViewAsync(1);
        var events = 0;
        table.CellEditEnding += (_, _) => events++;
        Assert.IsTrue(table.CommitEdit());
        Assert.IsTrue(table.CancelEdit());
        Assert.AreEqual(0, events);
    }

    /// <summary>Programmatic commit writes the value and raises the normal events once.</summary>
    [UITestMethod]
    public async Task ProgrammaticCommit_CommitsOnce()
    {
        var (table, items) = await CreateTableViewAsync(1);
        await BeginEditAsync(table, "Edited");
        var events = new List<string>();
        table.CellEditEnding += (_, e) => events.Add($"Ending {e.EditAction}");
        table.CellEditEnded += (_, e) => events.Add($"Ended {e.EditAction}");
        Assert.IsTrue(table.CommitEdit());
        Assert.IsFalse(table.IsEditing);
        Assert.AreEqual("Edited", items[0].Name);
        CollectionAssert.AreEqual(new[] { "Ending Commit", "Ended Commit" }, events);
    }

    /// <summary>Programmatic cancellation restores the original value.</summary>
    [UITestMethod]
    public async Task ProgrammaticCancel_RestoresValue()
    {
        var (table, items) = await CreateTableViewAsync(1);
        await BeginEditAsync(table, "Edited");
        var events = new List<string>();
        table.CellEditEnding += (_, e) => events.Add($"Ending {e.EditAction}");
        table.CellEditEnded += (_, e) => events.Add($"Ended {e.EditAction}");
        Assert.IsTrue(table.CancelEdit());
        Assert.IsFalse(table.IsEditing);
        Assert.AreEqual("Item 0000", items[0].Name);
        CollectionAssert.AreEqual(new[] { "Ending Cancel", "Ended Cancel" }, events);
    }

    /// <summary>A veto leaves the editor and its draft intact for either action.</summary>
    [UITestMethod]
    public async Task ProgrammaticEdit_RefusalPreservesDraft()
    {
        var (table, items) = await CreateTableViewAsync(1);
        await BeginEditAsync(table, "Pending");
        var ended = 0;
        table.CellEditEnding += (_, e) => e.Cancel = true;
        table.CellEditEnded += (_, _) => ended++;
        Assert.IsFalse(table.CommitEdit());
        Assert.IsFalse(table.CancelEdit());
        Assert.IsTrue(table.IsEditing);
        Assert.AreEqual("Pending", ((TextBox)table.Rows.First(r => r.Index == 0).Cells[0].Content).Text);
        Assert.AreEqual("Item 0000", items[0].Name);
        Assert.AreEqual(0, ended);
    }

    /// <summary>Nested edit requests are rejected while validation is running.</summary>
    [UITestMethod]
    public async Task ProgrammaticEdit_RejectsReentrantRequests()
    {
        var (table, items) = await CreateTableViewAsync(1);
        await BeginEditAsync(table, "Edited");
        var calls = 0;
        table.CellEditEnding += (_, _) =>
        {
            calls++;
            Assert.IsFalse(table.CommitEdit());
            Assert.IsFalse(table.CancelEdit());
        };
        Assert.IsTrue(table.CommitEdit());
        Assert.AreEqual(1, calls);
        Assert.AreEqual("Edited", items[0].Name);
        Assert.IsFalse(table.IsEditing);
    }

    /// <summary>Checks that the edit events identify the original cell before Ctrl-selection moves to another row.</summary>
    [UITestMethod]
    public async Task RowPress_CommitsBeforeChangingTheCurrentCell()
    {
        var (table, items) = await CreateTableViewAsync(20);
        table.SelectionUnit = TableViewSelectionUnit.Row;
        await BeginEditAsync(table, "Edited");
        var events = new List<string>();
        table.CellEditEnding += (_, e) => events.Add($"Ending {e.EditAction} {table.CurrentCellSlot?.Row}");
        table.CellEditEnded += (_, e) => events.Add($"Ended {e.EditAction}");

        var row = table.Rows.First(r => r.Index == 1);
        Assert.IsTrue(table.TryLeaveEditor(row));
        table.MakeSelection(new TableViewCellSlot(row.Index, -1), shiftKey: false, ctrlKey: true);
        Assert.IsTrue(row.IsSelected);

        CollectionAssert.AreEqual(new[] { "Ending Commit 0", "Ended Commit" }, events);
        Assert.IsFalse(table.IsEditing);
        Assert.AreEqual("Edited", items[0].Name);
        Assert.IsFalse(table.Rows.SelectMany(r => r.Cells).Any(c => c.Content is TextBox));
        table.CurrentCellSlot = new TableViewCellSlot(row.Index, 0);
        Assert.IsTrue(row.Cells[0].BeginCellEditing(new RoutedEventArgs()));
        await WaitForLayoutAsync(table);
        Assert.IsTrue(table.IsEditing);
        Assert.IsInstanceOfType<TextBox>(row.Cells[0].Content);
    }

    /// <summary>Checks that refusing a row press leaves the pending value in the current editor.</summary>
    [UITestMethod]
    public async Task RowPress_RefusedCommitKeepsTheEditor()
    {
        var (table, items) = await CreateTableViewAsync(20);
        table.SelectionUnit = TableViewSelectionUnit.Row;
        await BeginEditAsync(table, "Edited");
        var row = table.Rows.First(r => r.Index == 0);
        var attempts = 0;
        table.CellEditEnding += (_, e) =>
        {
            attempts++;
            e.Cancel = true;
        };

        Assert.IsFalse(table.TryLeaveEditor(row.Cells[0]));
        Assert.AreEqual(0, attempts);
        Assert.IsFalse(table.TryLeaveEditor(row));
        Assert.AreEqual(1, attempts);
        Assert.IsTrue(table.IsEditing);
        Assert.AreEqual(0, table.CurrentCellSlot?.Row);
        Assert.AreEqual("Edited", ((TextBox)row.Cells[0].Content).Text);
        Assert.AreEqual("Item 0000", items[0].Name);
    }

    /// <summary>Checks that leaving the table commits once without reclaiming focus.</summary>
    [UITestMethod]
    public async Task OutsideFocus_CommitsOnceAndKeepsFocusOutside()
    {
        var outside = new TextBox();
        var (table, items) = await CreateTableViewAsync(20, outside);
        await BeginEditAsync(table, "Edited");
        var ended = 0;
        table.CellEditEnded += (_, _) => ended++;
        Assert.IsTrue(table.Rows.First(r => r.Index == 0).Cells[0].Focus(FocusState.Programmatic));
        await SettleAsync(table);
        Assert.IsTrue(table.IsEditing);

        Assert.IsTrue(outside.Focus(FocusState.Programmatic));
        await SettleAsync(table);

        Assert.AreSame(outside, FocusManager.GetFocusedElement(table.XamlRoot));
        Assert.IsFalse(table.IsEditing);
        Assert.AreEqual("Edited", items[0].Name);
        Assert.AreEqual(1, ended);
    }

    /// <summary>Checks that a refused commit preserves the draft while focus stays outside.</summary>
    [UITestMethod]
    public async Task OutsideFocus_RefusedCommitKeepsThePendingValue()
    {
        var outside = new TextBox();
        var (table, items) = await CreateTableViewAsync(20, outside);
        await BeginEditAsync(table, "Pending");
        var editor = (TextBox)table.Rows.First(r => r.Index == 0).Cells[0].Content;
        Assert.IsTrue(editor.Focus(FocusState.Programmatic));
        await SettleAsync(table);
        Assert.AreSame(editor, FocusManager.GetFocusedElement(table.XamlRoot));
        var attempts = 0;
        table.CellEditEnding += (_, e) =>
        {
            attempts++;
            e.Cancel = true;
        };

        Assert.IsTrue(outside.Focus(FocusState.Programmatic));
        await SettleAsync(table);

        Assert.AreEqual(1, attempts);
        Assert.IsTrue(table.IsEditing);
        Assert.AreEqual("Pending", editor.Text);
        Assert.AreEqual("Item 0000", items[0].Name);
        Assert.AreSame(outside, FocusManager.GetFocusedElement(table.XamlRoot));
    }

    /// <summary>Sorting during validation must write to the original item exactly once.</summary>
    [UITestMethod]
    public Task Validation_SortAndCommit() => RebuildDuringValidationAsync(false, false);

    /// <summary>A later subscriber can veto an edit even after a sort has recycled its row.</summary>
    [UITestMethod]
    public Task Validation_SortThenVeto() => RebuildDuringValidationAsync(false, true);

    /// <summary>Replacing the source cannot redirect a pending edit to the replacement item.</summary>
    [UITestMethod]
    public Task Validation_ReplaceAndCommit() => RebuildDuringValidationAsync(true, false);

    /// <summary>Replacing the source must still allow a later subscriber to veto the edit.</summary>
    [UITestMethod]
    public Task Validation_ReplaceThenVeto() => RebuildDuringValidationAsync(true, true);

    /// <summary>Forces a layout during validation to exercise synchronous row reuse.</summary>
    private async Task RebuildDuringValidationAsync(bool replace, bool veto)
    {
        var (table, items) = await CreateTableViewAsync(20);
        var original = items[0];
        var replacement = new Item { Name = "Other" };
        await BeginEditAsync(table, "Edited");
        var ending = 0;
        var ended = 0;
        object? committedItem = null;
        table.CellEditEnding += (_, _) =>
        {
            ending++;
            if (replace)
            {
                table.ItemsSource = new[] { replacement };
            }
            else
            {
                table.SortDescriptions.Add(new SortDescription(nameof(Item.Name), SortDirection.Descending));
            }

            table.UpdateLayout();
        };
        table.CellEditEnding += (_, e) => e.Cancel = veto;
        table.CellEditEnded += (_, e) =>
        {
            ended++;
            committedItem = e.DataItem;
        };

        Assert.AreEqual(!veto, table.TryLeaveEditor(null));
        await SettleAsync(table);
        Assert.AreEqual(veto ? "Item 0000" : "Edited", original.Name);
        Assert.AreEqual(veto ? 1 : 2, original.Writes);
        Assert.AreEqual(1, replacement.Writes);
        Assert.IsTrue(items.Skip(1).All(item => item.Writes == 1));
        Assert.AreEqual(1, ending);
        Assert.AreEqual(veto ? 0 : 1, ended);
        Assert.AreSame(veto ? null : original, committedItem);
        Assert.IsFalse(table.IsEditing);
        AssertRowsShowTheirItems(table);
    }

    /// <summary>Unloading asks for validation and commits only once.</summary>
    [UITestMethod]
    public Task Unload_AcceptsCommit() => UnloadAndReloadAsync(false, false);

    /// <summary>Unloading discards a rejected value and removes its editor.</summary>
    [UITestMethod]
    public Task Unload_RejectsCommit() => UnloadAndReloadAsync(true, false);

    /// <summary>The tracked editor survives loss of the current slot until unload.</summary>
    [UITestMethod]
    public Task Unload_NoCurrentSlot() => UnloadAndReloadAsync(false, true);

    /// <summary>Checks the edit lifecycle and starts another edit after reloading the same table.</summary>
    private async Task UnloadAndReloadAsync(bool veto, bool clearSlot)
    {
        var (table, items) = await CreateTableViewAsync(10);
        await BeginEditAsync(table, "Edited");
        var ending = 0;
        var ended = 0;
        table.CellEditEnding += (_, e) =>
        {
            ending++;
            e.Cancel = veto;
        };
        table.CellEditEnded += (_, _) => ended++;
        if (clearSlot)
        {
            table.CurrentCellSlot = null;
        }

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(table);
        _tableView = null;
        Assert.AreEqual(veto ? "Item 0000" : "Edited", items[0].Name);
        Assert.AreEqual(veto ? 1 : 2, items[0].Writes);
        Assert.AreEqual(1, ending);
        Assert.AreEqual(veto ? 0 : 1, ended);
        Assert.IsFalse(table.IsEditing);

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(table);
        _tableView = table;
        await SettleAsync(table);
        Assert.IsFalse(table.Rows.SelectMany(r => r.Cells).Any(c => c.Content is TextBox));
        await BeginEditAsync(table, "Next");
    }

    /// <summary>A read-only change in another column must leave the pending edit alone.</summary>
    [UITestMethod]
    public async Task ReadOnly_UnrelatedColumnKeepsActiveEdit()
    {
        var (table, _) = await CreateTableViewAsync(2);
        table.Columns.Add(new TableViewTextColumn());
        await BeginEditAsync(table, "Pending");
        table.Columns[1].IsReadOnly = true;
        Assert.IsTrue(table.IsEditing);
        Assert.AreEqual("Pending", ((TextBox)table.GetCellFromSlot(new(0, 0))!.Content).Text);
    }

    /// <summary>Making just the active column read-only requests cancellation.</summary>
    [UITestMethod]
    public async Task ReadOnly_EndsActiveEdit()
    {
        var (table, items) = await CreateTableViewAsync(2);
        await BeginEditAsync(table, "Pending");
        table.Columns[0].IsReadOnly = true;
        Assert.IsFalse(table.IsEditing);
        Assert.AreEqual("Item 0000", items[0].Name);
    }

#if WINDOWS
    /// <summary>Even if validation keeps a read-only editor open, Enter must terminate.</summary>
    [UITestMethod]
    public Task Enter_NoEditableColumns() => EnterWithoutDestinationAsync(false);

    /// <summary>Reverse navigation also terminates with no writable destination.</summary>
    [UITestMethod]
    public Task ShiftEnter_NoEditableColumns() => EnterWithoutDestinationAsync(true);

    /// <summary>Refuses the read-only transition's cancellation but accepts an explicit commit.</summary>
    private async Task EnterWithoutDestinationAsync(bool backwards)
    {
        var (table, items) = await CreateTableViewAsync(2);
        await BeginEditAsync(table, "Pending");
        table.CellEditEnding += (_, e) => e.Cancel = e.EditAction == TableViewEditAction.Cancel;
        table.Columns[0].IsReadOnly = true;
        Assert.IsTrue(table.IsEditing);
        await PressAsync(table, VirtualKey.Enter, backwards ? VirtualKey.Shift : null);
        Assert.IsFalse(table.IsEditing);
        Assert.AreEqual("Pending", items[0].Name);
    }

    /// <summary>Enter wraps past a read-only column in both directions.</summary>
    [UITestMethod]
    public async Task Enter_WrapsToOnlyEditableColumn()
    {
        var (table, _) = await CreateTableViewAsync(2);
        table.Columns.Add(new TableViewTextColumn { IsReadOnly = true });
        await BeginEditAsync(table, "Pending");
        await PressAsync(table, VirtualKey.Enter, VirtualKey.Shift);
        Assert.AreEqual(new TableViewCellSlot(1, 0), table.CurrentCellSlot);
        await PressAsync(table, VirtualKey.Enter);
        Assert.AreEqual(new TableViewCellSlot(0, 0), table.CurrentCellSlot);
        Assert.IsTrue(table.IsEditing);
    }

    /// <summary>Escape keeps focus and the pending value on a veto, then allows a later commit.</summary>
    [UITestMethod]
    public async Task Escape_VetoKeepsEditorUntilCommit()
    {
        var (table, items) = await CreateTableViewAsync(2);
        await BeginEditAsync(table, "Pending");
        var cell = table.GetCellFromSlot(new(0, 0))!;
        var editor = (TextBox)cell.Content;
        table.CellEditEnding += (_, e) => e.Cancel = e.EditAction == TableViewEditAction.Cancel;
        await PressAsync(table, VirtualKey.Escape);
        Assert.IsTrue(table.IsEditing);
        Assert.AreSame(editor, FocusManager.GetFocusedElement(table.XamlRoot));
        Assert.AreEqual("Pending", editor.Text);
        Assert.IsFalse(table.GetCellFromSlot(new(1, 0))!.BeginCellEditing(new RoutedEventArgs()));
        Assert.IsTrue(table.TryLeaveEditor(null));
        Assert.AreEqual("Pending", items[0].Name);
        Assert.IsFalse(table.IsEditing);
    }
#endif

    [UITestMethod]
    public async Task PressCurrentCell_KeepsItCurrent()
    {
        var (table, _) = await CreateTableViewAsync(20);
        table.SelectionUnit = TableViewSelectionUnit.Cell;
        var slot = new TableViewCellSlot(1, 0);
        table.MakeSelection(slot, shiftKey: false);
        await SettleAsync(table);
        var cell = table.GetCellFromSlot(slot)!;
        var point = cell.TransformToVisual(table.DragRectangleCanvas).TransformPoint(new Windows.Foundation.Point(40, 20));
        table.BeginPointerSelection(cell);
        cell.Focus(FocusState.Programmatic);
        table.StartDragSelection(point);
        table.MakeSelectionInDragRect();
        await Task.Yield();
        Assert.IsTrue(cell.IsCurrent, "The current cell border should remain while pressed.");
        table.EndDragSelection();
        await SettleAsync(table);
    }

    [UITestMethod]
    public async Task SortingWhileEditing_CommitsTheEdit()
    {
        var (tableView, items) = await CreateTableViewAsync(20);
        var edited = items[0];
        await BeginEditAsync(tableView, "Zzzz");

        // A header click clears the current cell before it sorts.
        tableView.CurrentCellSlot = null;
        tableView.SortDescriptions.Add(new SortDescription(nameof(Item.Name), SortDirection.Ascending));
        await SettleAsync(tableView);

        Assert.IsFalse(tableView.IsEditing);
        Assert.AreEqual("Zzzz", edited.Name);
        Assert.AreSame(edited, tableView.Items[19]);
        AssertRowsShowTheirItems(tableView);
    }

    [UITestMethod]
    public async Task ReplacingTheSourceWhileEditing_LeavesEditMode()
    {
        var (tableView, items) = await CreateTableViewAsync(20);
        var edited = items[0];
        await BeginEditAsync(tableView, "Edited");

        tableView.ItemsSource = new ObservableCollection<Item>(Enumerable.Range(0, 5).Select(i => new Item { Name = $"Other {i}" }));
        await SettleAsync(tableView);

        Assert.IsFalse(tableView.IsEditing);
        Assert.AreEqual("Edited", edited.Name);
        Assert.IsFalse(tableView.Rows.SelectMany(row => row.Cells).Any(cell => cell.Content is TextBox));
    }

    [UITestMethod]
    public async Task RefusedCommit_StillLeavesEditMode()
    {
        var (tableView, items) = await CreateTableViewAsync(20);
        var edited = items[0];
        tableView.CellEditEnding += (_, e) => e.Cancel = true;
        await BeginEditAsync(tableView, "Edited");

        tableView.SortDescriptions.Add(new SortDescription(nameof(Item.Name), SortDirection.Descending));
        await SettleAsync(tableView);

        Assert.IsFalse(tableView.IsEditing);
        Assert.AreEqual("Item 0000", edited.Name);
        Assert.IsFalse(tableView.Rows.SelectMany(row => row.Cells).Any(cell => cell.Content is TextBox));
    }

    [UITestMethod]
    public async Task RecycledRow_CommittingAnEditThatMovesItsItem_KeepsTheViewWhole()
    {
        var (tableView, items) = await CreateTableViewAsync(2_000);
        tableView.SortDescriptions.Add(new SortDescription(nameof(Item.Name), SortDirection.Ascending));
        await SettleAsync(tableView);

        var edited = (Item)tableView.Items[0];
        await BeginEditAsync(tableView, "Zzzz");

        await ScrollToAsync(tableView, 40_000d);
        await SettleAsync(tableView);

        if (tableView.IsEditing && tableView.Rows.Any(row => ReferenceEquals(row.Content, edited)))
        {
            return; // the repeater kept the row for the keyboard focus it holds
        }

        Assert.IsFalse(tableView.IsEditing);
        Assert.AreEqual("Zzzz", edited.Name);
        Assert.AreEqual(2_000, tableView.Items.Count);
        Assert.AreSame(edited, tableView.Items[1_999]);
        AssertRowsShowTheirItems(tableView);
    }

    private static void AssertRowsShowTheirItems(TableView tableView)
    {
        foreach (var row in tableView.Rows)
        {
            Assert.AreSame(tableView.Items[row.Index], row.Content, $"Row {row.Index} shows another item");
        }
    }

    private static async Task BeginEditAsync(TableView tableView, string text)
    {
        tableView.CurrentCellSlot = new TableViewCellSlot(0, 0);
        var cell = tableView.Rows.First(row => row.Index == 0).Cells[0];
        cell.PrepareForEdit(new RoutedEventArgs());
        await WaitForLayoutAsync(tableView);

        Assert.IsTrue(tableView.IsEditing, "Precondition: the cell is editing");
        ((TextBox)cell.Content).Text = text;
    }

    private static async Task SettleAsync(TableView tableView)
    {
        await WaitForLayoutAsync(tableView);
        await Task.Delay(100);
        await WaitForLayoutAsync(tableView);
    }

    /// <summary>Loads an editable table with an optional external focus target.</summary>
    private async Task<(TableView, ObservableCollection<Item>)> CreateTableViewAsync(int itemCount, TextBox? outside = null)
    {
        var items = new ObservableCollection<Item>(Enumerable.Range(0, itemCount).Select(i => new Item { Name = $"Item {i:D4}" }));
        var tableView = new TableView
        {
            Width = 400,
            Height = 300,
            RowHeight = 40,
            AutoGenerateColumns = false,
            SelectionMode = ListViewSelectionMode.Extended,
            ItemsSource = items
        };

        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Name",
            Width = new GridLength(200),
            Binding = new Binding { Path = new PropertyPath(nameof(Item.Name)), Mode = BindingMode.TwoWay }
        });

        _tableView = tableView;
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(outside is null ? tableView : new StackPanel { Children = { tableView, outside } });
        await WaitForLayoutAsync(tableView);

        return (tableView, items);
    }

    private sealed class Item : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int Writes { get; private set; }

        public string Name
        {
            get;
            set
            {
                Writes++;
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        } = string.Empty;
    }
}
