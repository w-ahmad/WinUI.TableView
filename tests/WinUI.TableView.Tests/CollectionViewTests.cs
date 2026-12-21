using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Collections;
using WinUI.TableView;
using WinUI.TableView.Helpers;

namespace WinUI.TableView.Tests;

[TestClass]
public class CollectionViewTests
{
    [UITestMethod]
    public void DataView_AddRemoveClearAndReplaceSource()
    {
        using var table = new DataTable();
        table.Columns.Add("Value", typeof(int));
        table.Rows.Add(1);
        var source = table.DefaultView;
        var view = new CollectionView(source);
        var original = source[0];
        table.Rows.Add(2);
        Assert.AreEqual(2, view.Count);
        Assert.AreSame(original, view[0]);
        Assert.AreSame(source[1], view[1]);
        table.Rows.RemoveAt(0);
        Assert.AreEqual(1, view.Count);
        Assert.AreSame(source[0], view[0]);
        table.Clear();
        Assert.AreEqual(0, view.Count);
        view.Source = new ObservableCollection<object>();
        table.Rows.Add(3);
        Assert.AreEqual(0, view.Count);
    }

    [UITestMethod]
    public void DataView_EditAndSortedMoveKeepsRowsCurrent()
    {
        using var table = new DataTable();
        table.Columns.Add("Value", typeof(int));
        table.Rows.Add(1);
        table.Rows.Add(2);
        var source = table.DefaultView;
        source.Sort = "Value";
        var view = new CollectionView(source);
        var row = source[0];
        row["Value"] = 3;
        Assert.AreEqual(2, view.Count);
        Assert.AreSame(source[0], view[0]);
        Assert.AreSame(row, view[1]);
    }

    [UITestMethod]
    public void BindingList_ReplacementAndRemovalTrackNewItem()
    {
        var original = new TestItem { Value = 1 };
        var replacement = new TestItem { Value = 2 };
        var source = new BindingList<TestItem> { original };
        var view = new CollectionView(source);
        var changes = 0;
        view.ItemPropertyChanged += (_, _) => changes++;

        source[0] = replacement;
        Assert.AreSame(replacement, view[0]);
        original.Value = 3;
        Assert.AreEqual(0, changes);
        replacement.Value = 4;
        Assert.AreEqual(1, changes);
        source.RemoveAt(0);
        Assert.AreEqual(0, view.Count);
        replacement.Value = 5;
        Assert.AreEqual(1, changes);
    }

    [UITestMethod]
    public void DataView_DetachAndReattachObservesSubsequentChanges()
    {
        using var table = new DataTable();
        table.Columns.Add("Value", typeof(int));
        table.Rows.Add(1);
        var view = new CollectionView(table.DefaultView);
        view.DetachFromSource();
        table.Rows.Add(2);
        Assert.AreEqual(1, view.Count);
        view.AttachToSource();
        Assert.AreEqual(2, view.Count);
        table.Rows.RemoveAt(0);
        Assert.AreEqual(1, view.Count);
        Assert.AreSame(table.DefaultView[0], view[0]);
    }

    [UITestMethod]
    public void Initializes_With_Source()
    {
        var src = CreateItems(5);
        var view = new CollectionView(src);
        Assert.AreEqual(src.Count, view.Count);
        foreach (var item in src)
        {
            Assert.IsTrue(view.Contains(item));
        }
    }

