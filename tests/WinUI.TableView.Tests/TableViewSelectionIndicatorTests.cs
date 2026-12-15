using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using WinUI.TableView.Extensions;
using static WinUI.TableView.Tests.TableViewRowHostTestHelpers;

namespace WinUI.TableView.Tests;

/// <summary>
/// Tests the TableViewRowSelectionIndicatorVisualEnabled resource.
/// </summary>
[TestClass]
public class TableViewSelectionIndicatorTests
{
    private const string ResourceKey = "TableViewRowSelectionIndicatorVisualEnabled";
    private const string IndicatorStates = "SelectionIndicatorStates";

    [UITestMethod]
    public async Task PageThemeChange_UpdatesIndicatorOnSelectedRow()
    {
        var tableView = CreateTableView(50);
        var page = new Page { RequestedTheme = ElementTheme.Light, Content = tableView };
        page.Resources.ThemeDictionaries["Light"] = new ResourceDictionary { [ResourceKey] = true };
        page.Resources.ThemeDictionaries["Dark"] = new ResourceDictionary { [ResourceKey] = false };
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(page);
        await WaitForLayoutAsync(tableView);

        tableView.SelectRange(new ItemIndexRange(2, 1));
        await WaitForLayoutAsync(tableView);

        var row = GetRow(tableView, 2);
        Assert.AreEqual(1d, GetIndicator(row).Opacity);

        page.RequestedTheme = ElementTheme.Dark;
        await WaitForLayoutAsync(tableView);
        AssertIndicatorHidden(row, "dark theme");
        Assert.IsTrue(row.IsSelected);

        page.RequestedTheme = ElementTheme.Light;
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual(1d, GetIndicator(row).Opacity);

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(page);
    }

    [UITestMethod]
    public async Task SelectedRow_ShowsTheIndicator_ByDefault()
    {
        var tableView = CreateTableView(itemCount: 50);
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await WaitForLayoutAsync(tableView);

        tableView.SelectRange(new ItemIndexRange(2, 1));
        await WaitForLayoutAsync(tableView);

        var row = GetRow(tableView, 2);
        Assert.AreEqual(VisualStates.StateSelectionIndicatorShown, GetCurrentState(row, IndicatorStates));
        Assert.AreEqual(1d, GetIndicator(row).Opacity);

        SetPressed(row, true);
        Assert.AreEqual(VisualStates.StateSelectionIndicatorPressed, GetCurrentState(row, IndicatorStates));
        SetPressed(row, false);

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
    }

    [UITestMethod]
    public async Task ResourceSetToFalse_InTableViewResources_HidesTheIndicator()
    {
        var tableView = CreateTableView(itemCount: 50, indicatorEnabled: false);
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await WaitForLayoutAsync(tableView);

        tableView.SelectRange(new ItemIndexRange(2, 1));
        await WaitForLayoutAsync(tableView);

        var row = GetRow(tableView, 2);
        AssertIndicatorHidden(row, "selected");
        Assert.AreEqual(VisualStates.StateSelected, GetCurrentState(row, VisualStates.GroupCommon), "the selection highlight should stay");

        SetPressed(row, true);
        AssertIndicatorHidden(row, "pressed");
        Assert.AreEqual(VisualStates.StatePressedSelected, GetCurrentState(row, VisualStates.GroupCommon));
        SetPressed(row, false);
        AssertIndicatorHidden(row, "released");

        tableView.SelectionMode = ListViewSelectionMode.Multiple;
        tableView.SelectRange(new ItemIndexRange(2, 1));
        await WaitForLayoutAsync(tableView);

        row = GetRow(tableView, 2);
        var check = row.FindDescendants().OfType<FontIcon>().First(x => x.Name == "MultiSelectCheck");
        Assert.AreEqual(1d, check.Opacity, "the multi-select check box should stay");

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
    }

    [UITestMethod]
    public async Task ResourceSetToFalse_IsHonoredByReusedRows()
    {
        var tableView = CreateTableView(itemCount: 2_000, indicatorEnabled: false);
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await WaitForLayoutAsync(tableView);
        tableView.SelectRange(new ItemIndexRange(0, 5));
        tableView.SelectRange(new ItemIndexRange(500, 20));
        await WaitForLayoutAsync(tableView);

        var rows = new HashSet<TableViewRow>(RealizedRows(tableView));

        await tableView.ScrollRowIntoView(510);
        await tableView.ScrollRowIntoView(0);
        await tableView.ScrollRowIntoView(510);
        await WaitForLayoutAsync(tableView);

        var selected = RealizedRows(tableView).Where(x => x.IsSelected).ToList();
        Assert.IsTrue(selected.Any(row => row.Index == 510), "Selected row 510 should be realized after scrolling.");
        Assert.IsTrue(selected.Any(rows.Contains), "no row was reused");

        foreach (var row in selected)
        {
            AssertIndicatorHidden(row, $"reused row {row.Index}");
        }

        tableView.SelectRange(new ItemIndexRange(505, 1));
        tableView.DeselectRange(new ItemIndexRange(500, 1));
        await WaitForLayoutAsync(tableView);

        foreach (var row in RealizedRows(tableView))
        {
            AssertIndicatorHidden(row, $"row {row.Index} after a selection change");
        }

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
    }

    private static void AssertIndicatorHidden(TableViewRow row, string when)
    {
        Assert.AreEqual(VisualStates.StateSelectionIndicatorHidden, GetCurrentState(row, IndicatorStates), when);
        Assert.AreEqual(0d, GetIndicator(row).Opacity, when);
    }

    private static void SetPressed(TableViewRow row, bool isPressed)
    {
        typeof(TableViewRow).GetField("_isPressed", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(row, isPressed);
        row.RefreshVisualStates();
    }

    private static Border GetIndicator(TableViewRow row)
    {
        return row.FindDescendants().OfType<Border>().First(x => x.Name is "SelectionIndicator");
    }

    private static string? GetCurrentState(Control control, string groupName)
    {
        var root = (FrameworkElement)VisualTreeHelper.GetChild(control, 0);
        return VisualStateManager.GetVisualStateGroups(root).FirstOrDefault(x => x.Name == groupName)?.CurrentState?.Name;
    }

    private static TableViewRow GetRow(TableView tableView, int index)
    {
        return RealizedRows(tableView).First(x => x.Index == index);
    }

    private static List<TableViewRow> RealizedRows(TableView tableView)
    {
        return [.. tableView.FindDescendants().OfType<TableViewRow>().Where(row => row.Index >= 0)];
    }

    private static TableView CreateTableView(int itemCount, bool? indicatorEnabled = null)
    {
        var tableView = new TableView
        {
            Width = 600,
            Height = 400,
            RowHeight = 40,
            AutoGenerateColumns = false,
            SelectionMode = ListViewSelectionMode.Extended
        };

        if (indicatorEnabled is { } enabled)
        {
            tableView.Resources[ResourceKey] = enabled;
        }

        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Name",
            Width = new GridLength(200),
            Binding = new Binding { Path = new PropertyPath(nameof(HostItem.Name)) }
        });

        tableView.ItemsSource = new ObservableCollection<HostItem>(
            Enumerable.Range(0, itemCount).Select(i => new HostItem { Id = i, Name = $"Item {i}" }));

        return tableView;
    }
}
