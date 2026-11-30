using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.CompilerServices;
using Windows.Foundation.Collections;

namespace WinUI.TableView.Tests;

/// <summary>
/// Covers the component C++ apps use (native\): its row stand-ins, and that its wrapper reads and writes the table.
/// </summary>
[TestClass]
public partial class NativeTableViewTests
{
    [TestMethod]
    public void Stand_Ins_Follow_Inserted_Rows()
    {
        var source = CreateSource(4);
        var rows = new Native.RowHandleCollection(source);

        source.Insert(1, new Row("Inserted", 99));

        Assert.AreEqual(5, rows.Count);
        AssertInStep(source, rows);
    }

    [TestMethod]
    public void Stand_Ins_Follow_Removed_Rows_And_Let_Go_Of_Them()
    {
        var source = CreateSource(4);
        var rows = new Native.RowHandleCollection(source);
        var removed = (Native.RowHandle)rows[1];

        source.RemoveAt(1);

        Assert.AreEqual(3, rows.Count);
        Assert.AreEqual(-1, removed.Index);
        Assert.IsNull(removed.Item);
        AssertInStep(source, rows);
    }

    [TestMethod]
    public void Stand_Ins_Follow_Replaced_Rows_And_A_Reset()
    {
        var source = CreateSource(3);
        var rows = new Native.RowHandleCollection(source);
        var replaced = rows[2];

        source[2] = new Row("Replaced", 7);

        Assert.AreNotSame(replaced, rows[2]);
        AssertInStep(source, rows);

        source.Clear();

        Assert.AreEqual(0, rows.Count);

        source.Add(new Row("Again", 1));

        AssertInStep(source, rows);
    }

    [TestMethod]
    public void A_Long_Lived_Source_Does_Not_Keep_The_Stand_Ins_Alive()
    {
        var source = CreateSource(3);
        var reference = CreateAndDrop(source);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.IsFalse(reference.TryGetTarget(out _));

        // The listener notices on the next change and unsubscribes itself.
        source.Add(new Row("Later", 1));

        Assert.AreEqual(0, source.SubscriberCount);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference<Native.RowHandleCollection> CreateAndDrop(TestVector source) => new(new Native.RowHandleCollection(source));
    }

    [UITestMethod]
    public void Items_And_Selection_Speak_In_Rows()
    {
        var source = CreateSource(5);
        var table = CreateTable(source);

        Assert.AreEqual(5, table.Items.Count);
        Assert.AreSame(source[3], table.Items[3]);
        Assert.IsInstanceOfType<Native.RowHandle>(table.Inner.Items[3]);

        table.SelectedItem = source[2];

        Assert.AreEqual(2, table.SelectedIndex);
        Assert.AreSame(source[2], table.SelectedItem);
        Assert.AreSame(source[2], table.SelectedItems.Single());
        Assert.AreEqual(2, table.Items.IndexOf(source[2]));
        Assert.AreEqual(-1, table.Items.IndexOf(new Row("Stranger", 0)));
    }

    [UITestMethod]
    public void Selection_Changed_Carries_Rows()
    {
        var source = CreateSource(5);
        var table = CreateTable(source);
        var added = new List<object>();
        table.SelectionChanged += (_, e) => added.AddRange(e.AddedItems);

        table.SelectedIndex = 4;

        CollectionAssert.AreEqual(new[] { source[4] }, added);
    }

    [UITestMethod]
    public void Sorts_By_Property_Name_Value_Provider_And_Index()
    {
        var source = CreateSource(5);
        var table = CreateTable(source);

        table.SortDescriptions.Add(new Native.SortDescription("Value", Native.SortDirection.Descending));
        CollectionAssert.AreEqual(new[] { 40, 30, 20, 10, 0 }, Values(table));
        Assert.IsTrue(table.IsSorted);

        table.SortDescriptions.Clear();
        table.SortDescriptions.Add(new Native.SortDescription { ValueProvider = item => -((Row)item).Value });
        CollectionAssert.AreEqual(new[] { 40, 30, 20, 10, 0 }, Values(table));

        table.SortDescriptions.Clear();
        table.SortDescriptions.Add(new Native.SortDescription { IndexValueProvider = index => -index });
        CollectionAssert.AreEqual(new[] { 40, 30, 20, 10, 0 }, Values(table));

        table.SortDescriptions.Clear();
        CollectionAssert.AreEqual(new[] { 0, 10, 20, 30, 40 }, Values(table));
    }

    [UITestMethod]
    public void A_Value_Provider_Replaces_The_Binding_For_Its_Path()
    {
        var source = CreateSource(3);
        var table = CreateTable(source);
        table.SetValueProvider("Value", index => 100 - index);

        table.SortDescriptions.Add(new Native.SortDescription("Value", Native.SortDirection.Ascending));

        CollectionAssert.AreEqual(new[] { 20, 10, 0 }, Values(table));
    }

