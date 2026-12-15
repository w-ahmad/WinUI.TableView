using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Threading.Tasks;
using WinUI.TableView.Controls;
using static WinUI.TableView.Tests.TableViewRowHostTestHelpers;
#if WINDOWS
using Windows.System;
using static WinUI.TableView.Tests.TableViewKeyboardRoutingTests;
#endif

namespace WinUI.TableView.Tests;

[TestClass]
public class TableViewColumnEditTests
{
    private readonly ColumnTestItem _item = new() { AppointmentTime = new TimeOnly(9, 30) };
    private TableView? _table;

    /// <summary>Unloads the table so focus cannot carry over to the next test.</summary>
    [TestCleanup]
    public async Task CleanupAsync()
    {
        if (_table is not null)
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(_table);
        }
    }

    /// <summary>Focuses the column under test beside a second cell that can receive navigation.</summary>
    private async Task<TableViewCell> LoadAsync(TableViewBoundColumn column)
    {
        var table = new TableView { AutoGenerateColumns = false, Width = 400, Height = 200 };
        column.Binding = new Binding { Path = new PropertyPath(column is TableViewTimeColumn
            ? nameof(ColumnTestItem.AppointmentTime) : nameof(ColumnTestItem.IsEnabled)) };
        table.Columns.Add(column);
        table.Columns.Add(new TableViewTextColumn { Binding = new Binding { Path = new PropertyPath(nameof(ColumnTestItem.Name)) } });
        table.ItemsSource = new[] { _item };
        _table = table;
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(table);
        await WaitForLayoutAsync(table);
        table.CurrentCellSlot = new TableViewCellSlot(0, 0);
        await Task.Delay(100);
        var cell = table.GetCellFromSlot(new TableViewCellSlot(0, 0))!;
        Assert.IsTrue(cell.Focus(FocusState.Programmatic));
        return cell;
    }

    /// <summary>Checks that pressing another cell saves the selected time to the bound item.</summary>
    [UITestMethod]
    public async Task Time_LeavingCellWritesSelectedTime()
    {
        var cell = await LoadAsync(new TableViewTimeColumn());
        Assert.IsTrue(cell.BeginCellEditing(new RoutedEventArgs()));
        await WaitForLayoutAsync(_table!);
        var picker = (TableViewTimePicker)cell.Content;
        Assert.AreEqual(_item.AppointmentTime, picker.SelectedTime);
        picker.SelectedTime = new TimeOnly(16, 45);
        Assert.IsTrue(_table!.TryLeaveEditor(_table.GetCellFromSlot(new TableViewCellSlot(0, 1))));
        Assert.AreEqual(new TimeOnly(16, 45), _item.AppointmentTime);
    }

    /// <summary>Checks checkbox edits across commit, cancellation, and a refused start.</summary>
    [UITestMethod]
    public Task CheckBox_ToggleCommitAndCancel() => ToggleCommitAndCancelAsync(new TableViewCheckBoxColumn());

    /// <summary>Checks switch edits across commit, cancellation, and a refused start.</summary>
    [UITestMethod]
    public Task ToggleSwitch_ToggleCommitAndCancel() => ToggleCommitAndCancelAsync(new TableViewToggleSwitchColumn());

    /// <summary>Checks that each toggle edit captures its original value once and honors cancellation.</summary>
    private async Task ToggleCommitAndCancelAsync(TableViewBoundColumn column)
    {
        var cell = await LoadAsync(column);
        var table = _table!;
        table.CurrentCellSlot = new TableViewCellSlot(0, 1);
        await WaitForLayoutAsync(table);
        var prepared = 0;
        table.PreparingCellForEdit += (_, _) => prepared++;

        Assert.IsFalse(((Control)cell.Content).IsHitTestVisible);
        Assert.IsTrue(cell.TryToggle(new RoutedEventArgs()));
        Assert.AreEqual(cell.Slot, table.CurrentCellSlot);
        Assert.AreEqual(1, prepared);
        Assert.IsTrue(IsOn(cell));
        Assert.IsFalse(_item.IsEnabled);

        var other = table.GetCellFromSlot(new TableViewCellSlot(0, 1));
        Assert.IsTrue(table.TryLeaveEditor(other));
        await WaitForLayoutAsync(table);
        Assert.IsTrue(_item.IsEnabled);
        Assert.IsTrue(IsOn(cell));
        Assert.IsFalse(((Control)cell.Content).IsHitTestVisible);

        Assert.IsTrue(cell.TryToggle(new RoutedEventArgs()));
        Assert.IsFalse(IsOn(cell));
        Assert.IsTrue(table.EndCellEditing(TableViewEditAction.Cancel, cell));
        table.SetIsEditing(false);
        await WaitForLayoutAsync(table);
        Assert.IsTrue(IsOn(cell));
        Assert.IsTrue(_item.IsEnabled);

        table.BeginningEdit += (_, args) => args.Cancel = true;
        Assert.IsTrue(cell.TryToggle(new RoutedEventArgs()));
        Assert.IsFalse(table.IsEditing);
        Assert.IsTrue(IsOn(cell));
        Assert.AreEqual(2, prepared);
    }

    /// <summary>Reads the displayed value independently of the bound item.</summary>
    private static bool IsOn(TableViewCell cell) => cell.Content is CheckBox { IsChecked: true } or ToggleSwitch { IsOn: true };

