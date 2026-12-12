using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Linq;
using System.Threading.Tasks;
using WinUI.TableView.Extensions;
using static WinUI.TableView.Tests.TableViewRowHostTestHelpers;

namespace WinUI.TableView.Tests;

/// <summary>
/// An open edit is committed by a press elsewhere in the table and by focus leaving the table.
/// </summary>
[TestClass]
public class TableViewEditCommitTests
{
    [UITestMethod]
    public async Task CommitEdit_AfterTheCurrentCellWasCleared_EndsTheEdit()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            var ending = 0;
            var ended = 0;
            tableView.CellEditEnding += (_, _) => ending++;
            tableView.CellEditEnded += (_, _) => ended++;

            // What a press on a row does before it selects.
            tableView.CurrentCellSlot = null;

            Assert.IsTrue(tableView.TryCommitEdit());
            Assert.IsFalse(tableView.IsEditing);
            Assert.AreEqual(1, ending);
            Assert.AreEqual(1, ended);
            Assert.AreEqual("Edited", ((HostItem)tableView.Items[0]).Name);
            Assert.IsNotInstanceOfType<TextBox>(cell.Content);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task CommitEdit_RefusedByAHandler_KeepsTheEditOpen()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            tableView.CellEditEnding += (_, e) => e.Cancel = true;
            tableView.CurrentCellSlot = null;

            Assert.IsFalse(tableView.TryCommitEdit());
            Assert.IsTrue(tableView.IsEditing);
            Assert.IsInstanceOfType<TextBox>(cell.Content);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task CommitEdit_KeepingTheEditingCellOpen_KeepsTheEditOpen()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            var other = tableView.GetCellFromSlot(new TableViewCellSlot(1, 0))!;

            Assert.IsTrue(tableView.TryCommitEdit(cell));
            Assert.IsTrue(tableView.IsEditing);