    [UITestMethod]
    public void Filters_By_Row_And_By_Index()
    {
        var source = CreateSource(6);
        var table = CreateTable(source);

        table.FilterDescriptions.Add(new Native.FilterDescription { Predicate = item => ((Row)item).Value >= 30 });
        CollectionAssert.AreEqual(new[] { 30, 40, 50 }, Values(table));

        table.FilterDescriptions.Clear();
        table.FilterDescriptions.Add(new Native.FilterDescription { IndexPredicate = index => index % 2 == 0 });
        CollectionAssert.AreEqual(new[] { 0, 20, 40 }, Values(table));
        Assert.IsTrue(table.IsFiltered);
    }

    [UITestMethod]
    public void Groups_By_Property_Name()
    {
        var source = CreateSource(4);
        var table = CreateTable(source);

        table.GroupDescriptions.Add(new Native.GroupDescription("Parity", Native.SortDirection.Ascending));

        Assert.IsTrue(table.IsGrouped);
        Assert.AreEqual(1, table.GroupDescriptions.Count);
        Assert.AreEqual("Parity", table.GroupDescriptions[0].PropertyName);
    }

    [UITestMethod]
    public void Descriptions_The_Table_Adds_Itself_Are_Listed()
    {
        var table = CreateTable(CreateSource(3));

        table.Inner.SortDescriptions.Add(new SortDescription("Value", SortDirection.Descending));

        Assert.AreEqual(1, table.SortDescriptions.Count);
        Assert.AreEqual("Value", table.SortDescriptions[0].PropertyName);
        Assert.AreEqual(Native.SortDirection.Descending, table.SortDescriptions[0].Direction);
        Assert.AreSame(table.SortDescriptions[0], table.SortDescriptions[0]);
    }

    [UITestMethod]
    public void A_Description_Cannot_Change_Its_Path_Once_Added()
    {
        var table = CreateTable(CreateSource(3));
        var description = new Native.SortDescription("Value", Native.SortDirection.Ascending);
        table.SortDescriptions.Add(description);

        Assert.ThrowsExactly<InvalidOperationException>(() => description.PropertyName = "Name");

        description.Direction = Native.SortDirection.Descending;
        table.RefreshSorting();

        CollectionAssert.AreEqual(new[] { 20, 10, 0 }, Values(table));
    }

    [UITestMethod]
    public void Columns_Are_Shared_With_The_Table()
    {
        var table = CreateTable(CreateSource(2));
        var number = new Native.TableViewNumberColumn { Header = "Number", Width = new GridLength(120) };

        table.Columns.Add(number);

        Assert.AreEqual(2, table.Inner.Columns.Count);
        Assert.IsInstanceOfType<TableViewNumberColumn>(table.Inner.Columns[1]);
        Assert.AreEqual(120d, table.Inner.Columns[1].Width.Value);
        Assert.AreSame(number, table.Columns[1]);

        // A column the table gets on its own shows up with a wrapper of its type.
        table.Inner.Columns.Add(new TableViewCheckBoxColumn { Header = "Check" });

        Assert.IsInstanceOfType<Native.TableViewCheckBoxColumn>(table.Columns[2]);
        Assert.AreSame(table.Columns[2], table.Columns[2]);

        table.Columns.RemoveAt(1);

        Assert.AreEqual(2, table.Inner.Columns.Count);
    }

    [UITestMethod]
    public void Cell_Content_And_Paste_Reach_The_Row()
    {
        var source = CreateSource(3);
        var table = CreateTable(source);
        var column = table.Columns[0];

        Assert.AreEqual(20, column.GetCellContent(source[2]));
        Assert.AreEqual("Value\n0\n10\n20", table.GetAllContent(true, '\t'));
        Assert.IsTrue(column.SetClipboardContent(source[1], "77"));
        Assert.AreEqual(77, ((Row)source[1]).Value);
    }

    [UITestMethod]
    public void Sorting_By_A_Column_Reads_Its_Binding_And_Its_Sort_Member_Path()
    {
        var source = CreateSource(3);
        var table = CreateTable(source);
        var column = Native.ColumnMap.Inner(table.Columns[0]);

        table.Inner.SortDescriptions.Add(new ColumnSortDescription(column, null, SortDirection.Descending));
        CollectionAssert.AreEqual(new[] { 20, 10, 0 }, Values(table));

        table.Inner.SortDescriptions.Clear();
        table.SetValueProvider("Negated", index => -index);
        column.SortMemberPath = "Negated";
        table.Inner.SortDescriptions.Add(new ColumnSortDescription(column, "Negated"));
        CollectionAssert.AreEqual(new[] { 20, 10, 0 }, Values(table));
    }

