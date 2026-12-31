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

    [UITestMethod]
    public async Task ArrowKeys_StopOnGroupHeaders()
    {
        var (tableView, _, _) = await CreateGroupedTableViewAsync();
        tableView.MakeSelection(new TableViewCellSlot(1, 1), shiftKey: false);
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 1));

        await PressAsync(tableView, VirtualKey.Down);
        Assert.AreEqual("B", FocusedGroup(tableView), $"Down: focus is on {DescribeFocus(tableView)}");
        Assert.IsNull(tableView.CurrentCellSlot);
        var header = (TableViewGroupHeaderRow)GetFocus(tableView)!;
        Assert.IsNotNull(GetFocusBorder(header)?.BorderBrush, "a focused header shows its border");
        Assert.AreEqual(1, tableView.SelectedCells.Count, "moving onto a header keeps the selection");

        await PressAsync(tableView, VirtualKey.Down);
        Assert.AreEqual(new TableViewCellSlot(2, 1), tableView.CurrentCellSlot);
        Assert.AreSame(tableView.GetCellFromSlot(new TableViewCellSlot(2, 1)), GetFocus(tableView), $"Down: focus is on {DescribeFocus(tableView)}");
        Assert.IsNull(GetFocusBorder(header)?.BorderBrush, "the header's border goes with the focus");

        await PressAsync(tableView, VirtualKey.Up);
        Assert.AreEqual("B", FocusedGroup(tableView), $"Up: focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Up);
        Assert.AreEqual(new TableViewCellSlot(1, 1), tableView.CurrentCellSlot);

        await PressAsync(tableView, VirtualKey.Up);
        await PressAsync(tableView, VirtualKey.Up);
        Assert.AreEqual("A", FocusedGroup(tableView), $"Up from the first row: focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task ShiftArrowKeys_StepOverGroupHeaders()
    {
        var (tableView, _, _) = await CreateGroupedTableViewAsync();
        tableView.MakeSelection(new TableViewCellSlot(1, 0), shiftKey: false);
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        await PressAsync(tableView, VirtualKey.Down, VirtualKey.Shift);

        Assert.AreEqual(new TableViewCellSlot(2, 0), tableView.CurrentCellSlot);
        Assert.AreEqual(2, tableView.SelectedCells.Count);
    }

    [UITestMethod]
    public async Task SpaceAndArrows_OnAGroupHeader_CloseAndOpenTheGroup()
    {
        var (tableView, _, _) = await CreateGroupedTableViewAsync();
        await FocusCellAsync(tableView, new TableViewCellSlot(2, 0));
        await PressAsync(tableView, VirtualKey.Up);
        Assert.AreEqual("B", FocusedGroup(tableView), $"focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Space);
        Assert.AreEqual(4, tableView.Items.Count, "Space should close the group");
        Assert.AreEqual("B", FocusedGroup(tableView), $"Space: focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Space);
        Assert.AreEqual(6, tableView.Items.Count, "Space should open the group");
        Assert.AreEqual("B", FocusedGroup(tableView), $"Space: focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Left);
        Assert.AreEqual(4, tableView.Items.Count, "Left should close the group");
        Assert.AreEqual("B", FocusedGroup(tableView), $"Left: focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Down);
        Assert.AreEqual("C", FocusedGroup(tableView), $"Down from a closed group: focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Up);
        await PressAsync(tableView, VirtualKey.Right);
        Assert.AreEqual(6, tableView.Items.Count, "Right should open the group");
        Assert.AreEqual("B", FocusedGroup(tableView), $"Right: focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Down);
        Assert.AreEqual(new TableViewCellSlot(2, 0), tableView.CurrentCellSlot);
    }

    [UITestMethod]
    public async Task ArrowKeys_WithEveryGroupClosed_MoveFromHeaderToHeader()
    {
        var (tableView, before, _) = await CreateGroupedTableViewAsync(tableView => tableView.DefaultGroupState = TableViewGroupState.Collapsed);
        RequireFocus(before.Focus(FocusState.Programmatic));

        await PressAsync(tableView, VirtualKey.Tab);
        Assert.AreEqual("A", FocusedGroup(tableView), $"Tab: focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Down);
        await PressAsync(tableView, VirtualKey.Down);
        Assert.AreEqual("C", FocusedGroup(tableView), $"Down: focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Up);
        Assert.AreEqual("B", FocusedGroup(tableView), $"Up: focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task Tab_OnAGroupHeader_LeavesTheTable()
    {
        var (tableView, before, after) = await CreateGroupedTableViewAsync();
        await FocusCellAsync(tableView, new TableViewCellSlot(0, 0));
        await PressAsync(tableView, VirtualKey.Up);
        Assert.AreEqual("A", FocusedGroup(tableView), $"focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Tab);
        Assert.AreSame(after, GetFocus(tableView), $"Tab: focus is on {DescribeFocus(tableView)}");

        RequireFocus(tableView.GroupHeaderRows.First(x => Equals(x.GroupInfo!.Key, "A")).Focus(FocusState.Programmatic));

        await PressAsync(tableView, VirtualKey.Tab, VirtualKey.Shift);
        Assert.AreSame(before, GetFocus(tableView), $"Shift+Tab: focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task ClickingTheExpandButton_KeepsFocusOnTheGroupHeader()
    {
        var (tableView, _, _) = await CreateGroupedTableViewAsync();
        var header = tableView.GroupHeaderRows.First(x => Equals(x.GroupInfo!.Key, "B"));
        var button = header.FindDescendants().OfType<Button>().First(x => x.Name is "ExpandCollapseButton");

        new Microsoft.UI.Xaml.Automation.Peers.ButtonAutomationPeer(button).Invoke();
        await SettleAsync(tableView);

        Assert.AreEqual(4, tableView.Items.Count);
        Assert.AreEqual("B", FocusedGroup(tableView), $"focus is on {DescribeFocus(tableView)}");
    }

    [UITestMethod]
    public async Task ArrowKeys_InAReadOnlyRowSelectionTable_ShowTheFocusedRowsBorder()
    {
        var (tableView, _, _) = await CreateTableViewBetweenButtonsAsync(tableView =>
        {
            tableView.IsReadOnly = true;
            tableView.SelectionUnit = TableViewSelectionUnit.Row;
        });

        tableView.MakeSelection(new TableViewCellSlot(0, 0), shiftKey: false);
        await SettleAsync(tableView);
        RequireFocus(tableView.GetCellFromSlot(new TableViewCellSlot(0, 0))!.Focus(FocusState.Programmatic));

        await PressAsync(tableView, VirtualKey.Down);
        Assert.AreEqual(1, tableView.SelectedIndex);
        Assert.IsTrue(HasFocusBorder(tableView, 1), $"Down: focus is on {DescribeFocus(tableView)}");

        await PressAsync(tableView, VirtualKey.Down);
        Assert.IsFalse(HasFocusBorder(tableView, 1));
        Assert.IsTrue(HasFocusBorder(tableView, 2), $"Down: focus is on {DescribeFocus(tableView)}");
    }

    private static bool HasFocusBorder(TableView tableView, int row)
    {
        return GetFocusBorder(tableView.Rows.First(x => x.Index == row)) is { Visibility: Visibility.Visible };
    }

    private static Border? GetFocusBorder(DependencyObject owner)
    {
        return owner.FindDescendants().OfType<Border>().FirstOrDefault(x => x.Name is "FocusBorder");
    }

    private static object? FocusedGroup(TableView tableView)
    {
        return (GetFocus(tableView) as TableViewGroupHeaderRow)?.GroupInfo?.Key;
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
            TableViewGroupHeaderRow header => $"group header {header.GroupInfo?.Key}",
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

    /// <summary>Posts a key press with optional modifiers to the test window and waits for layout to settle.</summary>
    internal static async Task PressAsync(TableView tableView, VirtualKey key, VirtualKey? modifier = null, VirtualKey? secondModifier = null)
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

    /// <summary>
    /// Groups A, B and C of two rows each: [A, 0, 1, B, 2, 3, C, 4, 5].
    /// </summary>
    private Task<(TableView TableView, Button Before, Button After)> CreateGroupedTableViewAsync(Action<TableView>? configure = null)
    {
        return CreateTableViewBetweenButtonsAsync(tableView =>
        {
            tableView.Height = 450;
            tableView.SelectionUnit = TableViewSelectionUnit.Cell;
            tableView.DefaultGroupState = TableViewGroupState.Expanded;
            tableView.ItemsSource = new ObservableCollection<HostItem>(
                Enumerable.Range(0, 6).Select(i => new HostItem { Id = i, Name = $"Item {i}", Category = ((char)('A' + (i / 2))).ToString() }));
            configure?.Invoke(tableView);
            tableView.GroupDescriptions.Add(new GroupDescription(nameof(HostItem.Category)));
        });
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