#if WINDOWS
    /// <summary>Checks that Enter saves the selected time.</summary>
    [UITestMethod]
    public async Task Time_EnterWritesSelectedTime()
    {
        var cell = await LoadAsync(new TableViewTimeColumn());
        await PressAsync(_table!, VirtualKey.F2);
        ((TableViewTimePicker)cell.Content).SelectedTime = new TimeOnly(16, 45);
        await PressAsync(_table!, VirtualKey.Enter);
        Assert.AreEqual(new TimeOnly(16, 45), _item.AppointmentTime);
    }

    /// <summary>Checks that Tab saves the selected time before navigation.</summary>
    [UITestMethod]
    public async Task Time_TabWritesSelectedTime()
    {
        var cell = await LoadAsync(new TableViewTimeColumn());
        await PressAsync(_table!, VirtualKey.F2);
        ((TableViewTimePicker)cell.Content).SelectedTime = new TimeOnly(14, 15);
        await PressAsync(_table!, VirtualKey.Tab);
        Assert.AreEqual(new TimeOnly(14, 15), _item.AppointmentTime);
    }

    /// <summary>Checks that Space changes the checkbox and Enter saves it.</summary>
    [UITestMethod]
    public Task CheckBox_SpaceThenEnter() => ToggleWithSpaceAsync(new TableViewCheckBoxColumn());

    /// <summary>Checks that Space changes the switch and Enter saves it.</summary>
    [UITestMethod]
    public Task ToggleSwitch_SpaceThenEnter() => ToggleWithSpaceAsync(new TableViewToggleSwitchColumn());

    /// <summary>Checks that Escape undoes a checkbox change after F2.</summary>
    [UITestMethod]
    public Task CheckBox_F2SpaceEscape() => CancelWithEscapeAsync(new TableViewCheckBoxColumn());

    /// <summary>Checks that Escape undoes a switch change after F2.</summary>
    [UITestMethod]
    public Task ToggleSwitch_F2SpaceEscape() => CancelWithEscapeAsync(new TableViewToggleSwitchColumn());

    /// <summary>Checks that F2 preserves the value and Escape discards a subsequent toggle.</summary>
    private async Task CancelWithEscapeAsync(TableViewBoundColumn column)
    {
        var cell = await LoadAsync(column);
        await PressAsync(_table!, VirtualKey.F2);
        Assert.IsTrue(_table!.IsEditing);
        Assert.IsFalse(IsOn(cell));
        await PressAsync(_table, VirtualKey.Space);
        Assert.IsTrue(IsOn(cell));
        await PressAsync(_table, VirtualKey.Escape);
        Assert.IsFalse(_table.IsEditing);
        Assert.IsFalse(IsOn(cell));
        Assert.IsFalse(_item.IsEnabled);
    }

    /// <summary>Checks that the bound value stays unchanged until Enter commits the toggle.</summary>
    private async Task ToggleWithSpaceAsync(TableViewBoundColumn column)
    {
        await LoadAsync(column);
        await PressAsync(_table!, VirtualKey.Space);
        Assert.IsTrue(_table!.IsEditing);
        Assert.IsFalse(_item.IsEnabled);
        await PressAsync(_table, VirtualKey.Enter);
        Assert.IsTrue(_item.IsEnabled);
    }
#endif
}