    [UITestMethod]
    public void Initializes_With_Pre_Sorted_Source()
    {
        var src = CreateItems(6).OrderBy(x => x.Value).ToList();
        var view = new CollectionView(src);
        Assert.AreEqual(src.Count, view.Count);
        var orderedValues = view.Select(i => ((TestItem)i).Value).ToArray();
        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6 }, orderedValues);
    }

    [UITestMethod]
    public void Filter_Description_Filters_Items()
    {
        var src = CreateItems(6);
        var view = new CollectionView(src);
        view.FilterDescriptions.Add(FilterByValueGreaterThan(3));
        Assert.AreEqual(3, view.Count);
        foreach (var item in view)
        {
            Assert.IsTrue(((TestItem)item).Value > 3);
        }
    }

    [UITestMethod]
    public void Sorting_Description_Sorts_Items()
    {
        var src = CreateItems(4);
        var view = new CollectionView(src);
        view.SortDescriptions.Add(SortByValueAscending());
        var orderedValues = view.Select(i => ((TestItem)i).Value).ToArray();
        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, orderedValues);
    }

    [UITestMethod]
    public void LiveShaping_Reacts_To_Property_Changes_Filter()
    {
        var src = CreateItems(3);
        var view = new CollectionView(src, liveShapingEnabled: true);
        view.FilterDescriptions.Add(FilterByValueGreaterThan(1)); // keep Value > 1

        Assert.AreEqual(2, view.Count);

        var item0 = src[0];
        item0.Value = 1;
        Assert.IsFalse(view.Contains(item0));

        var item2 = src[2];
        item2.Value = 2;
        Assert.IsTrue(view.Contains(item2));
    }

    [UITestMethod]
    public void DeferredChange_Of_An_Item_Removed_Meanwhile_Does_Not_Add_It()
    {
        var src = CreateItems(3); // Values: 3,2,1
        var view = new CollectionView(src, liveShapingEnabled: true);
        view.FilterDescriptions.Add(FilterByValueGreaterThan(1));
        var filteredOut = src[2];

        view.DeferItemChanges();
        filteredOut.Value = 5;
        src.Remove(filteredOut);
        view.ApplyDeferredItemChanges();

        Assert.AreEqual(2, view.Count);
        Assert.IsFalse(view.Contains(filteredOut));
    }

    [UITestMethod]
    public void LiveShaping_Reacts_To_Property_Changes_Sort()
    {
        var src = CreateItems(3); // Values: 3,2,1
        var view = new CollectionView(src, liveShapingEnabled: true);
        view.SortDescriptions.Add(SortByValueAscending());
        var valuesBefore = view.Select(i => ((TestItem)i).Value).ToArray();
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, valuesBefore);

        var item0 = src[0];
        item0.Value = 0;
        var valuesAfter = view.Select(i => ((TestItem)i).Value).ToArray();
        CollectionAssert.AreEqual(new[] { 0, 1, 2 }, valuesAfter);
    }

    [TestMethod]
    public void Add_Remove_Operations_Update_View_With_Filter()
    {
        var src = CreateItems(0);
        var view = new CollectionView(src);
        view.FilterDescriptions.Add(FilterByValueGreaterThan(5));

        var a = new TestItem { Id = 1, Name = "A", Value = 10 };
        var b = new TestItem { Id = 2, Name = "B", Value = 3 };

        src.Add(a); // passes filter
        src.Add(b); // filtered out
        Assert.IsTrue(view.Contains(a));
        Assert.IsFalse(view.Contains(b));

        src.Remove(a);
        Assert.IsFalse(view.Contains(a));
    }

    [UITestMethod]
    public void Current_Item_Navigation_Works()
    {
        var src = CreateItems(3);
        var view = new CollectionView(src);

        Assert.IsTrue(view.MoveCurrentToFirst());
        Assert.IsTrue(Equals(view.CurrentItem, src[0]));

        Assert.IsTrue(view.MoveCurrentToNext());
        Assert.IsTrue(Equals(view.CurrentItem, src[1]));

        Assert.IsTrue(view.MoveCurrentToLast());
        Assert.IsTrue(Equals(view.CurrentItem, src[2]));

        Assert.IsTrue(view.MoveCurrentToPrevious());
        Assert.IsTrue(Equals(view.CurrentItem, src[1]));

        Assert.IsTrue(view.MoveCurrentTo(src[0]));
        Assert.IsTrue(Equals(view.CurrentItem, src[0]));
    }

    [UITestMethod]
    public void Refresh_Methods_Rebuild_View()
    {
        var src = CreateItems(4);
        var view = new CollectionView(src);
        view.FilterDescriptions.Add(FilterByValueGreaterThan(2));
        view.RefreshFilter();
        foreach (var item in view)
        {
            Assert.IsTrue(((TestItem)item).Value > 2);
        }

        view.SortDescriptions.Add(SortByNameDescending());
        view.RefreshSorting();
        var names = view.Select(i => ((TestItem)i).Name).ToArray();
        var expected = names.OrderByDescending(n => n).ToArray();
        CollectionAssert.AreEqual(expected, names);

        src.Add(new TestItem { Id = 99, Name = "ZZ", Value = 100 });
        Assert.IsTrue(view.Contains(src[4]));
    }

    [UITestMethod]
    public void Insert_RemoveAt_Use_View_Indexing()
    {
        var src = CreateItems(3);
        var view = new CollectionView(src);
        view.Insert(1, new TestItem { Id = 10, Name = "X", Value = 50 });
        Assert.AreEqual(4, src.Count);
        Assert.AreEqual(4, view.Count);

        var itemAt1 = view.ElementAt(1);
        view.RemoveAt(1);
        Assert.IsFalse(src.Contains(itemAt1));
        Assert.IsFalse(view.Contains(itemAt1));
    }

    [UITestMethod]
    public void Compare_Uses_SortDescriptions()
    {
        var sd = SortByValueAscending();
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 5 },
            new() { Id = 2, Name = "B", Value = 3 },
        };
        var view = new CollectionView(src);
        view.SortDescriptions.Add(sd);

        var cmp = view.Compare(src[0], src[1]);
        Assert.IsTrue(cmp > 0);
    }

    [UITestMethod]
    public void LiveShaping_Disabled_Ignores_Property_Changes()
    {
        var src = CreateItems(4);
        var view = new CollectionView(src, liveShapingEnabled: false);
        view.FilterDescriptions.Add(FilterByValueGreaterThan(2));
        // With live shaping disabled, changing Value should not trigger view update automatically
        Assert.AreEqual(2, view.Count);
        var first = src[0];
        first.Value = 1; // would fail filter if live shaping was enabled
        Assert.IsTrue(view.Contains(first)); // still there
        view.RefreshFilter();
        Assert.IsFalse(view.Contains(first));
    }

    [UITestMethod]
    public void Multi_Sort_Tie_Breaking_Works()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "Beta", Value = 10 },
            new() { Id = 2, Name = "Alpha", Value = 10 },
            new() { Id = 3, Name = "Gamma", Value = 5 },
        };
        var view = new CollectionView(src);
        view.SortDescriptions.Add(new SortDescription(nameof(TestItem.Value), SortDirection.Ascending));
        view.SortDescriptions.Add(new SortDescription(nameof(TestItem.Name), SortDirection.Descending));

        var names = view.Select(i => ((TestItem)i).Name).ToArray();
        // Value ascending puts Gamma (5) first, then Value=10 items with Name descending: Beta, Alpha
        CollectionAssert.AreEqual(new[] { "Gamma", "Beta", "Alpha" }, names);
    }

    [UITestMethod]
    public void Sorting_Reads_Each_Item_Value_Once()
    {
        var src = CreateItems(1000);
        var view = new CollectionView(src);
        var reads = 0;

        view.SortDescriptions.Add(new SortDescription(null, valueDelegate: item => { reads++; return ((TestItem)item!).Value; }));

        Assert.AreEqual(1000, reads);
        CollectionAssert.AreEqual(Enumerable.Range(1, 1000).ToArray(), view.Select(i => ((TestItem)i).Value).ToArray());

        reads = 0;
        view.Refresh();

        Assert.AreEqual(1000, reads);
    }

    [UITestMethod]
    public void Sorting_Reads_Later_Values_Only_For_Ties()
    {
        var src = new ObservableCollection<TestItem>();
        for (var i = 0; i < 1000; i++)
        {
            // Only the items with Value 0 tie on the first description.
            src.Add(new TestItem { Id = i, Name = $"Item{999 - i:D3}", Value = i < 10 ? 0 : i });
        }

        var view = new CollectionView(src);
        var secondReads = 0;

        using (view.DeferRefresh())
        {
            view.SortDescriptions.Add(SortByValueAscending());
            view.SortDescriptions.Add(new SortDescription(null, valueDelegate: item => { secondReads++; return ((TestItem)item!).Name; }));
        }

        Assert.AreEqual(10, secondReads);
        CollectionAssert.AreEqual(Enumerable.Range(0, 10).Reverse().ToArray(), view.Take(10).Select(i => ((TestItem)i).Id).ToArray());
    }

    [UITestMethod]
    public void Sorting_Orders_Equal_Items_As_A_Plain_Sort_Does()
    {
        var src = new ObservableCollection<TestItem>();
        for (var i = 0; i < 5000; i++)
        {
            src.Add(new TestItem { Id = i, Name = $"Item{i}", Value = i * 7919 % 13 });
        }

        var view = new CollectionView(src);
        view.SortDescriptions.Add(SortByValueAscending());

        var expected = src.Cast<object?>().ToList();
        expected.Sort(view);

        CollectionAssert.AreEqual(expected.Select(i => ((TestItem)i!).Id).ToArray(), view.Select(i => ((TestItem)i).Id).ToArray());
    }

    [UITestMethod]
    public void Sorting_By_Two_Descriptions_Orders_Items_As_A_Plain_Sort_Does()
    {
        AssertSortsAsAPlainSortDoes(
            CreateItemsWithEqualValues(),
            item => (item.Value, item.Name),
            SortByValueAscending(),
            SortByNameDescending());
    }

    [UITestMethod]
    public void Sorting_Wraps_A_Failing_Value_Read_Like_A_Failing_Comparison()
    {
        var view = new CollectionView(CreateItems(3));

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            view.SortDescriptions.Add(new SortDescription(null, valueDelegate: _ => throw new FormatException())));
    }

    [UITestMethod]
    public void Sorting_Wraps_A_Failing_Later_Value_Read_Like_A_Failing_Comparison()
    {
        var src = CreateItems(3);
        foreach (var item in src) item.Value = 1;
        var view = new CollectionView(src);
        view.SortDescriptions.Add(SortByValueAscending());

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            view.SortDescriptions.Add(new SortDescription(null, valueDelegate: _ => throw new FormatException())));
    }

    [UITestMethod]
    public void Sorting_Descending_Orders_Equal_Items_As_A_Plain_Sort_Does()
    {
        AssertSortsAsAPlainSortDoes(CreateItemsWithEqualValues(), item => item.Id, new SortDescription(nameof(TestItem.Value), SortDirection.Descending));
    }

    [UITestMethod]
    public void Sorting_By_Three_Descriptions_Orders_Items_As_A_Plain_Sort_Does()
    {
        AssertSortsAsAPlainSortDoes(
            CreateItemsWithEqualValues(),
            item => (item.Value, item.Name, item.Id % 5),
            new SortDescription(nameof(TestItem.Value), SortDirection.Descending),
            new SortDescription(nameof(TestItem.Name), SortDirection.Ascending),
            new SortDescription(null, SortDirection.Descending, valueDelegate: item => ((TestItem)item!).Id % 5));
    }

    [UITestMethod]
    public void Sorting_With_Null_Values_Orders_Items_As_A_Plain_Sort_Does()
    {
        var src = CreateItemsWithEqualValues();
        for (var i = 0; i < src.Count; i += 4)
        {
            src[i].Name = null!;
        }

        var view = AssertSortsAsAPlainSortDoes(src, item => item.Id, SortByNameDescending());
        Assert.IsNull(((TestItem)view[^1]).Name);

        view = AssertSortsAsAPlainSortDoes(src, item => (item.Value, item.Name), SortByValueAscending(), new SortDescription(nameof(TestItem.Name), SortDirection.Ascending));
        Assert.IsNull(((TestItem)view[0]).Name);
    }

    [UITestMethod]
    public void Sorting_With_A_Comparer_Orders_Items_As_A_Plain_Sort_Does()
    {
        var src = CreateItemsWithEqualValues();
        foreach (var item in src)
        {
            item.Name = item.Id % 2 == 0 ? item.Name.ToUpperInvariant() : item.Name;
        }

        var byName = new SortDescription(nameof(TestItem.Name), SortDirection.Ascending, StringComparer.OrdinalIgnoreCase);
        var view = AssertSortsAsAPlainSortDoes(src, item => item.Id, byName);
        var names = view.Select(i => ((TestItem)i).Name).ToArray();

        CollectionAssert.AreEqual(
            names.Select(n => n.ToUpperInvariant()).OrderBy(n => n, StringComparer.Ordinal).ToArray(),
            names.Select(n => n.ToUpperInvariant()).ToArray());
        AssertSortsAsAPlainSortDoes(src, item => (item.Value, item.Name.ToUpperInvariant()), SortByValueAscending(), byName);
    }

    [UITestMethod]
    public void Sorting_A_Grouped_View_Orders_Each_Group_As_A_Plain_Sort_Does()
    {
        var src = CreateItemsWithEqualValues();
        var view = new CollectionView(src) { DefaultGroupState = TableViewGroupState.Expanded };

        using (view.DeferRefresh())
        {
            view.GroupDescriptions.Add(GroupByValue());
            view.SortDescriptions.Add(SortByNameDescending());
            view.SortDescriptions.Add(new SortDescription(null, valueDelegate: item => ((TestItem)item!).Id % 5));
        }

        var expected = src.Cast<object?>().ToList();
        expected.Sort(view);

        Assert.AreEqual(13, view.CollectionGroups!.Count);

        foreach (var group in view.CollectionGroups.Cast<CollectionViewGroup>())
        {
            var key = (int)((TableViewGroupInfo)group.Group!).Key!;

            CollectionAssert.AreEqual(
                expected.Cast<TestItem>().Where(i => i.Value == key).Select(i => (i.Name, i.Id % 5)).ToArray(),
                group.GroupItems!.Cast<TestItem>().Select(i => (i.Name, i.Id % 5)).ToArray());
        }
    }

    private static ObservableCollection<TestItem> CreateItemsWithEqualValues()
    {
        var src = new ObservableCollection<TestItem>();
        for (var i = 0; i < 5000; i++)
        {
            src.Add(new TestItem { Id = i, Name = $"Item{i % 3}", Value = i * 7919 % 13 });
        }

        return src;
    }

    // Items equal by every description may be ordered differently, so sortKey is what must match.
    private static CollectionView AssertSortsAsAPlainSortDoes<T>(ObservableCollection<TestItem> src, Func<TestItem, T> sortKey, params SortDescription[] descriptions)
    {
        var view = new CollectionView(src);

        using (view.DeferRefresh())
        {
            foreach (var description in descriptions)
            {
                view.SortDescriptions.Add(description);
            }
        }

        var expected = src.Cast<object?>().ToList();
        expected.Sort(view);

        CollectionAssert.AreEqual(expected.Cast<TestItem>().Select(sortKey).ToArray(), view.Cast<TestItem>().Select(sortKey).ToArray());
        CollectionAssert.AreEquivalent(src, view.Cast<TestItem>().ToArray());

        return view;
    }

    [UITestMethod]
    public void Filter_With_PropertyName_Only_Responds_To_Relevant_Changes()
    {
        var src = CreateItems(3);
        var view = new CollectionView(src, liveShapingEnabled: true);
        // Filter applies only when Value changes
        view.FilterDescriptions.Add(new FilterDescription(nameof(TestItem.Value), item => item is TestItem ti && ti.Value >= 2));
        Assert.AreEqual(2, view.Count);

        var item1 = src[1]; // Value=2
        item1.Name = "Changed"; // irrelevant change
        Assert.IsTrue(view.Contains(item1));

        item1.Value = 1; // relevant change, should drop
        Assert.IsFalse(view.Contains(item1));
    }

    [UITestMethod]
    public void Source_Move_Replace_Reset_Are_Handled()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 0, Name = "A", Value = 3 },
            new() { Id = 1, Name = "B", Value = 2 },
            new() { Id = 2, Name = "C", Value = 1 },
        };
        var view = new CollectionView(src);

        // Move last to first
        src.Move(2, 0);
        CollectionAssert.AreEqual(new[] { 1, 3, 2 }, view.Select(x => ((TestItem)x).Value).ToArray());

        // Replace at index 1
        var replacement = new TestItem { Id = 99, Name = "Z", Value = 99 };
        src[1] = replacement;
        Assert.AreEqual(replacement, view.ElementAt(1));

        // Reset
        src.Clear();
        Assert.AreEqual(0, view.Count);
    }

    [UITestMethod]
    public void CurrentPosition_Adjusts_On_Insert_Remove_Before_Current()
    {
        var src = CreateItems(4);
        var view = new CollectionView(src);
        Assert.IsTrue(view.MoveCurrentToPosition(2));
        var cur = view.CurrentItem;
        Assert.AreEqual(src[2], cur);

        // Insert before current
        view.Insert(1, new TestItem { Id = 10, Name = "X", Value = 50 });
        Assert.AreEqual(3, view.CurrentPosition);
        Assert.AreEqual(cur, view.CurrentItem);

        // Remove before current
        view.RemoveAt(1);
        Assert.AreEqual(2, view.CurrentPosition);
        Assert.AreEqual(cur, view.CurrentItem);
    }

    [UITestMethod]
    public void Duplicates_Are_Supported_And_Filtered_Individually()
    {
        var a = new TestItem { Id = 1, Name = "Dup", Value = 5 };
        var src = new ObservableCollection<TestItem> { a, a, new() { Id = 2, Name = "Other", Value = 1 } };
        var view = new CollectionView(src);
        view.FilterDescriptions.Add(FilterByValueGreaterThan(2));
        Assert.AreEqual(2, view.Count);
        a.Value = 1; // drops both duplicates
        Assert.AreEqual(0, view.Count);
    }

    [UITestMethod]
    public void Empty_Source_Produces_Empty_View()
    {
        var src = new ObservableCollection<TestItem>();
        var view = new CollectionView(src);
        Assert.AreEqual(0, view.Count);
        view.FilterDescriptions.Add(FilterByValueGreaterThan(0));
        view.Refresh();
        Assert.AreEqual(0, view.Count);
    }

    [UITestMethod]
    public void Single_Group_Description_Groups_Items()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
            new() { Id = 3, Name = "C", Value = 1 },
            new() { Id = 4, Name = "D", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        Assert.AreEqual(2, view.CollectionGroups!.Count);

        var group1 = (CollectionViewGroup)view.CollectionGroups[0];
        var group2 = (CollectionViewGroup)view.CollectionGroups[1];
        Assert.AreEqual(1, ((TableViewGroupInfo)group1.Group!).Key);
        Assert.AreEqual(2, ((TableViewGroupInfo)group2.Group!).Key);
        CollectionAssert.AreEqual(new[] { "A", "C" }, group1.GroupItems!.Select(i => ((TestItem)i!).Name).ToArray());
        CollectionAssert.AreEqual(new[] { "B", "D" }, group2.GroupItems!.Select(i => ((TestItem)i!).Name).ToArray());

        // The flat view is pruned/reordered to match what's currently visible - with everything expanded,
        // that's every item, flattened in group order (Value=1's A, C, then Value=2's B, D), not source order.
        CollectionAssert.AreEqual(new[] { "A", "C", "B", "D" }, view.Select(i => ((TestItem)i).Name).ToArray());
    }

    [UITestMethod]
    public void Multi_Level_Group_Descriptions_Create_Nested_Flattened_Groups()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
            new() { Id = 3, Name = "C", Value = 1 },
            new() { Id = 4, Name = "D", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());
        view.GroupDescriptions.Add(GroupByName());

        // Depth-first flattened order: Value-1 (parent, empty), Name-A (leaf), Name-C (leaf),
        // Value-2 (parent, empty), Name-B (leaf), Name-D (leaf).
        Assert.AreEqual(6, view.CollectionGroups!.Count);

        var parent1 = (CollectionViewGroup)view.CollectionGroups[0];
        Assert.AreEqual(1, ((TableViewGroupInfo)parent1.Group!).Key);
        Assert.AreEqual(0, parent1.GroupItems!.Count);

        var leafA = (CollectionViewGroup)view.CollectionGroups[1];
        Assert.AreEqual("A", ((TableViewGroupInfo)leafA.Group!).Key);
        CollectionAssert.AreEqual(new[] { "A" }, leafA.GroupItems!.Select(i => ((TestItem)i!).Name).ToArray());

        var leafC = (CollectionViewGroup)view.CollectionGroups[2];
        Assert.AreEqual("C", ((TableViewGroupInfo)leafC.Group!).Key);

        var parent2 = (CollectionViewGroup)view.CollectionGroups[3];
        Assert.AreEqual(2, ((TableViewGroupInfo)parent2.Group!).Key);
        Assert.AreEqual(0, parent2.GroupItems!.Count);

        var leafB = (CollectionViewGroup)view.CollectionGroups[4];
        Assert.AreEqual("B", ((TableViewGroupInfo)leafB.Group!).Key);

        var leafD = (CollectionViewGroup)view.CollectionGroups[5];
        Assert.AreEqual("D", ((TableViewGroupInfo)leafD.Group!).Key);

        // With everything expanded, the flat view holds every item flattened in depth-first group order.
        CollectionAssert.AreEqual(new[] { "A", "C", "B", "D" }, view.Select(i => ((TestItem)i).Name).ToArray());
    }

    [UITestMethod]
    public void Group_Descriptions_Direct_Add_Without_Deferral_Updates_Groups()
    {
        var src = CreateItems(4); // Values: 4,3,2,1
        var view = new CollectionView(src);

        // Adding directly (no DeferRefresh) must still rebuild CollectionGroups.
        view.GroupDescriptions.Add(GroupByValue());

        Assert.AreEqual(4, view.CollectionGroups!.Count);
    }

    [UITestMethod]
    public void Default_Group_State_Collapsed_Starts_Groups_Collapsed()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Collapsed;
        view.GroupDescriptions.Add(GroupByValue());

        Assert.AreEqual(2, view.CollectionGroups!.Count);
        var group1 = (CollectionViewGroup)view.CollectionGroups[0];
        Assert.IsFalse(((TableViewGroupInfo)group1.Group!).IsExpanded);
        Assert.AreEqual(0, group1.GroupItems!.Count); // Collapsed - no items surfaced through this group.
        Assert.AreEqual(0, view.Count); // Both groups collapsed - nothing is currently visible.
    }

    [UITestMethod]
    public void Changing_Default_Group_State_Reapplies_To_Non_Overridden_Groups()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
        };
        var view = new CollectionView(src);
        view.GroupDescriptions.Add(GroupByValue()); // CollectionView's own default is Collapsed.

        Assert.IsTrue(view.CollectionGroups!.Cast<CollectionViewGroup>().All(g => g.GroupItems!.Count == 0));

        view.DefaultGroupState = TableViewGroupState.Expanded;

        Assert.IsTrue(view.CollectionGroups!.Cast<CollectionViewGroup>().All(g => g.GroupItems!.Count == 1));
        Assert.AreEqual(2, view.Count); // Both groups are now expanded, so both items are visible.
    }

    [UITestMethod]
    public void Explicitly_Toggled_Group_Ignores_Later_Default_State_Changes()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
        };
        var view = new CollectionView(src);
        view.GroupDescriptions.Add(GroupByValue()); // Both groups start collapsed.

        ToggleGroup((CollectionViewGroup)view.CollectionGroups![0]); // Explicitly expand just this one.
        Assert.AreEqual(1, ((CollectionViewGroup)view.CollectionGroups![0]).GroupItems!.Count);
        Assert.AreEqual(0, ((CollectionViewGroup)view.CollectionGroups![1]).GroupItems!.Count);

        view.DefaultGroupState = TableViewGroupState.Expanded; // Both groups now show.
        Assert.AreEqual(1, ((CollectionViewGroup)view.CollectionGroups![0]).GroupItems!.Count);
        Assert.AreEqual(1, ((CollectionViewGroup)view.CollectionGroups![1]).GroupItems!.Count);

        view.DefaultGroupState = TableViewGroupState.Collapsed; // The explicitly-expanded group stays expanded.
        Assert.AreEqual(1, ((CollectionViewGroup)view.CollectionGroups![0]).GroupItems!.Count);
        Assert.AreEqual(0, ((CollectionViewGroup)view.CollectionGroups![1]).GroupItems!.Count);
    }

    [UITestMethod]
    public void Ungrouping_And_Regrouping_Does_Not_Resurrect_Prior_Expanded_State()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
        };
        var view = new CollectionView(src); // Default group state is Collapsed.
        var firstGrouping = GroupByValue();
        view.GroupDescriptions.Add(firstGrouping);

        ToggleGroup((CollectionViewGroup)view.CollectionGroups![0]); // Explicitly expand just this one.
        Assert.AreEqual(1, ((CollectionViewGroup)view.CollectionGroups![0]).GroupItems!.Count);

        view.GroupDescriptions.Remove(firstGrouping); // Ungroup.

        // Re-group: a brand new GroupDescription instance, exactly like the ColumnGroupDescription
        // TableViewColumnHeader.Group() creates when a column is grouped again after being ungrouped.
        view.GroupDescriptions.Add(GroupByValue());

        // The prior expand override must not resurrect under the new GroupDescription instance - both
        // groups should start at the (still Collapsed) default again, not "remember" the old expand state.
        Assert.IsTrue(view.CollectionGroups!.Cast<CollectionViewGroup>().All(g => g.GroupItems!.Count == 0));
    }

    [UITestMethod]
    public void Collapsing_A_Leaf_Group_Hides_Its_Items()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
            new() { Id = 3, Name = "C", Value = 1 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        ToggleGroup((CollectionViewGroup)view.CollectionGroups![0]);

        // ToggleGroup rebuilds CollectionGroups, so re-fetch rather than reuse the pre-toggle instance.
        var group1 = (CollectionViewGroup)view.CollectionGroups![0];
        Assert.AreEqual(0, group1.GroupItems!.Count); // Collapsed - no items surfaced through this group.
        Assert.AreEqual(1, view.Count); // Only the still-expanded Value=2 group's item ("B") is visible.

        ToggleGroup((CollectionViewGroup)view.CollectionGroups![0]);
        group1 = (CollectionViewGroup)view.CollectionGroups![0];
        Assert.AreEqual(2, group1.GroupItems!.Count); // Re-expanded - both Value=1 items surfaced again.
        Assert.AreEqual(3, view.Count); // Both groups now expanded - everything is visible again.
    }

    [UITestMethod]
    public void IndexOfSourceItem_ReturnsSourcePosition_WhenGroupingReordersTheView()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
            new() { Id = 3, Name = "C", Value = 1 },
            new() { Id = 4, Name = "D", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        // Grouped/flattened view order is A, C, B, D (see Single_Group_Description_Groups_Items) - source
        // order is A, B, C, D. IndexOfSourceItem must report the latter given each item's position in the
        // former, i.e. the real, ungrouped position - not just echo the viewIndex it was passed.
        Assert.AreEqual(0, view.IndexOfSourceItem(src[0], viewIndex: 0)); // A: view 0 -> source 0.
        Assert.AreEqual(2, view.IndexOfSourceItem(src[2], viewIndex: 1)); // C: view 1 -> source 2.
        Assert.AreEqual(1, view.IndexOfSourceItem(src[1], viewIndex: 2)); // B: view 2 -> source 1.
        Assert.AreEqual(3, view.IndexOfSourceItem(src[3], viewIndex: 3)); // D: view 3 -> source 3.
    }

    [UITestMethod]
    public void IndexOfSourceItem_StaysCorrect_ForItemsStillVisibleAfterACollapse()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
            new() { Id = 3, Name = "C", Value = 1 },
            new() { Id = 4, Name = "D", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        ToggleGroup((CollectionViewGroup)view.CollectionGroups![0]); // Collapse the Value=1 group (A, C).

        // B and D are still visible, now at view indices 0 and 1 - their real (source) position must still
        // resolve correctly relative to their new view position.
        Assert.AreEqual(1, view.IndexOfSourceItem(src[1], viewIndex: 0)); // B: view 0 -> source 1.
        Assert.AreEqual(3, view.IndexOfSourceItem(src[3], viewIndex: 1)); // D: view 1 -> source 3.
    }

    [UITestMethod]
    public void IndexOfSourceItem_DistinctInstancesThatCompareEqual_ResolveToTheirOwnPosition()
    {
        // Two distinct instances that are Equals by value - List<T>.IndexOf (value equality) would resolve
        // both to the first occurrence's index; IndexOfSourceItem must disambiguate by reference instead.
        var a = new EqualByKeyItem(1);
        var b = new EqualByKeyItem(1);
        var src = new ObservableCollection<EqualByKeyItem> { a, b };
        var view = new CollectionView(src);

        Assert.AreEqual(a, b); // Sanity check: the record's generated Equals treats them as equal.
        Assert.AreEqual(0, view.IndexOfSourceItem(a, viewIndex: 0));
        Assert.AreEqual(1, view.IndexOfSourceItem(b, viewIndex: 1));
    }

    [UITestMethod]
    public void IndexOfSourceItem_SameInstanceRepeatedTwice_ResolvesEachOccurrenceSeparately()
    {
        var a = new TestItem { Id = 1, Name = "Dup", Value = 5 };
        var src = new ObservableCollection<TestItem> { a, a };
        var view = new CollectionView(src);

        Assert.AreEqual(0, view.IndexOfSourceItem(a, viewIndex: 0)); // The first occurrence.
        Assert.AreEqual(1, view.IndexOfSourceItem(a, viewIndex: 1)); // The second occurrence - not the first's index again.
    }

    [UITestMethod]
    public void IndexOfSourceItem_Returns_Negative_One_For_Null_Item_Or_Invalid_ViewIndex()
    {
        var src = CreateItems(2);
        var view = new CollectionView(src);

        Assert.AreEqual(-1, view.IndexOfSourceItem(null, viewIndex: 0));
        Assert.AreEqual(-1, view.IndexOfSourceItem(src[0], viewIndex: -1));
        Assert.AreEqual(-1, view.IndexOfSourceItem(src[0], viewIndex: 99)); // Out of range for the view.
    }

    private sealed record EqualByKeyItem(int Key);

    [UITestMethod]
    public void Collapsing_A_Parent_Group_Hides_Descendant_Subgroups_And_Items()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
            new() { Id = 3, Name = "C", Value = 1 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());
        view.GroupDescriptions.Add(GroupByName());

        // Flattened order: Value-1 (parent), Name-A (leaf), Name-C (leaf), Value-2 (parent), Name-B (leaf).
        Assert.AreEqual(5, view.CollectionGroups!.Count);

        var parent1 = (CollectionViewGroup)view.CollectionGroups[0];
        ToggleGroup(parent1);

        // Collapsing the parent removes its subgroup headers entirely, not just their items.
        Assert.AreEqual(3, view.CollectionGroups!.Count);
        Assert.AreEqual(1, view.Count); // Only Value=2's "B" remains visible - Value=1's subtree is hidden.

        var remainingLeaf = (CollectionViewGroup)view.CollectionGroups[2];
        Assert.AreEqual("B", ((TableViewGroupInfo)remainingLeaf.Group!).Key);
        CollectionAssert.AreEqual(new[] { "B" }, remainingLeaf.GroupItems!.Select(i => ((TestItem)i!).Name).ToArray());
    }

    [UITestMethod]
    public void Collapsed_State_Survives_A_Rebuild_Triggered_By_Something_Else()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        var group1 = (CollectionViewGroup)view.CollectionGroups![0];
        ToggleGroup(group1);
        group1 = (CollectionViewGroup)view.CollectionGroups![0];
        Assert.AreEqual(0, group1.GroupItems!.Count);

        // Adding a single item goes through HandleItemAdded (not HandleSourceChanged), which rebuilds
        // CollectionGroups via HandleGroupChanged and so constructs brand new TableViewGroupInfo
        // instances - the collapsed state must still stick.
        src.Add(new TestItem { Id = 3, Name = "E", Value = 1 });

        // Still collapsed - the new Value=1 item stays hidden too, even under a brand new
        // TableViewGroupInfo instance for the (still collapsed) Value=1 group.
        group1 = (CollectionViewGroup)view.CollectionGroups![0];
        Assert.AreEqual(0, group1.GroupItems!.Count);
        Assert.AreEqual(1, view.Count); // Only Value=2's "B" is visible - Value=1's group (A, E) stays collapsed.
    }

    [UITestMethod]
    public void Adding_An_Item_Places_It_In_Its_Existing_Group()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        src.Add(new TestItem { Id = 3, Name = "C", Value = 1 }); // Joins the existing Value=1 group.

        Assert.AreEqual(2, view.CollectionGroups!.Count); // Still just two groups - no new one created.
        var group1 = (CollectionViewGroup)view.CollectionGroups[0];
        CollectionAssert.AreEqual(new[] { "A", "C" }, group1.GroupItems!.Select(i => ((TestItem)i!).Name).ToArray());
        Assert.AreEqual(2, ((TableViewGroupInfo)group1.Group!).Count);
        Assert.AreEqual(3, view.Count);
    }

    [UITestMethod]
    public void Adding_An_Item_With_A_New_Key_Creates_A_New_Group()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        Assert.AreEqual(1, view.CollectionGroups!.Count);

        src.Add(new TestItem { Id = 2, Name = "B", Value = 2 }); // A brand new Value=2 group.

        Assert.AreEqual(2, view.CollectionGroups!.Count);
        var newGroup = (CollectionViewGroup)view.CollectionGroups[1];
        Assert.AreEqual(2, ((TableViewGroupInfo)newGroup.Group!).Key);
        CollectionAssert.AreEqual(new[] { "B" }, newGroup.GroupItems!.Select(i => ((TestItem)i!).Name).ToArray());
        Assert.AreEqual(2, view.Count);
    }

    [UITestMethod]
    public void Removing_An_Item_Updates_Its_Group()
    {
        var a = new TestItem { Id = 1, Name = "A", Value = 1 };
        var c = new TestItem { Id = 3, Name = "C", Value = 1 };
        var src = new ObservableCollection<TestItem>
        {
            a,
            new() { Id = 2, Name = "B", Value = 2 },
            c,
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        src.Remove(a);

        Assert.AreEqual(2, view.CollectionGroups!.Count); // Value=1 group still exists - C remains.
        var group1 = (CollectionViewGroup)view.CollectionGroups[0];
        CollectionAssert.AreEqual(new[] { "C" }, group1.GroupItems!.Select(i => ((TestItem)i!).Name).ToArray());
        Assert.AreEqual(1, ((TableViewGroupInfo)group1.Group!).Count);
        Assert.AreEqual(2, view.Count);
    }

    [UITestMethod]
    public void Removing_The_Last_Item_In_A_Group_Removes_The_Group_Header()
    {
        var a = new TestItem { Id = 1, Name = "A", Value = 1 };
        var src = new ObservableCollection<TestItem>
        {
            a,
            new() { Id = 2, Name = "B", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        Assert.AreEqual(2, view.CollectionGroups!.Count);

        src.Remove(a); // The only Value=1 item - its group should disappear entirely, not just empty out.

        Assert.AreEqual(1, view.CollectionGroups!.Count);
        Assert.AreEqual(2, ((TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups[0]).Group!).Key);
        Assert.AreEqual(1, view.Count);
    }

    [UITestMethod]
    public void Removing_An_Item_Hidden_In_A_Collapsed_Group_Updates_The_Group()
    {
        var a = new TestItem { Id = 1, Name = "A", Value = 1 };
        var c = new TestItem { Id = 3, Name = "C", Value = 1 };
        var src = new ObservableCollection<TestItem> { a, c };
        var view = new CollectionView(src); // Groups start collapsed per CollectionView's own default.
        view.GroupDescriptions.Add(GroupByValue());

        var group1 = (CollectionViewGroup)view.CollectionGroups![0];
        Assert.AreEqual(0, group1.GroupItems!.Count); // Collapsed - nothing surfaced through the group yet.
        Assert.AreEqual(0, view.Count); // The only group is collapsed - nothing is currently visible.

        src.Remove(a); // Removing an item that's currently hidden inside the collapsed group.

        group1 = (CollectionViewGroup)view.CollectionGroups![0];
        ToggleGroup(group1); // Expand to check what's actually left inside.

        var expandedGroup = (CollectionViewGroup)view.CollectionGroups![0];
        CollectionAssert.AreEqual(new[] { "C" }, expandedGroup.GroupItems!.Select(i => ((TestItem)i!).Name).ToArray());
        Assert.AreEqual(1, view.Count);
    }

    [UITestMethod]
    public void Adding_An_Item_Places_It_In_The_Correct_Nested_Group()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());
        view.GroupDescriptions.Add(GroupByName());

        // Flattened: Value-1 (parent), Name-A (leaf), Value-2 (parent), Name-B (leaf).
        Assert.AreEqual(4, view.CollectionGroups!.Count);

        src.Add(new TestItem { Id = 3, Name = "A", Value = 1 }); // Joins the existing Value=1/Name=A leaf group.

        Assert.AreEqual(4, view.CollectionGroups!.Count); // No new group - same Value/Name combo.
        var leafA = (CollectionViewGroup)view.CollectionGroups[1];
        Assert.AreEqual("A", ((TableViewGroupInfo)leafA.Group!).Key);
        Assert.AreEqual(2, leafA.GroupItems!.Count);
        Assert.AreEqual(3, view.Count);

        src.Add(new TestItem { Id = 4, Name = "D", Value = 1 }); // A brand new Value=1/Name=D leaf group.

        Assert.AreEqual(5, view.CollectionGroups!.Count);
        Assert.AreEqual(4, view.Count);
    }

    [UITestMethod]
    public void CollectionView_Add_And_Remove_Respect_Grouping()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        view.Add(new TestItem { Id = 2, Name = "B", Value = 2 }); // Via CollectionView.Add, not the source directly.

        Assert.AreEqual(2, view.CollectionGroups!.Count);
        Assert.AreEqual(2, view.Count);

        view.RemoveAt(0); // Removes whatever is first in the (grouped/reordered) view - item "A".

        Assert.AreEqual(1, view.CollectionGroups!.Count);
        Assert.AreEqual(1, view.Count);
    }

    [UITestMethod]
    public void Changing_A_Group_Descriptions_Direction_Reorders_Groups()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        var groupDescription = GroupByValue();
        view.GroupDescriptions.Add(groupDescription);

        // Ascending by default.
        Assert.AreEqual(1, ((TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups![0]).Group!).Key);

        groupDescription.Direction = SortDirection.Descending;
        view.RefreshGrouping();

        // Mutating the same GroupDescription's Direction and refreshing reorders groups in place -
        // this is exactly what TableViewColumnHeader.SortGroupDescription does when toggling a grouped
        // column's sort direction, instead of adding a redundant SortDescription.
        Assert.AreEqual(2, ((TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups![0]).Group!).Key);
    }

    [UITestMethod]
    public void Group_Sort_Mode_Count_Orders_Groups_By_Size_Not_Key()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 1 },
            new() { Id = 3, Name = "C", Value = 1 },
            new() { Id = 4, Name = "D", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        var groupDescription = GroupByValue();
        groupDescription.SortMode = GroupSortMode.Count;
        view.GroupDescriptions.Add(groupDescription);

        // Value=1 has 3 items, Value=2 has 1 - ascending-by-key (the default mode) would put Value=1
        // first; ascending-by-count puts the SMALLER group first instead, so Value=2 comes first here.
        var first = (TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups![0]).Group!;
        Assert.AreEqual(2, first.Key);
        Assert.AreEqual(1, first.Count);

        var second = (TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups[1]).Group!;
        Assert.AreEqual(1, second.Key);
        Assert.AreEqual(3, second.Count);
    }

    [UITestMethod]
    public void Changing_A_Group_Descriptions_Sort_Mode_Reorders_Groups()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 1 },
            new() { Id = 3, Name = "C", Value = 1 },
            new() { Id = 4, Name = "D", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        var groupDescription = GroupByValue();
        view.GroupDescriptions.Add(groupDescription);

        // Default: Key mode, ascending - Value=1 (the smaller key) first, same as today.
        Assert.AreEqual(1, ((TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups![0]).Group!).Key);

        groupDescription.SortMode = GroupSortMode.Count;
        view.RefreshGrouping();

        // Switching to Count mode (still Ascending) puts the smaller GROUP first instead - Value=2 (1 item).
        Assert.AreEqual(2, ((TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups![0]).Group!).Key);

        groupDescription.Direction = SortDirection.Descending;
        view.RefreshGrouping();

        // The two toggles compose: Count mode + Descending puts the BIGGER group first - Value=1 (3 items).
        Assert.AreEqual(1, ((TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups![0]).Group!).Key);
    }

    [UITestMethod]
    public void Group_Sort_Mode_Count_Breaks_Ties_By_Key()
    {
        var src = new ObservableCollection<TestItem>
        {
            // Value=2's item is encountered first, but ties should break ascending by key (Value=1
            // first), not by source encounter order.
            new() { Id = 1, Name = "A", Value = 2 },
            new() { Id = 2, Name = "B", Value = 1 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        var groupDescription = GroupByValue();
        groupDescription.SortMode = GroupSortMode.Count;
        view.GroupDescriptions.Add(groupDescription);

        // Both groups have exactly 1 item - a tie. The tie-break is always ascending by key, so Value=1
        // comes first despite Value=2 appearing first in the source.
        Assert.AreEqual(1, ((TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups![0]).Group!).Key);
        Assert.AreEqual(2, ((TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups[1]).Group!).Key);
    }

    [UITestMethod]
    public void Multi_Level_Group_Sort_Mode_Applies_Independently_Per_Level()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "Z", Value = 1 },
            new() { Id = 2, Name = "M", Value = 2 },
            new() { Id = 3, Name = "A", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;

        var outerGroupDescription = GroupByValue();
        outerGroupDescription.SortMode = GroupSortMode.Count;
        outerGroupDescription.Direction = SortDirection.Descending; // biggest outer group first
        view.GroupDescriptions.Add(outerGroupDescription);
        view.GroupDescriptions.Add(GroupByName()); // inner level: default Key mode, ascending

        // Outer: Value=2 has 2 items, Value=1 has 1 - Count+Descending puts Value=2 (bigger) first,
        // the opposite of the default key-ascending order.
        var outerFirst = (TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups![0]).Group!;
        Assert.AreEqual(2, outerFirst.Key);

        // Inner (still Key mode) keeps ordering alphabetically within that outer group: "A" before "M".
        var innerFirst = (TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups[1]).Group!;
        Assert.AreEqual("A", innerFirst.Key);

        var innerSecond = (TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups[2]).Group!;
        Assert.AreEqual("M", innerSecond.Key);

        // Outer: Value=1 (1 item) comes last.
        var outerSecond = (TableViewGroupInfo)((CollectionViewGroup)view.CollectionGroups[3]).Group!;
        Assert.AreEqual(1, outerSecond.Key);
    }

    /// <summary>
    /// Flips a group's expanded/collapsed state, the same DependencyProperty the header row's expand/collapse
    /// button toggles - a stand-in for the removed CollectionView.ToggleGroup convenience method.
    /// </summary>
    // Same items in the same order, but one of them belongs to another group than when the source was detached.
    [UITestMethod]
    public void AttachToSource_GroupKeyChangedWhileDetached_RebuildsGroups()
    {
        var src = new ObservableCollection<TestItem>
        {
            new() { Id = 1, Name = "A", Value = 1 },
            new() { Id = 2, Name = "B", Value = 2 },
            new() { Id = 3, Name = "C", Value = 1 },
            new() { Id = 4, Name = "D", Value = 2 },
        };
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        view.DetachFromSource();
        src[2].Value = 2;

        Assert.IsTrue(view.AttachToSource(), "A changed grouping key must reset the view");

        var group1 = (CollectionViewGroup)view.CollectionGroups![0];
        var group2 = (CollectionViewGroup)view.CollectionGroups[1];
        CollectionAssert.AreEqual(new[] { "A" }, group1.GroupItems!.Select(i => ((TestItem)i!).Name).ToArray());
        CollectionAssert.AreEqual(new[] { "B", "C", "D" }, group2.GroupItems!.Select(i => ((TestItem)i!).Name).ToArray());
    }

    [UITestMethod]
    public void AttachToSource_GroupedSourceUnchanged_DoesNotReset()
    {
        var src = CreateItems(4);
        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());

        view.DetachFromSource();

        Assert.IsFalse(view.AttachToSource(), "An unchanged grouped source must not reset the view");
    }

    private static void ToggleGroup(CollectionViewGroup group)
    {
        var info = (TableViewGroupInfo)group.Group!;
        info.IsExpanded = !info.IsExpanded;
    }

    private static GroupDescription GroupByValue()
    {
        return new GroupDescription(null, valueDelegate: item => ((TestItem)item!).Value);
    }

    private static GroupDescription GroupByName()
    {
        return new GroupDescription(null, valueDelegate: item => ((TestItem)item!).Name);
    }

    // Enabling live shaping while detached must not subscribe to the items: attaching subscribes to all of
    // them, and a second subscription would survive the next detach.
    [UITestMethod]
    public void AllowLiveShaping_EnabledWhileDetached_DoesNotSubscribeTwice()
    {
        var src = CreateItems(4);
        var view = new CollectionView(src);
        view.SortDescriptions.Add(SortByValueAscending());

        view.DetachFromSource();
        view.AllowLiveShaping = false;
        view.AllowLiveShaping = true;
        view.AttachToSource();
        view.DetachFromSource();

        var expected = view.ToArray();
        src[0].Value = -1; // would move to the front if the view still listened to the item

        CollectionAssert.AreEqual(expected, view.ToArray(), "A detached view must not listen to its items");
    }

    // Items added, removed or moved while detached are applied one by one, so that the list showing the view
    // keeps the selection of its other items.
    [UITestMethod]
    public void AttachToSource_SourceChangedWhileDetached_SyncsWithoutReset()
    {
        var src = CreateItems(6);
        var view = new CollectionView(src);
        var changes = new List<CollectionChange>();
        view.VectorChanged += (_, e) => changes.Add(e.CollectionChange);

        view.DetachFromSource();
        src.RemoveAt(1);
        src.Insert(0, new TestItem { Id = 10, Name = "Added first", Value = 10 });
        src.Add(new TestItem { Id = 11, Name = "Added last", Value = 11 });
        src.Move(2, 4);

        Assert.IsFalse(view.AttachToSource(), "A few changed items must not reset the view");
        CollectionAssert.AreEqual(src.ToArray(), view.ToArray());
        CollectionAssert.DoesNotContain(changes, CollectionChange.Reset);
    }

    [UITestMethod]
    public void AttachToSource_SortedSourceChangedWhileDetached_SyncsWithoutReset()
    {
        var src = CreateItems(6);
        var view = new CollectionView(src);
        view.SortDescriptions.Add(SortByValueAscending());
        var changes = new List<CollectionChange>();
        view.VectorChanged += (_, e) => changes.Add(e.CollectionChange);

        view.DetachFromSource();
        src[0].Value = -1;
        src.Add(new TestItem { Id = 10, Name = "Added", Value = 3 });

        Assert.IsFalse(view.AttachToSource(), "A few changed items must not reset the view");
        CollectionAssert.AreEqual(src.OrderBy(item => item.Value).ToArray(), view.ToArray());
        CollectionAssert.DoesNotContain(changes, CollectionChange.Reset);
    }

    [UITestMethod]
    public void AttachToSource_SourceReplacedWhileDetached_Resets()
    {
        var src = CreateItems(6);
        var view = new CollectionView(src);

        view.DetachFromSource();
        src.Clear();
        foreach (var item in CreateItems(200))
        {
            src.Add(item);
        }

        Assert.IsTrue(view.AttachToSource(), "Too many changed items must reset the view");
        CollectionAssert.AreEqual(src.ToArray(), view.ToArray());
    }

    // Value types are boxed anew every time the source is enumerated, so they have to be compared by value.
    [UITestMethod]
    public void AttachToSource_ValueTypeSourceUnchanged_DoesNotReset()
    {
        var src = new List<int> { 3, 1, 2 };
        var view = new CollectionView(src);

        view.DetachFromSource();
        Assert.IsFalse(view.AttachToSource(), "An unchanged source of value types must not reset the view");

        view.DetachFromSource();
        src[1] = 5;
        view.AttachToSource();
        CollectionAssert.AreEqual(new object[] { 3, 5, 2 }, view.ToArray(), "A changed source of value types must update the view");
    }

    [UITestMethod]
    public void FilterChange_ManyItemsRemoved_ResetsOnce()
    {
        var src = CreateItems(10_000);
        var view = new CollectionView(src);
        var changes = new List<CollectionChange>();
        view.VectorChanged += (_, e) => changes.Add(e.CollectionChange);

        view.FilterDescriptions.Add(new FilterDescription(null, item => ((TestItem)item!).Id % 3 == 0));

        CollectionAssert.AreEqual(src.Where(item => item.Id % 3 == 0).ToArray(), view.ToArray());
        CollectionAssert.AreEqual(new[] { CollectionChange.Reset }, changes);
    }

    [UITestMethod]
    public void FilterChange_ManyItemsAdded_ResetsOnce()
    {
        var src = CreateItems(10_000);
        var view = new CollectionView(src);
        var filter = new FilterDescription(null, item => ((TestItem)item!).Id % 3 == 0);
        view.FilterDescriptions.Add(filter);
        var changes = new List<CollectionChange>();
        view.VectorChanged += (_, e) => changes.Add(e.CollectionChange);

        view.FilterDescriptions.Remove(filter);

        CollectionAssert.AreEqual(src.ToArray(), view.ToArray());
        CollectionAssert.AreEqual(new[] { CollectionChange.Reset }, changes);
    }

    [UITestMethod]
    public void FilterChange_ManyItemsRemoved_SortedView_StaysSorted()
    {
        var src = CreateItems(10_000);
        var view = new CollectionView(src);
        view.SortDescriptions.Add(SortByValueAscending());
        var changes = new List<CollectionChange>();
        view.VectorChanged += (_, e) => changes.Add(e.CollectionChange);

        view.FilterDescriptions.Add(new FilterDescription(null, item => ((TestItem)item!).Id % 3 == 0));

        CollectionAssert.AreEqual(src.Where(item => item.Id % 3 == 0).OrderBy(item => item.Value).ToArray(), view.ToArray());
        CollectionAssert.AreEqual(new[] { CollectionChange.Reset }, changes);
    }

    [UITestMethod]
    public void FilterChange_ManyItemsRemoved_KeepsCurrentItem()
    {
        var src = CreateItems(10_000);
        var view = new CollectionView(src);
        view.MoveCurrentTo(src[300]);

        view.FilterDescriptions.Add(new FilterDescription(null, item => ((TestItem)item!).Id % 3 == 0));

        Assert.AreSame(src[300], view.CurrentItem);
        Assert.AreEqual(100, view.CurrentPosition);
    }

    [UITestMethod]
    public void FilterChange_FewItemsChanged_SyncsWithoutReset()
    {
        var src = CreateItems(1_000);
        var view = new CollectionView(src);
        view.MoveCurrentTo(src[550]);
        var changes = new List<CollectionChange>();
        view.VectorChanged += (_, e) => changes.Add(e.CollectionChange);
        var filter = new FilterDescription(null, item => ((TestItem)item!).Id % 100 != 0);

        view.FilterDescriptions.Add(filter);

        CollectionAssert.AreEqual(src.Where(item => item.Id % 100 != 0).ToArray(), view.ToArray());
        CollectionAssert.AreEqual(Enumerable.Repeat(CollectionChange.ItemRemoved, 10).ToArray(), changes);
        Assert.AreSame(src[550], view.CurrentItem);

        changes.Clear();
        view.FilterDescriptions.Remove(filter);

        CollectionAssert.AreEqual(src.ToArray(), view.ToArray());
        CollectionAssert.AreEqual(Enumerable.Repeat(CollectionChange.ItemInserted, 10).ToArray(), changes);
        Assert.AreSame(src[550], view.CurrentItem);
    }

    [UITestMethod]
    public void RefreshFilter_NothingChanged_RaisesNoChange()
    {
        var src = CreateItems(1_000);
        var view = new CollectionView(src);
        view.FilterDescriptions.Add(FilterByValueGreaterThan(500));
        var changes = new List<CollectionChange>();
        view.VectorChanged += (_, e) => changes.Add(e.CollectionChange);

        view.RefreshFilter();
        Assert.AreEqual(0, changes.Count);

        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());
        changes.Clear();

        view.RefreshFilter();
        Assert.AreEqual(0, changes.Count);
    }

    [UITestMethod]
    public void FilterChange_GroupedView_RebuildsGroupsOnce()
    {
        var src = new ObservableCollection<TestItem>();
        for (var i = 0; i < 3_000; i++)
        {
            src.Add(new TestItem { Id = i, Name = $"Item{i}", Value = i % 10 });
        }

        var view = new CollectionView(src);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.GroupDescriptions.Add(GroupByValue());
        var changes = new List<CollectionChange>();
        view.VectorChanged += (_, e) => changes.Add(e.CollectionChange);
        var filter = new FilterDescription(null, item => ((TestItem)item!).Value < 4);

        view.FilterDescriptions.Add(filter);

        Assert.AreEqual(4, view.CollectionGroups!.Count);
        CollectionAssert.AreEqual(src.Where(item => item.Value < 4).OrderBy(item => item.Value).ToArray(), view.ToArray());
        CollectionAssert.AreEqual(new[] { CollectionChange.Reset }, changes);

        changes.Clear();
        view.FilterDescriptions.Remove(filter);

        Assert.AreEqual(10, view.CollectionGroups!.Count);
        Assert.AreEqual(3_000, view.Count);
        CollectionAssert.AreEqual(new[] { CollectionChange.Reset }, changes);
    }

    [UITestMethod]
    public void FilterChange_NullSource_DoesNotThrow()
    {
        var view = new CollectionView(CreateItems(4));
        view.Source = null;
        var filter = FilterByValueGreaterThan(2);

        view.FilterDescriptions.Add(filter);
        view.SortDescriptions.Add(SortByValueAscending());
        view.GroupDescriptions.Add(GroupByValue());
        view.FilterDescriptions.Remove(filter);
        view.RefreshFilter();

        Assert.AreEqual(0, view.Count);
        Assert.IsTrue(view.IsReadOnly);
    }

    [UITestMethod]
    public void TableView_FilterChange_NullItemsSource_DoesNotThrow()
    {
        var tableView = new TableView { ItemsSource = CreateItems(4) };
        tableView.ItemsSource = null;
        var filter = FilterByValueGreaterThan(2);

        tableView.FilterDescriptions.Add(filter);
        tableView.FilterDescriptions.Remove(filter);

        Assert.AreEqual(0, tableView.Items.Count);

        var src = CreateItems(4);
        tableView.FilterDescriptions.Add(filter);
        tableView.ItemsSource = src;

        Assert.AreEqual(2, tableView.Items.Count);
    }

    private static ObservableCollection<TestItem> CreateItems(int count)
    {
        var list = new ObservableCollection<TestItem>();
        for (var i = 0; i < count; i++)
        {
            list.Add(new TestItem { Id = i, Name = $"Item{i}", Value = count - i });
        }
        return list;
    }

    private static FilterDescription FilterByValueGreaterThan(int min)
    {
        return new FilterDescription(null, item => item is TestItem ti && ti.Value > min);
    }

    private static SortDescription SortByValueAscending()
    {
        return new SortDescription(nameof(TestItem.Value), SortDirection.Ascending);
    }

    private static SortDescription SortByNameDescending()
    {
        return new SortDescription(nameof(TestItem.Name), SortDirection.Descending);
    }
}

