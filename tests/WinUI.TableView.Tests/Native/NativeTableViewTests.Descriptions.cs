using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace WinUI.TableView.Tests;

public partial class NativeTableViewTests
{
    [UITestMethod]
    public void A_Sort_Callback_Changed_After_Adding_Is_Used_By_The_Next_Sort()
    {
        var source = CreateSource(5);
        var table = CreateTable(source);
        var sort = new Native.SortDescription { ValueProvider = item => ((Row)item).Value };
        table.SortDescriptions.Add(sort);
        CollectionAssert.AreEqual(new[] { 0, 10, 20, 30, 40 }, Values(table));

        Native.RowValueProvider negated = item => -((Row)item).Value;
        sort.ValueProvider = negated;
        Assert.AreSame(negated, sort.ValueProvider);
        table.RefreshSorting();
        CollectionAssert.AreEqual(new[] { 40, 30, 20, 10, 0 }, Values(table));

        sort.ValueProvider = null;
        sort.IndexValueProvider = index => index == 0 ? 100 : index;
        table.RefreshSorting();
        CollectionAssert.AreEqual(new[] { 10, 20, 30, 40, 0 }, Values(table));
    }

    [UITestMethod]
    public void A_Comparer_Is_Set_Before_The_Description_Is_Added()
    {
        var source = CreateSource(4);
        var table = CreateTable(source);
        var sort = new Native.SortDescription("Value", Native.SortDirection.Ascending) { Comparer = (first, second) => ((int)second).CompareTo((int)first) };
        table.SortDescriptions.Add(sort);
        CollectionAssert.AreEqual(new[] { 30, 20, 10, 0 }, Values(table));

        Assert.ThrowsExactly<InvalidOperationException>(() => sort.Comparer = null);
        Assert.ThrowsExactly<InvalidOperationException>(() => sort.PropertyName = "Name");
        Assert.IsNotNull(sort.Comparer);
    }

    [UITestMethod]
    public void A_Filter_Callback_Changed_After_Adding_Is_Used_By_The_Next_Filter()
    {
        var source = CreateSource(5);
        var table = CreateTable(source);
        var filter = new Native.FilterDescription { Predicate = item => ((Row)item).Value >= 30 };
        table.FilterDescriptions.Add(filter);
        CollectionAssert.AreEqual(new[] { 30, 40 }, Values(table));

        filter.Predicate = item => ((Row)item).Value < 20;
        table.RefreshFilter();
        CollectionAssert.AreEqual(new[] { 0, 10 }, Values(table));

        filter.IndexPredicate = index => index == 4;
        table.RefreshFilter();
        CollectionAssert.AreEqual(new[] { 40 }, Values(table));

        filter.IndexPredicate = null;
        filter.Predicate = null;
        table.RefreshFilter();
        Assert.AreEqual(5, table.Items.Count);
    }

    [UITestMethod]
    public void A_Group_Callback_Changed_After_Adding_Is_Used_By_The_Next_Grouping()
    {
        var source = CreateSource(4);
        var table = CreateTable(source);
        var group = new Native.GroupDescription { ValueProvider = item => ((Row)item).Parity };
        table.GroupDescriptions.Add(group);
        Assert.AreEqual("Even", table.Inner.GroupDescriptions[0].GetPropertyValue(((IList)table.Inner.ItemsSource!)[0]));

        group.ValueProvider = item => ((Row)item).Name;
        Assert.AreEqual("Row0", table.Inner.GroupDescriptions[0].GetPropertyValue(((IList)table.Inner.ItemsSource!)[0]));
    }

    [UITestMethod]
    public void A_Description_Reads_Through_The_Table_It_Is_In()
    {
        var first = CreateTable(CreateSource(4));
        var second = CreateTable(CreateSource(4));
        var sort = new Native.SortDescription("Shown", Native.SortDirection.Ascending);
        first.SetValueProvider("Shown", index => index);
        second.SetValueProvider("Shown", index => -index);

        first.SortDescriptions.Add(sort);
        CollectionAssert.AreEqual(new[] { 0, 10, 20, 30 }, Values(first));

        first.SortDescriptions.Remove(sort);
        second.SortDescriptions.Add(sort);
        CollectionAssert.AreEqual(new[] { 30, 20, 10, 0 }, Values(second));
        Assert.AreSame(sort, second.SortDescriptions[0]);
    }

