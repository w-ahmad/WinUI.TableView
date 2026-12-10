using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.ObjectModel;
using System;
using System.Linq;
using System.Threading.Tasks;
using WinUI.TableView.Extensions;
using static WinUI.TableView.Tests.TableViewRowHostTestHelpers;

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

    [UITestMethod]
    public void NextTabSlot_SkipsTemplateColumnsWithoutAnEditingTemplateWhileEditing()
    {
        var tableView = CreateTableView();
        tableView.Columns.Insert(1, CreateTemplateColumn());

        Assert.IsTrue(tableView.TryGetNextTabSlot(new TableViewCellSlot(0, 0), backwards: false, editableOnly: true, wrap: false, out var next));
        Assert.AreEqual(new TableViewCellSlot(0, 2), next);

        Assert.IsTrue(tableView.TryGetNextTabSlot(new TableViewCellSlot(0, 0), backwards: false, editableOnly: false, wrap: false, out next));
        Assert.AreEqual(new TableViewCellSlot(0, 1), next);
    }

    [UITestMethod]
    public async Task FocusMovedOutByACurrentCellChangedHandler_IsNotTakenBack()
    {
        await using var host = await LoadBetweenButtonsAsync();
        var (tableView, _, after) = host;
        await FocusCellAsync(tableView, new TableViewCellSlot(0, 0));
        tableView.CurrentCellChanged += (_, _) => after.Focus(FocusState.Programmatic);

        tableView.MakeSelection(new TableViewCellSlot(1, 0), false);
        await SettleAsync(tableView);

        Assert.AreEqual(new TableViewCellSlot(1, 0), tableView.CurrentCellSlot);
        Assert.AreSame(after, FocusManager.GetFocusedElement(tableView.XamlRoot));
    }

    [UITestMethod]
    public async Task FocusMovedOutByASelectionChangedHandler_IsNotTakenBack()
    {
        await using var host = await LoadBetweenButtonsAsync(tableView =>
        {
            tableView.IsReadOnly = true;
            tableView.SelectionMode = ListViewSelectionMode.Single;
            tableView.SelectionUnit = TableViewSelectionUnit.Row;
        });
        var (tableView, _, after) = host;

        tableView.SelectedIndex = 0;
        await SettleAsync(tableView);
        RequireFocus(tableView.GetCellFromSlot(new TableViewCellSlot(0, 0))!.Focus(FocusState.Programmatic));
        tableView.SelectionChanged += (_, _) => after.Focus(FocusState.Programmatic);

        tableView.MakeSelection(new TableViewCellSlot(1, 0), false);
        await SettleAsync(tableView);

        Assert.AreEqual(1, tableView.SelectedIndex);
        Assert.AreSame(after, FocusManager.GetFocusedElement(tableView.XamlRoot));
    }

    [UITestMethod]
    public async Task FocusMovedOutWhileACellTakesFocus_IsNotTakenBack()
    {
        await using var host = await LoadBetweenButtonsAsync(tableView => tableView.Columns.Add(CreateTemplateColumn()));
        var (tableView, _, after) = host;
        await FocusCellAsync(tableView, new TableViewCellSlot(0, 2));

        tableView.GetCellFromSlot(new TableViewCellSlot(0, 2))!.ApplyCurrentCellState();
        RequireFocus(after.Focus(FocusState.Programmatic));
        await SettleAsync(tableView);

        Assert.AreSame(after, FocusManager.GetFocusedElement(tableView.XamlRoot));
    }

    [UITestMethod]
    public async Task MoveFocusOut_GoesToTheControlAfterOrBeforeTheTable()
    {
        await using var host = await LoadBetweenButtonsAsync();
        var (tableView, before, after) = host;
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        Assert.IsTrue(tableView.TryMoveFocusOutOfElement(backwards: false));
        Assert.AreSame(after, FocusManager.GetFocusedElement(tableView.XamlRoot), Describe(tableView));

        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        Assert.IsTrue(tableView.TryMoveFocusOutOfElement(backwards: true));
        Assert.AreSame(before, FocusManager.GetFocusedElement(tableView.XamlRoot), Describe(tableView));
    }

    [UITestMethod]
    public async Task MoveFocusOut_WithNothingAfterTheTable_CarriesOnFromTheFirstControl()
    {
        await using var host = await LoadBetweenButtonsAsync(withAfter: false);
        var (tableView, before, _) = host;
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        Assert.IsTrue(tableView.TryMoveFocusOutOfElement(backwards: false));
        Assert.AreSame(before, FocusManager.GetFocusedElement(tableView.XamlRoot), Describe(tableView));
    }

    [UITestMethod]
    public async Task FocusMovedToAnotherCellWhileACellTakesFocus_IsNotTakenBack()
    {
        await using var host = await LoadBetweenButtonsAsync(tableView => tableView.Columns.Add(CreateTemplateColumn()));
        var (tableView, _, _) = host;
        await FocusCellAsync(tableView, new TableViewCellSlot(0, 2));
        var other = tableView.GetCellFromSlot(new TableViewCellSlot(1, 0))!;

        tableView.GetCellFromSlot(new TableViewCellSlot(0, 2))!.ApplyCurrentCellState();
        RequireFocus(other.Focus(FocusState.Programmatic));
        await SettleAsync(tableView);

        Assert.AreSame(other, FocusManager.GetFocusedElement(tableView.XamlRoot), Describe(tableView));
    }

    [UITestMethod]
    public async Task MoveFocusOut_FollowsTabIndex()
    {
        await using var host = await LoadBetweenButtonsAsync(tableView => tableView.TabIndex = 0);
        var (tableView, _, after) = host;
        var nearer = new Button { Content = "Nearer", TabIndex = 1 };
        after.TabIndex = 2;
        ((StackPanel)after.Parent).Children.Add(nearer);
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        Assert.IsTrue(tableView.TryMoveFocusOutOfElement(backwards: false));
        Assert.AreSame(nearer, FocusManager.GetFocusedElement(tableView.XamlRoot), Describe(tableView));
    }

    [UITestMethod]
    public async Task MoveFocusOut_AfterAnEditEnds_IsNotTakenBack()
    {
        await using var host = await LoadBetweenButtonsAsync();
        var (tableView, _, after) = host;
        await FocusCellAsync(tableView, new TableViewCellSlot(2, 1));
        var cell = tableView.GetCellFromSlot(new TableViewCellSlot(2, 1))!;
        Assert.IsTrue(cell.BeginCellEditing(new RoutedEventArgs()));
        await SettleAsync(tableView);

        RequireFocus(cell.Focus(FocusState.Programmatic));
        Assert.IsTrue(tableView.EndCellEditing(TableViewEditAction.Commit, cell));
        tableView.SetIsEditing(false);
        Assert.IsTrue(tableView.TryMoveFocusOutOfElement(backwards: false));
        await SettleAsync(tableView);

        Assert.AreSame(after, FocusManager.GetFocusedElement(tableView.XamlRoot), Describe(tableView));
    }

    [UITestMethod]
    public async Task FocusMovedOutByACellEditEndedHandler_IsNotTakenBack()
    {
        await using var host = await LoadBetweenButtonsAsync();
        var (tableView, _, after) = host;
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 1));
        var cell = tableView.GetCellFromSlot(new TableViewCellSlot(1, 1))!;
        Assert.IsTrue(cell.BeginCellEditing(new RoutedEventArgs()));
        await SettleAsync(tableView);
        tableView.CellEditEnded += (_, _) => after.Focus(FocusState.Programmatic);

        // What Escape does.
        RequireFocus(cell.Focus(FocusState.Programmatic));
        Assert.IsTrue(tableView.EndCellEditing(TableViewEditAction.Cancel, cell));
        tableView.SetIsEditing(false);
        await SettleAsync(tableView);

        Assert.AreSame(after, FocusManager.GetFocusedElement(tableView.XamlRoot), Describe(tableView));
    }