            Assert.IsTrue(tableView.TryCommitEdit(other));
            Assert.IsFalse(tableView.IsEditing);
            Assert.IsFalse(tableView.Rows.SelectMany(row => row.Cells).Any(c => c.Content is TextBox));
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task FocusMovedOutOfTheTable_CommitsTheEdit()
    {
        var (tableView, _, after) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            var ended = 0;
            tableView.CellEditEnded += (_, e) => ended += e.EditAction is TableViewEditAction.Commit ? 1 : 0;
            RequireFocus(((TextBox)cell.Content).Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            RequireFocus(after.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.IsFalse(tableView.IsEditing);
            Assert.AreEqual(1, ended);
            Assert.AreEqual("Edited", ((HostItem)tableView.Items[0]).Name);
            Assert.IsNotInstanceOfType<TextBox>(cell.Content);
            Assert.AreSame(after, FocusManager.GetFocusedElement(tableView.XamlRoot!));
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task FocusMovedWithinTheTable_KeepsTheEditOpen()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            RequireFocus(((TextBox)cell.Content).Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            RequireFocus(cell.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.IsTrue(tableView.IsEditing);
            Assert.IsInstanceOfType<TextBox>(cell.Content);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task FocusMovedIntoAFlyoutOpenedFromTheEditor_KeepsTheEditOpen_UntilItLeavesTheTable()
    {
        var (tableView, _, after) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();
        var flyout = new Flyout { Content = new Button { Content = "In flyout" } };

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            flyout.ShowAt((FrameworkElement)cell.Content);
            await SettleAsync(tableView);
            RequireFocus(((Button)flyout.Content).Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.IsTrue(tableView.IsEditing, "Focus in a flyout opened over the table");

            RequireFocus(after.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.IsFalse(tableView.IsEditing, "Focus moved from the flyout out of the table");
            Assert.AreEqual("Edited", ((HostItem)tableView.Items[0]).Name);
        }
        finally
        {
            flyout.Hide();
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task FocusMovedIntoAPopupInsideAFlyoutOpenedFromTheEditor_KeepsTheEditOpen_UntilItLeavesTheTable()
    {
        var (tableView, _, after) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();
        var innerButton = new Button { Content = "In inner popup" };
        var innerPopup = new Popup { Child = innerButton };
        var flyoutContent = new StackPanel { Children = { new Button { Content = "In flyout" }, innerPopup } };
        var flyout = new Flyout { Content = flyoutContent };

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            flyout.ShowAt((FrameworkElement)cell.Content);
            await SettleAsync(tableView);
            innerPopup.IsOpen = true;
            await SettleAsync(tableView);
            RequireFocus(innerButton.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.IsTrue(tableView.IsEditing, "Focus in a popup inside a flyout opened over the table");

            RequireFocus(after.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.IsFalse(tableView.IsEditing, "Focus moved from the popup out of the table");
            Assert.AreEqual("Edited", ((HostItem)tableView.Items[0]).Name);
        }
        finally
        {
            innerPopup.IsOpen = false;
            flyout.Hide();
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task FocusMovedIntoTheEditorsDropDown_KeepsTheEditOpen()
    {
        var (tableView, comboBox) = await OpenComboBoxEditorDropDownAsync();

        try
        {
            if (FocusManager.GetFocusedElement(tableView.XamlRoot!) is not ComboBoxItem)
            {
                Assert.Inconclusive("The drop-down did not take focus here.");
            }

            Assert.IsTrue(tableView.IsEditing);
            comboBox.IsDropDownOpen = false;
            await SettleAsync(tableView);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task ElementInTheEditorsDropDown_CountsAsInTheEditingCell()
    {
        var (tableView, comboBox) = await OpenComboBoxEditorDropDownAsync();

        try
        {
            if (comboBox.ContainerFromIndex(0) is not ComboBoxItem item)
            {
                Assert.Inconclusive("The drop-down did not create its items here.");
                return;
            }

            Assert.IsTrue(tableView.IsInEditingCell(item));
            Assert.IsFalse(tableView.IsInEditingCell(tableView.GetCellFromSlot(new TableViewCellSlot(1, 0))));
            comboBox.IsDropDownOpen = false;
            await SettleAsync(tableView);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task FocusMovedToAnotherControlInAPopupHostingTheTable_CommitsTheEdit()
    {
        var placeholder = new Grid();
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(placeholder);

        var tableView = new TableView
        {
            Width = 400,
            Height = 200,
            RowHeight = 40,
            AutoGenerateColumns = false,
            ItemsSource = new System.Collections.ObjectModel.ObservableCollection<HostItem>(
                Enumerable.Range(0, 3).Select(i => new HostItem { Id = i, Name = $"Item {i}" }))
        };
        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Name",
            Width = new GridLength(200),
            Binding = new Binding { Path = new PropertyPath(nameof(HostItem.Name)) }
        });

        var after = new Button { Content = "After" };
        var panel = new StackPanel();
        panel.Children.Add(tableView);
        panel.Children.Add(after);
        var popup = new Popup { XamlRoot = placeholder.XamlRoot, IsLightDismissEnabled = true, Child = panel };

        try
        {
            popup.IsOpen = true;
            await SettleAsync(tableView);
            await SettleAsync(tableView);

            var cell = await BeginEditAsync(tableView, "Edited");
            RequireFocus(((TextBox)cell.Content).Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            RequireFocus(after.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.IsFalse(tableView.IsEditing);
            Assert.AreEqual("Edited", ((HostItem)tableView.Items[0]).Name);
        }
        finally
        {
            popup.IsOpen = false;
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(placeholder);
        }
    }

    [UITestMethod]
    public async Task FocusMovedOutAfterARefusedCommit_DoesNotAskAgain_UntilFocusComesBack()
    {
        var (tableView, before, after) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            var editor = (TextBox)cell.Content;
            var refuse = true;
            var ending = 0;
            tableView.CellEditEnding += (_, e) =>
            {
                ending++;
                e.Cancel = refuse;
            };
            RequireFocus(editor.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            RequireFocus(after.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);
            RequireFocus(before.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.AreEqual(1, ending);
            Assert.IsTrue(tableView.IsEditing);

            refuse = false;
            RequireFocus(editor.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);
            RequireFocus(after.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.AreEqual(2, ending);
            Assert.IsFalse(tableView.IsEditing);
            Assert.AreEqual("Edited", ((HostItem)tableView.Items[0]).Name);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task FocusMovedOutAfterARefusedCommitAndMoreInput_CommitsTheEdit()
    {
        var (tableView, _, after) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            var refuse = true;
            var ending = 0;
            tableView.CellEditEnding += (_, e) =>
            {
                ending++;
                e.Cancel = refuse;
            };
            RequireFocus(((TextBox)cell.Content).Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.IsFalse(tableView.TryCommitEdit());
            await SettleAsync(tableView);

            refuse = false;
            // What the next key or press in the table does.
            tableView.ResumeCommitOnFocusLeave();
            RequireFocus(after.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.AreEqual(2, ending);
            Assert.IsFalse(tableView.IsEditing);
            Assert.AreEqual("Edited", ((HostItem)tableView.Items[0]).Name);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task CommitRefusedByAHandlerThatShowsADialog_IsNotAskedAgain()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();
        var dialogButton = new Button { Content = "OK" };
        var dialog = new Popup { Child = dialogButton };

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            RequireFocus(((TextBox)cell.Content).Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            dialog.XamlRoot = tableView.XamlRoot;
            var ending = 0;
            tableView.CellEditEnding += (_, e) =>
            {
                ending++;
                e.Cancel = true;
                dialog.IsOpen = true;
                // The refused press or key still goes on to the table.
                tableView.ResumeCommitOnFocusLeave();
            };

            Assert.IsFalse(tableView.TryCommitEdit());
            await SettleAsync(tableView);
            RequireFocus(dialogButton.Focus(FocusState.Programmatic));
            await SettleAsync(tableView);

            Assert.AreEqual(1, ending);
            Assert.IsTrue(tableView.IsEditing);
        }
        finally
        {
            // Unloading asks the handler, which opens the dialog again.
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
            dialog.IsOpen = false;
        }
    }

    [UITestMethod]
    public async Task PressHandledByAControlInRowDetails_CommitsTheEdit()
    {
        var (tableView, _, _) = await CreateWithRowDetailsTextBoxesAsync();

        try
        {
            await BeginEditAsync(tableView, "Edited");

            tableView.CommitEditOnHandledPress(GetRowDetailsTextBox(tableView, 1));

            Assert.IsFalse(tableView.IsEditing);
            Assert.AreEqual("Edited", ((HostItem)tableView.Items[0]).Name);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task PressHandledByTheEditor_KeepsTheEditOpen()
    {
        var (tableView, _, _) = await CreateWithRowDetailsTextBoxesAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");

            tableView.CommitEditOnHandledPress(cell.Content);

            Assert.IsTrue(tableView.IsEditing);
            Assert.IsInstanceOfType<TextBox>(cell.Content);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task HandledPressAfterTheSamePressWasRefused_IsNotAskedAgain()
    {
        var (tableView, _, _) = await CreateWithRowDetailsTextBoxesAsync();

        try
        {
            await BeginEditAsync(tableView, "Edited");
            var ending = 0;
            tableView.CellEditEnding += (_, e) => { ending++; e.Cancel = true; };

            Assert.IsFalse(tableView.TryCommitEdit());
            tableView.CommitEditOnHandledPress(GetRowDetailsTextBox(tableView, 1));

            Assert.AreEqual(1, ending);
            Assert.IsTrue(tableView.IsEditing);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task TableMadeReadOnly_AfterTheCurrentCellWasCleared_CancelsTheEdit()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            tableView.CurrentCellSlot = null;

            tableView.IsReadOnly = true;

            Assert.IsFalse(tableView.IsEditing);
            Assert.AreEqual("Item 0", ((HostItem)tableView.Items[0]).Name);
            Assert.IsNotInstanceOfType<TextBox>(cell.Content);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task EditingColumnMadeReadOnly_AfterTheCurrentCellWasCleared_CancelsTheEdit()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            tableView.CurrentCellSlot = null;

            cell.Column!.IsReadOnly = true;

            Assert.IsFalse(tableView.IsEditing);
            Assert.AreEqual("Item 0", ((HostItem)tableView.Items[0]).Name);
            Assert.IsNotInstanceOfType<TextBox>(cell.Content);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task OtherColumnMadeReadOnly_KeepsTheEditOpen()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");

            tableView.Columns[1].IsReadOnly = true;

            Assert.IsTrue(tableView.IsEditing);
            Assert.IsInstanceOfType<TextBox>(cell.Content);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

#if WINDOWS
    // On Uno a table with columns is never collected, so this only runs on WinUI.
    [UITestMethod]
    public async Task TableLeftInEditMode_IsCollected()
    {
        var table = CreateTableInEditMode();

        for (var round = 0; round < 10 && table.IsAlive; round++)
        {
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            System.GC.Collect();
            await Task.Delay(100);
        }

        Assert.IsFalse(table.IsAlive, "the focus watcher keeps a table that never unloaded alive");
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static System.WeakReference CreateTableInEditMode()
    {
        var tableView = new TableView();
        tableView.SetIsEditing(true);
        return new System.WeakReference(tableView);
    }
#endif

    [UITestMethod]
    public async Task Unloading_LeavesEditMode()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();
        await BeginEditAsync(tableView, "Edited");

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);

        Assert.IsFalse(tableView.IsEditing);
        Assert.AreEqual("Edited", ((HostItem)tableView.Items[0]).Name);
    }

    [UITestMethod]
    public async Task Unloading_CommitsTheEditThroughCellEditEnding()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();
        await BeginEditAsync(tableView, "Edited");
        var ending = 0;
        var ended = 0;
        tableView.CellEditEnding += (_, e) => { ending++; Assert.AreEqual(TableViewEditAction.Commit, e.EditAction); };
        tableView.CellEditEnded += (_, _) => ended++;

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);

        Assert.IsFalse(tableView.IsEditing);
        Assert.AreEqual(1, ending);
        Assert.AreEqual(1, ended);
        Assert.AreEqual("Edited", ((HostItem)tableView.Items[0]).Name);
    }

    [UITestMethod]
    public async Task Unloading_WithARefusedCommit_DiscardsTheEdit()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();
        var cell = await BeginEditAsync(tableView, "Invalid");
        var ending = 0;
        var ended = 0;
        tableView.CellEditEnding += (_, e) => { ending++; e.Cancel = true; };
        tableView.CellEditEnded += (_, _) => ended++;

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);

        Assert.IsFalse(tableView.IsEditing);
        Assert.AreEqual(1, ending);
        Assert.AreEqual(0, ended);
        Assert.AreEqual("Item 0", ((HostItem)tableView.Items[0]).Name);
        Assert.IsNotInstanceOfType<TextBox>(cell.Content);
    }

    [UITestMethod]
    public Task ColumnMadeReadOnlyByCellEditEnded_EndsTheEditOnce()
    {
        return AssertReadOnlyChangeEndsTheEditOnceAsync(duringEnding: false, (_, column) => column.IsReadOnly = true);
    }

    [UITestMethod]
    public Task TableMadeReadOnlyByCellEditEnded_EndsTheEditOnce()
    {
        return AssertReadOnlyChangeEndsTheEditOnceAsync(duringEnding: false, (tableView, _) => tableView.IsReadOnly = true);
    }

    [UITestMethod]
    public Task ColumnMadeReadOnlyByCellEditEnding_EndsTheEditOnce()
    {
        return AssertReadOnlyChangeEndsTheEditOnceAsync(duringEnding: true, (_, column) => column.IsReadOnly = true);
    }

    [UITestMethod]
    public Task TableMadeReadOnlyByCellEditEnding_EndsTheEditOnce()
    {
        return AssertReadOnlyChangeEndsTheEditOnceAsync(duringEnding: true, (tableView, _) => tableView.IsReadOnly = true);
    }

    [UITestMethod]
    public async Task EnterSlot_WithOneEditableColumn_SkipsTheOthersAndWraps()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync(table => table.Columns[1].IsReadOnly = true);

        try
        {
            Assert.AreEqual(new TableViewCellSlot(1, 0), tableView.GetNextEnterSlot(new TableViewCellSlot(0, 0), backwards: false, editableOnly: true));
            Assert.AreEqual(new TableViewCellSlot(0, 0), tableView.GetNextEnterSlot(new TableViewCellSlot(2, 0), backwards: false, editableOnly: true));
            Assert.AreEqual(new TableViewCellSlot(2, 0), tableView.GetNextEnterSlot(new TableViewCellSlot(0, 0), backwards: true, editableOnly: true));
            Assert.AreEqual(new TableViewCellSlot(0, 1), tableView.GetNextEnterSlot(new TableViewCellSlot(2, 0), backwards: false, editableOnly: false));
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task EnterSlot_WithNoEditableColumn_MovesToTheNextCell()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync(table =>
        {
            table.Columns[0].IsReadOnly = true;
            table.Columns[1].IsReadOnly = true;
        });

        try
        {
            Assert.AreEqual(new TableViewCellSlot(2, 0), tableView.GetNextEnterSlot(new TableViewCellSlot(1, 0), backwards: false, editableOnly: true));
            Assert.AreEqual(new TableViewCellSlot(0, 0), tableView.GetNextEnterSlot(new TableViewCellSlot(1, 0), backwards: true, editableOnly: true));
            Assert.AreEqual(new TableViewCellSlot(0, 0), tableView.GetNextEnterSlot(new TableViewCellSlot(2, 1), backwards: false, editableOnly: true));
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    private static async Task AssertReadOnlyChangeEndsTheEditOnceAsync(bool duringEnding, System.Action<TableView, TableViewColumn> makeReadOnly)
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync();

        try
        {
            var cell = await BeginEditAsync(tableView, "Edited");
            var ending = 0;
            var ended = 0;
            tableView.CellEditEnding += (_, e) =>
            {
                ending++;
                if (duringEnding) makeReadOnly(tableView, e.Column);
            };
            tableView.CellEditEnded += (_, e) =>
            {
                ended++;
                if (!duringEnding) makeReadOnly(tableView, e.Column);
            };

            Assert.IsTrue(tableView.TryCommitEdit());

            Assert.AreEqual(1, ending);
            Assert.AreEqual(1, ended);
            Assert.IsFalse(tableView.IsEditing);
            Assert.AreEqual("Edited", ((HostItem)tableView.Items[0]).Name);
            Assert.IsNotInstanceOfType<TextBox>(cell.Content);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    private static async Task<TableViewCell> BeginEditAsync(TableView tableView, string text)
    {
        tableView.CurrentCellSlot = new TableViewCellSlot(0, 0);
        await SettleAsync(tableView);

        var cell = tableView.GetCellFromSlot(new TableViewCellSlot(0, 0))!;
        string? endedBy = null;
        void OnEnding(object? sender, TableViewCellEditEndingEventArgs e) => endedBy ??= System.Environment.StackTrace;
        tableView.CellEditEnding += OnEnding;
        Assert.IsTrue(cell.BeginCellEditing(new RoutedEventArgs()));
        await SettleAsync(tableView);
        tableView.CellEditEnding -= OnEnding;

        Assert.IsTrue(tableView.IsEditing, $"Precondition: the cell is editing. Ended by: {endedBy ?? "no CellEditEnding"}");
        ((TextBox)cell.Content).Text = text;

        return cell;
    }

    private static async Task<(TableView TableView, ComboBox ComboBox)> OpenComboBoxEditorDropDownAsync()
    {
        var (tableView, _, _) = await TableViewTabNavigationTests.CreateBetweenButtonsAsync(table =>
            table.Columns.Insert(0, new TableViewComboBoxColumn
            {
                Header = "Combo",
                Width = new GridLength(150),
                ItemsSource = new[] { "Item 0", "Other" },
                Binding = new Binding { Path = new PropertyPath(nameof(HostItem.Name)) }
            }));

        tableView.CurrentCellSlot = new TableViewCellSlot(0, 0);
        await SettleAsync(tableView);
        var cell = tableView.GetCellFromSlot(new TableViewCellSlot(0, 0))!;
        Assert.IsTrue(cell.BeginCellEditing(new RoutedEventArgs()));
        await SettleAsync(tableView);

        var comboBox = (ComboBox)cell.Content;
        comboBox.IsDropDownOpen = true;
        await SettleAsync(tableView);
        await Task.Delay(300);

        return (tableView, comboBox);
    }

    private static async Task<(TableView TableView, Button Before, Button After)> CreateWithRowDetailsTextBoxesAsync()
    {
        var result = await TableViewTabNavigationTests.CreateBetweenButtonsAsync(table =>
        {
            table.RowDetailsTemplate = (DataTemplate)Microsoft.UI.Xaml.Markup.XamlReader.Load(
                "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><TextBox Tag='Details' /></DataTemplate>");
            table.RowDetailsVisibilityMode = TableViewRowDetailsVisibilityMode.Visible;
        });

        await SettleAsync(result.TableView);
        return result;
    }

    private static TextBox GetRowDetailsTextBox(TableView tableView, int index)
    {
        return tableView.Rows.First(row => row.Index == index).FindDescendants().OfType<TextBox>().First(box => Equals(box.Tag, "Details"));
    }

    private static void RequireFocus(bool focused)
    {
        if (!focused)
        {
            Assert.Inconclusive("The test window cannot take keyboard focus here.");
        }
    }

    private static async Task SettleAsync(TableView tableView)
    {
        await Task.Delay(120);
        await WaitForLayoutAsync(tableView);
    }
}