    [UITestMethod]
    public void A_Description_Can_Be_In_Two_Tables_At_Once()
    {
        var first = CreateTable(CreateSource(4));
        var second = CreateTable(CreateSource(4));
        var sort = new Native.SortDescription("Shown", Native.SortDirection.Ascending);
        first.SetValueProvider("Shown", index => index);
        second.SetValueProvider("Shown", index => -index);

        first.SortDescriptions.Add(sort);
        second.SortDescriptions.Add(sort);

        CollectionAssert.AreEqual(new[] { 0, 10, 20, 30 }, Values(first));
        CollectionAssert.AreEqual(new[] { 30, 20, 10, 0 }, Values(second));
    }

    [UITestMethod]
    public void A_Description_The_Table_Added_Cannot_Be_Given_A_Function()
    {
        var table = CreateTable(CreateSource(3));
        table.Inner.SortDescriptions.Add(new ColumnSortDescription(Native.ColumnMap.Inner(table.Columns[0]), null, SortDirection.Descending));
        table.Inner.FilterDescriptions.Add(new FilterDescription("Value", _ => true));
        var sort = table.SortDescriptions[0];
        var filter = table.FilterDescriptions[0];

        Assert.IsNull(sort.ValueProvider);
        Assert.ThrowsExactly<InvalidOperationException>(() => sort.ValueProvider = item => item);
        Assert.ThrowsExactly<InvalidOperationException>(() => sort.IndexValueProvider = index => index);
        Assert.ThrowsExactly<InvalidOperationException>(() => filter.Predicate = _ => false);
        Assert.ThrowsExactly<InvalidOperationException>(() => filter.IndexPredicate = _ => false);
        CollectionAssert.AreEqual(new[] { 20, 10, 0 }, Values(table));
    }

    [UITestMethod]
    public void A_Description_Does_Not_Keep_A_Table_It_Left()
    {
        var sort = new Native.SortDescription("Value", Native.SortDirection.Descending);
        var filter = new Native.FilterDescription { Predicate = item => true };
        var group = new Native.GroupDescription("Parity", Native.SortDirection.Ascending);
        var reference = UseAndDrop(sort, filter, group);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.IsFalse(reference.TryGetTarget(out _));

        var table = CreateTable(CreateSource(3));
        table.SortDescriptions.Add(sort);
        CollectionAssert.AreEqual(new[] { 20, 10, 0 }, Values(table));
    }

    [UITestMethod]
    public void Reading_Rows_Through_A_Property_Path_Does_Not_Keep_Them()
    {
        var source = CreateSource(40);
        var table = CreateTable(source);
        var references = SortAndDrop(table, source);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.AreEqual(0, references.Count(reference => reference.TryGetTarget(out _)));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<WeakReference<object>> SortAndDrop(Native.TableView table, TestVector source)
    {
        table.SortDescriptions.Add(new Native.SortDescription("Value", Native.SortDirection.Descending));
        table.GroupDescriptions.Add(new Native.GroupDescription("Parity", Native.SortDirection.Ascending));
        Assert.IsTrue(table.IsSorted && table.IsGrouped);
        Assert.AreEqual(390, table.Columns[0].GetCellContent(source[39]));

        var references = source.Select(row => new WeakReference<object>(row)).ToList();
        table.GroupDescriptions.Clear();
        table.SortDescriptions.Clear();
        source.Clear();

        return references;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<Native.TableView> UseAndDrop(Native.SortDescription sort, Native.FilterDescription filter, Native.GroupDescription group)
    {
        var table = CreateTable(CreateSource(3));
        table.SortDescriptions.Add(sort);
        table.FilterDescriptions.Add(filter);
        Assert.AreEqual(3, table.Items.Count);
        table.GroupDescriptions.Add(group);
        table.GroupDescriptions.Clear();
        table.FilterDescriptions.Clear();
        table.SortDescriptions.Clear();
        table.ItemsSource = null;

        return new WeakReference<Native.TableView>(table);
    }
}
