using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using WinUI.TableView.Extensions;

namespace WinUI.TableView.Tests;

/// <summary>
/// Covers <see cref="TableView.RowItemResolver"/>: the view holds stand-ins, rows show the resolved items.
/// </summary>
[TestClass]
public class TableViewRowItemResolverTests
{
    [UITestMethod]
    public async Task Row_Shows_The_Resolved_Item_And_Keeps_The_View_Item()
    {
        var items = CreateItems(40);
        var tableView = await CreateTableViewAsync(items, useResolver: true);

        var row = await tableView.ScrollRowIntoView(2);

        Assert.IsNotNull(row);
        Assert.AreSame(items[2], row!.Content);
        Assert.IsInstanceOfType<Handle>(row.ViewItem);
        Assert.AreEqual(2, ((Handle)row.ViewItem!).Index);
        Assert.AreEqual("Item2", row.FindDescendants().OfType<TextBlock>().First(x => x.Text.StartsWith("Item")).Text);
    }

    [UITestMethod]
    public async Task Reused_Row_Shows_The_Item_Resolved_For_Its_New_Position()
    {
        var items = CreateItems(400);
        var tableView = await CreateTableViewAsync(items, useResolver: true);

        var row = await tableView.ScrollRowIntoView(350);

        Assert.IsNotNull(row);
        Assert.AreSame(items[350], row!.Content);
        Assert.AreEqual(350, ((Handle)row.ViewItem!).Index);
    }

    [UITestMethod]
    public async Task Without_A_Resolver_The_View_Item_Is_The_Content()
    {
        var items = CreateItems(10);
        var tableView = await CreateTableViewAsync(items, useResolver: false);

        var row = await tableView.ScrollRowIntoView(1);

        Assert.IsNotNull(row);
        Assert.AreSame(items[1], row!.Content);
        Assert.AreSame(items[1], row.ViewItem);
    }

    [UITestMethod]
    public async Task Real_Row_Index_Uses_The_View_Item_While_Grouped()
    {
        var items = CreateItems(6);
        var tableView = await CreateTableViewAsync(items, useResolver: true);
        tableView.ShowRowNumbers = true;

        var collectionView = (CollectionView)tableView.CollectionView;
        collectionView.DefaultGroupState = TableViewGroupState.Expanded;
        collectionView.GroupDescriptions.Add(new GroupDescription(nameof(Handle.Category)));
        await Task.Yield();

        // Collapsing "A" hides its two items, so display index 0 becomes the first item of "B".
        var groupA = collectionView.CollectionGroups!.Cast<CollectionViewGroup>()
            .Select(x => (TableViewGroupInfo)x.Group!).First(x => Equals(x.Key, "A"));
        groupA.IsExpanded = false;

        var row = await tableView.ScrollRowIntoView(0);

        Assert.IsNotNull(row);
        Assert.AreSame(items[2], row!.Content);
        Assert.AreEqual(3, row.RowNumber);
    }

    [UITestMethod]
    public void A_Stand_In_Whose_Item_Is_Gone_Leaves_A_Filtered_View_When_It_Is_Removed()
    {
        var handles = new ObservableCollection<object>(Enumerable.Range(0, 4).Select(index => new Handle { Index = index }));
        var tableView = new TableView { AutoGenerateColumns = false };
        tableView.RowItemResolver = item => item is Handle { Index: >= 0 } ? item : null;
        tableView.ItemsSource = handles;
        tableView.FilterDescriptions.Add(new FilterDescription(null, item => item is Handle { Index: >= 0 and not 1 }));
        var shown = (Handle)handles[2];
        var hidden = (Handle)handles[1];

        Assert.AreEqual(3, tableView.Items.Count);

        // Its item is gone before the view hears of the removal, so the filter can no longer be asked.
        shown.Index = -1;
        handles.Remove(shown);

        Assert.AreEqual(2, tableView.Items.Count);
        Assert.IsFalse(tableView.Items.Contains(shown));

        hidden.Index = -1;
        handles.Remove(hidden);

        Assert.AreEqual(2, tableView.Items.Count);
    }

    private static async Task<TableView> CreateTableViewAsync(Item[] items, bool useResolver)
    {
        var tableView = new TableView { AutoGenerateColumns = false, Height = 300 };

        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Name",
            Binding = new Binding { Path = new PropertyPath(nameof(Item.Name)) }
        });

        if (useResolver)
        {
            tableView.RowItemResolver = item => item is Handle handle ? items[handle.Index] : item;
            tableView.ItemsSource = items.Select((item, index) => new Handle { Index = index, Category = item.Category }).ToList();
        }
        else
        {
            tableView.ItemsSource = items;
        }

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);

        return tableView;
    }

    private static Item[] CreateItems(int count)
    {
        var categories = new[] { "A", "B", "C" };

        return [.. Enumerable.Range(0, count).Select(i => new Item { Name = $"Item{i}", Category = categories[i * 3 / count] })];
    }

    private sealed partial class Item
    {
        public string Name { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;
    }

    private sealed class Handle
    {
        public int Index { get; set; }

        public string Category { get; set; } = string.Empty;
    }
}