    [UITestMethod]
    public void A_Dependency_Property_Reaches_The_Table_And_Follows_It()
    {
        var table = CreateTable(CreateSource(4));

        table.SetValue(Native.TableView.RowHeightProperty, 50d);
        Assert.AreEqual(50d, table.Inner.RowHeight);

        table.SetValue(Native.TableView.SelectionUnitProperty, Native.TableViewSelectionUnit.Row);
        Assert.AreEqual(TableViewSelectionUnit.Row, table.Inner.SelectionUnit);

        table.Inner.SelectedIndex = 3;
        Assert.AreEqual(3, table.GetValue(Native.TableView.SelectedIndexProperty));

        table.IsReadOnly = true;
        Assert.IsTrue(table.Inner.IsReadOnly);
        Assert.AreEqual(true, table.GetValue(Native.TableView.IsReadOnlyProperty));
    }

    [UITestMethod]
    public void Conditional_Styles_See_The_Column_And_The_Row()
    {
        var source = CreateSource(2);
        var table = CreateTable(source);
        var seen = new List<(Native.ITableViewColumn Column, object Item)>();
        var style = new Native.TableViewConditionalCellStyle { Predicate = (column, item) => { seen.Add((column, item)); return true; } };

        table.ConditionalCellStyles.Add(style);

        Assert.AreEqual(1, table.Inner.ConditionalCellStyles.Count);
        Assert.AreSame(style, table.ConditionalCellStyles[0]);

        var context = new TableViewConditionalCellStyleContext(table.Inner.Columns[0], table.Inner.Items[1]);

        Assert.IsTrue(table.Inner.ConditionalCellStyles[0].Predicate!(context));
        Assert.AreSame(table.Columns[0], seen[0].Column);
        Assert.AreSame(source[1], seen[0].Item);
    }

    [UITestMethod]
    public void A_New_Items_Source_Replaces_The_Rows()
    {
        var table = CreateTable(CreateSource(3));
        var other = CreateSource(7);

        table.ItemsSource = other;

        Assert.AreSame(other, table.ItemsSource);
        Assert.AreEqual(7, table.Items.Count);

        table.ItemsSource = null;

        Assert.AreEqual(0, table.Items.Count);
    }

    private static Native.TableView CreateTable(TestVector source)
    {
        var table = new Native.TableView { ItemsSource = source };
        table.Columns.Add(new Native.TableViewTextColumn { Header = "Value", Binding = new Binding { Path = new PropertyPath(nameof(Row.Value)) } });

        return table;
    }

    private static TestVector CreateSource(int count)
    {
        var source = new TestVector();

        for (var index = 0; index < count; index++)
        {
            source.Add(new Row($"Row{index}", index * 10));
        }

        return source;
    }

    private static int[] Values(Native.TableView table) => [.. table.Items.Select(item => ((Row)item).Value)];

    private static void AssertInStep(TestVector source, Native.RowHandleCollection rows)
    {
        Assert.AreEqual(source.Count, rows.Count);

        for (var index = 0; index < source.Count; index++)
        {
            var handle = (Native.RowHandle)rows[index];

            Assert.AreEqual(index, handle.Index);
            Assert.AreSame(source[index], handle.Item);
        }
    }

    private sealed partial class Row(string name, int value)
    {
        public string Name { get; } = name;

        public int Value { get; set; } = value;

        public string Parity => Value / 10 % 2 == 0 ? "Even" : "Odd";

        public double Amount { get; set; }

        public bool Flag { get; set; }

        public string Text { get; set; } = string.Empty;

        public DateTimeOffset When { get; set; }

        public TimeSpan Span { get; set; }

        public int? Maybe { get; set; }

        public int Capped
        {
            get;
            set => field = Math.Min(value, 100);
        }

        public string Trimmed
        {
            get;
            set => field = value.Trim();
        } = string.Empty;
    }

    // What a C++ app passes: an observable vector of objects.
    private sealed partial class TestVector : Collection<object>, IObservableVector<object>
    {
        private VectorChangedEventHandler<object>? _vectorChanged;

        public event VectorChangedEventHandler<object>? VectorChanged
        {
            add => _vectorChanged += value;
            remove => _vectorChanged -= value;
        }

        public int SubscriberCount => _vectorChanged?.GetInvocationList().Length ?? 0;

        protected override void InsertItem(int index, object item)
        {
            base.InsertItem(index, item);
            Raise(CollectionChange.ItemInserted, index);
        }

        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            Raise(CollectionChange.ItemRemoved, index);
        }

        protected override void SetItem(int index, object item)
        {
            base.SetItem(index, item);
            Raise(CollectionChange.ItemChanged, index);
        }

        protected override void ClearItems()
        {
            base.ClearItems();
            Raise(CollectionChange.Reset, 0);
        }

        private void Raise(CollectionChange change, int index) => _vectorChanged?.Invoke(this, new Change(change, (uint)index));

        private sealed partial class Change(CollectionChange change, uint index) : IVectorChangedEventArgs
        {
            public CollectionChange CollectionChange { get; } = change;

            public uint Index { get; } = index;
        }
    }
}
