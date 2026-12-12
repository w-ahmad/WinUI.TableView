#if WINDOWS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Windows.System;
using WinUI.TableView.Extensions;
using static WinUI.TableView.Tests.TableViewRowHostTestHelpers;

namespace WinUI.TableView.Tests;

/// <summary>
/// Keys reach the table from inside its rows, after a control in a cell had its chance at them and before
/// the scroll viewer around the rows. Key messages are posted to the test window, so they are routed as real input.
/// </summary>
[TestClass]
public class TableViewKeyboardRoutingTests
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

    [UITestMethod]
    public async Task ArrowKeys_MoveTheCurrentCell()
    {
        var tableView = await CreateTableViewAsync();
        await FocusCellAsync(tableView, new TableViewCellSlot(2, 0));

        await PressAsync(tableView, VirtualKey.Down);
        Assert.AreEqual(new TableViewCellSlot(3, 0), tableView.CurrentCellSlot);

        await PressAsync(tableView, VirtualKey.Right);
        Assert.AreEqual(new TableViewCellSlot(3, 1), tableView.CurrentCellSlot);
    }

    [UITestMethod]
    public async Task PageDownAndEnd_MoveTheCurrentCell()
    {
        var tableView = await CreateTableViewAsync();
        await FocusCellAsync(tableView, new TableViewCellSlot(2, 0));

        await PressAsync(tableView, VirtualKey.PageDown);
        Assert.IsTrue(tableView.CurrentCellSlot?.Row > 5, $"Page Down left the current cell on row {tableView.CurrentCellSlot?.Row}");

        var row = tableView.CurrentCellSlot!.Value.Row;
        await PressAsync(tableView, VirtualKey.End);
        Assert.AreEqual(new TableViewCellSlot(row, 2), tableView.CurrentCellSlot);
    }

    [UITestMethod]
    public async Task EndAndEscape_WhileEditing_KeepTheCurrentCellAndCancelTheEdit()
    {
        var (tableView, _, _) = await CreateTableViewBetweenButtonsAsync();
        var slot = new TableViewCellSlot(1, 0);
        await FocusCellAsync(tableView, slot);
        var cell = tableView.GetCellFromSlot(slot)!;
        Assert.IsTrue(cell.BeginCellEditing(new RoutedEventArgs()));
        await SettleAsync(tableView);
        ((TextBox)cell.Content).Text = "Edited";
        RequireFocus(cell.Focus(FocusState.Programmatic));
        await SettleAsync(tableView);

        await PressAsync(tableView, VirtualKey.End);

        Assert.AreEqual(slot, tableView.CurrentCellSlot);
        Assert.IsTrue(tableView.IsEditing);

        // Escape cancels the cell that is editing, not whichever cell is current.
        tableView.CurrentCellSlot = new TableViewCellSlot(2, 1);
        await SettleAsync(tableView);
        RequireFocus(tableView.GetCellFromSlot(new TableViewCellSlot(2, 1))!.Focus(FocusState.Programmatic));
        await PressAsync(tableView, VirtualKey.Escape);

        Assert.IsFalse(tableView.IsEditing);
        Assert.IsNotInstanceOfType<TextBox>(cell.Content);
        Assert.AreEqual("Item 1", ((HostItem)tableView.Items[1]).Name);
    }

    [UITestMethod]
    public async Task EnterAndShiftEnter_WhileEditingWithOneEditableColumn_EditTheNextCellInIt()
    {
        var (tableView, _, _) = await CreateTableViewBetweenButtonsAsync(table => table.Columns[1].IsReadOnly = true);
        await BeginEditAtAsync(tableView, new TableViewCellSlot(2, 0));

        await PressAsync(tableView, VirtualKey.Enter);

        Assert.AreEqual(new TableViewCellSlot(0, 0), tableView.CurrentCellSlot, "Enter on the last row wraps to the first");
        Assert.IsTrue(tableView.IsEditing);

        await PressAsync(tableView, VirtualKey.Enter, VirtualKey.Shift);

        Assert.AreEqual(new TableViewCellSlot(2, 0), tableView.CurrentCellSlot, "Shift+Enter on the first row wraps to the last");
        Assert.IsTrue(tableView.IsEditing);
    }

    [UITestMethod]
    public Task Enter_WhileEditingWithNoEditableColumn_CommitsAndMovesDown()
    {
        return AssertEnterWithNoEditableColumnAsync(VirtualKey.Enter, null, new TableViewCellSlot(2, 0));
    }

    [UITestMethod]
    public Task ShiftEnter_WhileEditingWithNoEditableColumn_CommitsAndMovesUp()
    {
        return AssertEnterWithNoEditableColumnAsync(VirtualKey.Enter, VirtualKey.Shift, new TableViewCellSlot(0, 0));
    }

    private async Task AssertEnterWithNoEditableColumnAsync(VirtualKey key, VirtualKey? modifier, TableViewCellSlot expected)
    {
        var (tableView, _, _) = await CreateTableViewBetweenButtonsAsync(table => table.Columns[1].IsReadOnly = true);
        await BeginEditAtAsync(tableView, new TableViewCellSlot(1, 0));
        tableView.CellEditEnding += (_, e) => e.Cancel = e.EditAction is TableViewEditAction.Cancel;
        tableView.Columns[0].IsReadOnly = true;
        Assert.IsTrue(tableView.IsEditing, "Precondition: the handler refused to cancel the edit");

        await PressAsync(tableView, key, modifier);

        Assert.IsFalse(tableView.IsEditing);
        Assert.AreEqual(expected, tableView.CurrentCellSlot);
        Assert.AreEqual("Edited", ((HostItem)tableView.Items[1]).Name);
    }

    private static async Task BeginEditAtAsync(TableView tableView, TableViewCellSlot slot)
    {
        await FocusCellAsync(tableView, slot);
        var cell = tableView.GetCellFromSlot(slot)!;
        Assert.IsTrue(cell.BeginCellEditing(new RoutedEventArgs()));
        await SettleAsync(tableView);
        var textBox = (TextBox)cell.Content;
        textBox.Text = "Edited";
        RequireFocus(textBox.Focus(FocusState.Programmatic));
        await SettleAsync(tableView);
    }

    [UITestMethod]
    public async Task ArrowKeys_InAControlInsideACell_StayWithTheControl()
    {
        var tableView = await CreateTableViewAsync();
        tableView.CurrentCellSlot = new TableViewCellSlot(1, 0);
        await SettleAsync(tableView);

        var textBox = tableView.Rows.First(row => row.Index == 1).FindDescendants().OfType<TextBox>().First();
        RequireFocus(textBox.Focus(FocusState.Programmatic));
        textBox.SelectionStart = 3;

        await PressAsync(tableView, VirtualKey.Left);

        Assert.AreEqual(2, textBox.SelectionStart, "the text box should have moved its caret");
        Assert.AreSame(textBox, Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(tableView.XamlRoot));
        Assert.AreEqual(new TableViewCellSlot(1, 0), tableView.CurrentCellSlot);
    }

    [UITestMethod]
    public async Task Tab_OnAMiddleCell_MovesToTheNextCell()
    {
        var (tableView, _, _) = await CreateTableViewBetweenButtonsAsync();
        await FocusCellAsync(tableView, new TableViewCellSlot(0, 0));

        await PressAsync(tableView, VirtualKey.Tab);

        Assert.AreEqual(new TableViewCellSlot(0, 1), tableView.CurrentCellSlot);
        Assert.IsTrue(IsFocusWithin(tableView), $"focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task Tab_OnTheLastCell_LeavesTheTable()
    {
        var (tableView, _, after) = await CreateTableViewBetweenButtonsAsync();
        await FocusCellAsync(tableView, new TableViewCellSlot(2, 1));

        await PressAsync(tableView, VirtualKey.Tab);

        Assert.AreSame(after, GetFocus(tableView), $"focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task ShiftTab_OnTheFirstCell_LeavesTheTable()
    {
        var (tableView, before, _) = await CreateTableViewBetweenButtonsAsync();
        await FocusCellAsync(tableView, new TableViewCellSlot(0, 0));

        await PressAsync(tableView, VirtualKey.Tab, VirtualKey.Shift);

        Assert.AreSame(before, GetFocus(tableView), $"focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task CtrlTab_OnAMiddleCell_LeavesTheTable()
    {
        var (tableView, _, _) = await CreateTableViewBetweenButtonsAsync();
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        await PressAsync(tableView, VirtualKey.Tab, VirtualKey.Control);

        Assert.IsFalse(IsFocusWithin(tableView), $"focus is on {DescribeFocus(tableView)}");
        Assert.AreEqual(new TableViewCellSlot(1, 0), tableView.CurrentCellSlot);
    }

    [UITestMethod]
    public async Task Tab_InAReadOnlyRowSelectionTable_LeavesTheTable()
    {
        var (tableView, before, after) = await CreateTableViewBetweenButtonsAsync(tableView =>
        {
            tableView.IsReadOnly = true;
            tableView.SelectionMode = ListViewSelectionMode.Single;
            tableView.SelectionUnit = TableViewSelectionUnit.Row;
        });

        tableView.SelectedIndex = 1;
        await SettleAsync(tableView);
        RequireFocus(tableView.GetCellFromSlot(new TableViewCellSlot(1, 0))!.Focus(FocusState.Programmatic));

        await PressAsync(tableView, VirtualKey.Tab);
        Assert.AreSame(after, GetFocus(tableView), $"focus is on {DescribeFocus(tableView)}");
        Assert.AreEqual(1, tableView.SelectedIndex);

        RequireFocus(tableView.GetCellFromSlot(new TableViewCellSlot(1, 0))!.Focus(FocusState.Programmatic));

        await PressAsync(tableView, VirtualKey.Tab, VirtualKey.Shift);
        Assert.AreSame(before, GetFocus(tableView), $"focus is on {DescribeFocus(tableView)}");
        Assert.AreEqual(1, tableView.SelectedIndex);
    }

    [UITestMethod]
    public async Task Tab_InAnEditableRowSelectionTable_LeavesTheTable()
    {
        var (tableView, _, after) = await CreateTableViewBetweenButtonsAsync(tableView => tableView.SelectionUnit = TableViewSelectionUnit.Row);
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        await PressAsync(tableView, VirtualKey.Tab);

        Assert.AreSame(after, GetFocus(tableView), $"focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task Tab_InAReadOnlyCellSelectionTable_LeavesTheTable()
    {
        var (tableView, before, after) = await CreateTableViewBetweenButtonsAsync(tableView =>
        {
            tableView.IsReadOnly = true;
            tableView.SelectionUnit = TableViewSelectionUnit.Cell;
        });
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        await PressAsync(tableView, VirtualKey.Tab);
        Assert.AreSame(after, GetFocus(tableView), $"Tab: focus is on {DescribeFocus(tableView)}");

        RequireFocus(tableView.GetCellFromSlot(new TableViewCellSlot(1, 0))!.Focus(FocusState.Programmatic));

        await PressAsync(tableView, VirtualKey.Tab, VirtualKey.Shift);
        Assert.AreSame(before, GetFocus(tableView), $"Shift+Tab: focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task Tab_FromAControlOutsideTheCurrentCell_LeavesTheTable()
    {
        var (tableView, _, after) = await CreateTableViewBetweenButtonsAsync(tableView => tableView.Columns.Add(TableViewTabNavigationTests.CreateTemplateColumn()));
        tableView.CurrentCellSlot = new TableViewCellSlot(0, 0);
        await SettleAsync(tableView);

        var textBox = tableView.Rows.First(row => row.Index == 2).FindDescendants().OfType<TextBox>().First();
        RequireFocus(textBox.Focus(FocusState.Programmatic));

        await PressAsync(tableView, VirtualKey.Tab);

        Assert.AreSame(after, GetFocus(tableView), $"focus is on {DescribeFocus(tableView)}");
        Assert.AreEqual(new TableViewCellSlot(0, 0), tableView.CurrentCellSlot);
    }

    [UITestMethod]
    public async Task Enter_MovesDownTheColumnAndWrapsToTheNextColumn()
    {
        var (tableView, _, _) = await CreateTableViewBetweenButtonsAsync();
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        await PressAsync(tableView, VirtualKey.Enter);
        Assert.AreEqual(new TableViewCellSlot(2, 0), tableView.CurrentCellSlot);

        await PressAsync(tableView, VirtualKey.Enter);
        Assert.AreEqual(new TableViewCellSlot(0, 1), tableView.CurrentCellSlot);

        await PressAsync(tableView, VirtualKey.Enter, VirtualKey.Shift);
        Assert.AreEqual(new TableViewCellSlot(2, 0), tableView.CurrentCellSlot);
        Assert.IsTrue(IsFocusWithin(tableView), $"focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task Tab_WhileEditingBeforeATemplateColumnWithoutAnEditor_CommitsAndLeavesTheTable()
    {
        var (tableView, _, after) = await CreateTableViewBetweenButtonsAsync(tableView => tableView.Columns.Add(TableViewTabNavigationTests.CreateTemplateColumn()));
        await FocusCellAsync(tableView, new TableViewCellSlot(2, 1));
        await PressAsync(tableView, VirtualKey.F2);
        Assert.IsTrue(tableView.IsEditing);

        await PressAsync(tableView, VirtualKey.Tab);

        Assert.IsFalse(tableView.IsEditing);
        Assert.AreSame(after, GetFocus(tableView), $"focus is on {DescribeFocus(tableView)}");
        Assert.AreEqual(new TableViewCellSlot(2, 1), tableView.CurrentCellSlot);
    }

    [UITestMethod]
    public async Task Tab_WhileEditing_MovesTheEditToTheNextCell()
    {
        var (tableView, _, _) = await CreateTableViewBetweenButtonsAsync();
        await FocusCellAsync(tableView, new TableViewCellSlot(0, 0));
        await PressAsync(tableView, VirtualKey.F2);
        Assert.IsTrue(tableView.IsEditing);

        await PressAsync(tableView, VirtualKey.Tab);

        Assert.IsTrue(tableView.IsEditing);
        Assert.AreEqual(new TableViewCellSlot(0, 1), tableView.CurrentCellSlot);
        Assert.IsInstanceOfType<TextBox>(GetFocus(tableView), $"focus is on {DescribeFocus(tableView)}");
        Assert.IsTrue(IsFocusWithin(tableView));
    }

    [UITestMethod]
    public async Task Tab_WhileEditingTheLastCell_CommitsAndLeavesTheTable()
    {
        var (tableView, _, after) = await CreateTableViewBetweenButtonsAsync();
        var ended = new List<TableViewEditAction>();
        tableView.CellEditEnded += (_, e) => ended.Add(e.EditAction);
        await FocusCellAsync(tableView, new TableViewCellSlot(2, 1));
        await PressAsync(tableView, VirtualKey.F2);
        Assert.IsTrue(tableView.IsEditing);

        await PressAsync(tableView, VirtualKey.Tab);

        Assert.IsFalse(tableView.IsEditing);
        CollectionAssert.AreEqual(new[] { TableViewEditAction.Commit }, ended);
        Assert.AreSame(after, GetFocus(tableView), $"focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task Tab_WhenTheLastCellRefusesToEndItsEdit_StaysInTheCell()
    {
        var (tableView, _, _) = await CreateTableViewBetweenButtonsAsync();
        tableView.CellEditEnding += (_, e) => e.Cancel = true;
        await FocusCellAsync(tableView, new TableViewCellSlot(2, 1));
        await PressAsync(tableView, VirtualKey.F2);

        await PressAsync(tableView, VirtualKey.Tab);

        Assert.IsTrue(tableView.IsEditing);
        Assert.IsTrue(IsFocusWithin(tableView), $"focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task FocusMovedOutByTheApp_IsNotTakenBack()
    {
        var (tableView, _, after) = await CreateTableViewBetweenButtonsAsync();
        tableView.AddHandler(UIElement.KeyDownEvent, new Microsoft.UI.Xaml.Input.KeyEventHandler((_, e) =>
        {
            if (e.Key is VirtualKey.Down)
            {
                after.Focus(FocusState.Programmatic);
            }
        }), true);
        await FocusCellAsync(tableView, new TableViewCellSlot(0, 0));

        await PressAsync(tableView, VirtualKey.Down);

        Assert.AreEqual(new TableViewCellSlot(1, 0), tableView.CurrentCellSlot);
        Assert.AreSame(after, GetFocus(tableView), $"focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task Tab_FromOutside_EntersTheTableAndLeavesItAgain()
    {
        var (tableView, before, after) = await CreateTableViewBetweenButtonsAsync();
        RequireFocus(before.Focus(FocusState.Programmatic));

        await PressAsync(tableView, VirtualKey.Tab);
        Assert.IsTrue(IsFocusWithin(tableView), $"focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Tab);
        Assert.AreSame(after, GetFocus(tableView), $"focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task Tab_WithCycleTabNavigation_WrapsAroundTheTable()
    {
        var (tableView, before, after) = await CreateTableViewBetweenButtonsAsync(tableView => tableView.TabNavigation = Microsoft.UI.Xaml.Input.KeyboardNavigationMode.Cycle);
        await FocusCellAsync(tableView, new TableViewCellSlot(2, 1));

        await PressAsync(tableView, VirtualKey.Tab);
        Assert.AreEqual(new TableViewCellSlot(0, 0), tableView.CurrentCellSlot);
        Assert.AreSame(tableView.GetCellFromSlot(new TableViewCellSlot(0, 0)), GetFocus(tableView), $"Tab: focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Tab, VirtualKey.Shift);
        Assert.AreEqual(new TableViewCellSlot(2, 1), tableView.CurrentCellSlot);
        Assert.AreSame(tableView.GetCellFromSlot(new TableViewCellSlot(2, 1)), GetFocus(tableView), $"Shift+Tab: focus is on {DescribeFocus(tableView)}");

        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        await PressAsync(tableView, VirtualKey.Tab, VirtualKey.Control);
        Assert.AreSame(after, GetFocus(tableView), $"Ctrl+Tab: focus is on {DescribeFocus(tableView)}");
        Assert.AreEqual(Microsoft.UI.Xaml.Input.KeyboardNavigationMode.Cycle, tableView.TabNavigation);

        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        await PressAsync(tableView, VirtualKey.Tab, VirtualKey.Control, VirtualKey.Shift);
        Assert.AreSame(before, GetFocus(tableView), $"Ctrl+Shift+Tab: focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task Tab_WithLocalTabNavigation_LeavesTheTable()
    {
        var (tableView, before, after) = await CreateTableViewBetweenButtonsAsync(tableView => tableView.TabNavigation = Microsoft.UI.Xaml.Input.KeyboardNavigationMode.Local);
        await FocusCellAsync(tableView, new TableViewCellSlot(2, 1));

        await PressAsync(tableView, VirtualKey.Tab);
        Assert.AreSame(after, GetFocus(tableView), $"Tab: focus is on {DescribeFocus(tableView)}");

        await FocusCellAsync(tableView, new TableViewCellSlot(0, 0));

        await PressAsync(tableView, VirtualKey.Tab, VirtualKey.Shift);
        Assert.AreSame(before, GetFocus(tableView), $"Shift+Tab: focus is on {DescribeFocus(tableView)}");

        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        await PressAsync(tableView, VirtualKey.Tab, VirtualKey.Control);
        Assert.AreSame(after, GetFocus(tableView), $"Ctrl+Tab: focus is on {DescribeFocus(tableView)}");
    }

    private static object? GetFocus(TableView tableView)
    {
        return Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(tableView.XamlRoot);
    }

    private static bool IsFocusWithin(TableView tableView)
    {
        return GetFocus(tableView) is DependencyObject focused
            && (ReferenceEquals(focused, tableView) || focused.FindAscendants().Contains(tableView));
    }

    private static string DescribeFocus(TableView tableView)
    {
        return GetFocus(tableView) switch
        {
            TableViewCell cell => $"cell {cell.Slot}",
            Button button => $"button {button.Content}",
            null => "nothing",
            var element => element.GetType().Name
        };
    }

    private static async Task FocusCellAsync(TableView tableView, TableViewCellSlot slot)
    {
        tableView.CurrentCellSlot = slot;
        await SettleAsync(tableView);
        RequireFocus(tableView.GetCellFromSlot(slot)!.Focus(FocusState.Programmatic));
    }

    private static void RequireFocus(bool focused)
    {
        if (!focused)
        {
            Assert.Inconclusive("The test window cannot take keyboard focus here.");
        }
    }

    private static async Task PressAsync(TableView tableView, VirtualKey key, VirtualKey? modifier = null, VirtualKey? secondModifier = null)
    {
        var input = FindInputWindow();
        var scanCode = MapVirtualKey((uint)key, 0);
        var flags = (long)(scanCode << 16) | (1L << 24);

        // A modifier held on the real keyboard would otherwise leak into the press.
        SetKeyDown(VirtualKey.Shift, modifier is VirtualKey.Shift || secondModifier is VirtualKey.Shift);
        SetKeyDown(VirtualKey.Control, modifier is VirtualKey.Control || secondModifier is VirtualKey.Control);

        try
        {
            PostMessage(input, 0x0100, (IntPtr)(int)key, (IntPtr)(1L | flags));
            await Task.Delay(60);
            PostMessage(input, 0x0101, (IntPtr)(int)key, (IntPtr)(0xC0000001L | flags));
            await SettleAsync(tableView);
        }
        finally
        {
            SetKeyDown(VirtualKey.Shift, false);
            SetKeyDown(VirtualKey.Control, false);
        }
    }

    // Posted keys do not change the thread's key state, which is where the modifiers are read from.
    private static void SetKeyDown(VirtualKey key, bool down)
    {
        var state = new byte[256];
        GetKeyboardState(state);
        state[(int)key] = (byte)(down ? 0x80 : 0);
        SetKeyboardState(state);
    }

    private static IntPtr FindInputWindow()
    {
        var window = WinRT.Interop.WindowNative.GetWindowHandle(UnitTestApp.Current.MainWindow);
        var children = new List<IntPtr>();

        EnumChildWindows(window, (child, _) =>
        {
            var name = new StringBuilder(256);
            GetClassName(child, name, name.Capacity);

            if (name.ToString().Contains("InputSite"))
            {
                children.Add(child);
            }

            return true;
        }, IntPtr.Zero);

        if (children.Count is 0)
        {
            Assert.Inconclusive("The test window has no input site to post keys to.");
        }

        return children[^1];
    }

    private static async Task SettleAsync(TableView tableView)
    {
        await Task.Delay(120);
        await WaitForLayoutAsync(tableView);
    }

    private async Task<TableView> CreateTableViewAsync()
    {
        var tableView = new TableView
        {
            Width = 600,
            Height = 400,
            RowHeight = 40,
            AutoGenerateColumns = false,
            SelectionMode = ListViewSelectionMode.Extended,
            ItemsSource = new ObservableCollection<HostItem>(Enumerable.Range(0, 500).Select(i => new HostItem { Id = i, Name = $"Item {i}" }))
        };

        foreach (var property in new[] { nameof(HostItem.Name), nameof(HostItem.Category) })
        {
            tableView.Columns.Add(new TableViewTextColumn
            {
                Header = property,
                Width = new GridLength(150),
                Binding = new Binding { Path = new PropertyPath(property) }
            });
        }

        tableView.Columns.Add(new TableViewTemplateColumn
        {
            Header = "Box",
            Width = new GridLength(150),
            CellTemplate = (DataTemplate)XamlReader.Load(
                "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><TextBox Text='abcdef' /></DataTemplate>")
        });

        _tableView = tableView;
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await WaitForLayoutAsync(tableView);

        return tableView;
    }

    private async Task<(TableView TableView, Button Before, Button After)> CreateTableViewBetweenButtonsAsync(Action<TableView>? configure = null)
    {
        var result = await TableViewTabNavigationTests.CreateBetweenButtonsAsync(configure);
        _tableView = result.TableView;

        return result;
    }

    private delegate bool EnumWindowsCallback(IntPtr window, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern bool GetKeyboardState(byte[] state);

    [DllImport("user32.dll")]
    private static extern bool SetKeyboardState(byte[] state);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsCallback callback, IntPtr parameter);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint code, uint mapType);
}
#endif