internal partial class TestItem : INotifyPropertyChanged
{
    private int _id;
    private string _name = string.Empty;
    private int _value;

    public int Id
    {
        get => _id;
        set
        {
            if (_id != value)
            {
                _id = value; OnPropertyChanged(nameof(Id));
            }
        }
    }

    public string Name
    {
        get => _name;
        set
        {
            if (_name != value)
            {
                _name = value; OnPropertyChanged(nameof(Name));
            }
        }
    }

    public int Value
    {
        get => _value; set
        {
            if (_value != value)
            {
                _value = value; OnPropertyChanged(nameof(Value));
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public override string ToString()
    {
        return $"{Id}:{Name}:{Value}";
    }
}

internal class IncrementalItems : ObservableCollection<TestItem>, ISupportIncrementalLoading
{
    public IAsyncOperation<LoadMoreItemsResult> LoadMoreItemsAsync(uint count)
    {
        return CreateLoadOperation(count);
    }

    private static IAsyncOperation<LoadMoreItemsResult> CreateLoadOperation(uint count)
    {
        return Task.Run(async () =>
        {
            var items = new List<TestItem>();
            // This Task will be replaced by AsAsyncOperation by MSTest AppContainer runtime automatically
            return new LoadMoreItemsResult { Count = count };
        }).AsAsyncOperation();
    }

    public bool HasMoreItems => true;
}