#if !WINDOWS
    [UITestMethod]
    public async Task FocusMovedOutByUnoWhenAnEditorIsRemoved_ComesBackToTheCell()
    {
        await using var host = await LoadBetweenButtonsAsync();
        var (tableView, _, _) = host;
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 1));
        var cell = tableView.GetCellFromSlot(new TableViewCellSlot(1, 1))!;
        Assert.IsTrue(cell.BeginCellEditing(new RoutedEventArgs()));
        await SettleAsync(tableView);

        Assert.IsTrue(tableView.EndCellEditing(TableViewEditAction.Commit, cell));
        tableView.SetIsEditing(false);
        await SettleAsync(tableView);

        Assert.AreSame(cell, FocusManager.GetFocusedElement(tableView.XamlRoot), Describe(tableView));
    }
#endif

    [UITestMethod]
    public async Task MoveFocusOut_LeavesACycleTableAndKeepsItsTabNavigation()
    {
        await using var host = await LoadBetweenButtonsAsync(tableView => tableView.TabNavigation = KeyboardNavigationMode.Cycle);
        var (tableView, before, after) = host;
        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        Assert.IsTrue(tableView.TryMoveFocusOutOfElement(backwards: false));
        Assert.AreSame(after, FocusManager.GetFocusedElement(tableView.XamlRoot));
        Assert.AreEqual(KeyboardNavigationMode.Cycle, tableView.TabNavigation);

        await FocusCellAsync(tableView, new TableViewCellSlot(1, 0));

        Assert.IsTrue(tableView.TryMoveFocusOutOfElement(backwards: true));
        Assert.AreSame(before, FocusManager.GetFocusedElement(tableView.XamlRoot));
    }

    private static async Task<LoadedTable> LoadBetweenButtonsAsync(Action<TableView>? configure = null, bool withAfter = true)
    {
        var (tableView, before, after) = await CreateBetweenButtonsAsync(configure, withAfter);

        return new LoadedTable(tableView, before, after);
    }

    // The Uno runner has no test cleanup, so each test unloads what it loaded.
    private sealed class LoadedTable(TableView tableView, Button before, Button after) : IAsyncDisposable
    {
        public void Deconstruct(out TableView table, out Button beforeButton, out Button afterButton)
        {
            (table, beforeButton, afterButton) = (tableView, before, after);
        }

        public async ValueTask DisposeAsync()
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    /// <summary>
    /// Loads a three-row table with a button before and after it.
    /// </summary>
    internal static async Task<(TableView TableView, Button Before, Button After)> CreateBetweenButtonsAsync(Action<TableView>? configure = null, bool withAfter = true)
    {
        var tableView = new TableView
        {
            Width = 600,
            Height = 300,
            RowHeight = 40,
            AutoGenerateColumns = false,
            SelectionMode = ListViewSelectionMode.Extended,
            ItemsSource = new ObservableCollection<HostItem>(Enumerable.Range(0, 3).Select(i => new HostItem { Id = i, Name = $"Item {i}" }))
        };

        AddTextColumns(tableView, nameof(HostItem.Name), nameof(HostItem.Category));
        configure?.Invoke(tableView);

        var before = new Button { Content = "Before" };
        var after = new Button { Content = "After" };
        var panel = new StackPanel();
        panel.Children.Add(before);
        panel.Children.Add(tableView);

        if (withAfter)
        {
            panel.Children.Add(after);
        }

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(panel);
        await WaitForLayoutAsync(tableView);

        return (tableView, before, after);
    }

    internal static TableViewTemplateColumn CreateTemplateColumn()
    {
        return new TableViewTemplateColumn
        {
            Header = "Box",
            Width = new GridLength(150),
            CellTemplate = (DataTemplate)XamlReader.Load(
                "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><TextBox Text='abcdef' /></DataTemplate>")
        };
    }

    private static async Task FocusCellAsync(TableView tableView, TableViewCellSlot slot)
    {
        tableView.CurrentCellSlot = slot;
        await SettleAsync(tableView);
        RequireFocus(tableView.GetCellFromSlot(slot)!.Focus(FocusState.Programmatic));
    }

    private static string Describe(TableView tableView)
    {
        return FocusManager.GetFocusedElement(tableView.XamlRoot) switch
        {
            TableViewCell cell => $"focus is on cell {cell.Slot}",
            Button button => $"focus is on button {button.Content}",
            null => "focus is on nothing",
            var element => $"focus is on {element.GetType().Name}"
        };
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

    private static void AddTextColumns(TableView tableView, params string[] properties)
    {
        foreach (var property in properties)
        {
            tableView.Columns.Add(new TableViewTextColumn
            {
                Header = property,
                Width = new GridLength(150),
                Binding = new Binding { Path = new PropertyPath(property) }
            });
        }
    }

    private static TableView CreateTableView()
    {
        var tableView = new TableView
        {
            AutoGenerateColumns = false,
            ItemsSource = new ObservableCollection<HostItem>(Enumerable.Range(0, 3).Select(i => new HostItem { Id = i, Name = $"Item {i}" }))
        };

        AddTextColumns(tableView, nameof(HostItem.Id), nameof(HostItem.Name), nameof(HostItem.Category));

        return tableView;
    }
}
