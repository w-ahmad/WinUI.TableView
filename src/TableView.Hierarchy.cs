using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using Windows.System;
using WinUI.TableView.Extensions;

namespace WinUI.TableView;

/// <summary>
/// Hierarchical (tree) rows for <see cref="TableView"/>: the items of <see cref="TableView.ItemsSource"/> are the
/// roots, and every item can have child items that are shown as rows below it when it is expanded.
/// </summary>
/// <remarks>
/// The tree is flattened by the table's collection view, which also owns the expanded state, the sorting of the
/// children of each item and the filtering of the tree. The table only draws the result: an expander and an indent
/// in the rows.
/// </remarks>
public partial class TableView
{
    private bool _isAdjustingCurrentCell;
    private ItemPathAccessor? _hasChildrenAccessor;
    private string? _childrenPropertyName;

    /// <summary>
    /// Identifies the <see cref="ChildrenPath"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ChildrenPathProperty = DependencyProperty.Register(nameof(ChildrenPath), typeof(string), typeof(TableView), new PropertyMetadata(null, OnHierarchyPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="HasChildrenPath"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty HasChildrenPathProperty = DependencyProperty.Register(nameof(HasChildrenPath), typeof(string), typeof(TableView), new PropertyMetadata(null, OnHierarchyPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="IsExpandedPath"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty IsExpandedPathProperty = DependencyProperty.Register(nameof(IsExpandedPath), typeof(string), typeof(TableView), new PropertyMetadata(null, OnHierarchyPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="DefaultExpandedLevels"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty DefaultExpandedLevelsProperty = DependencyProperty.Register(nameof(DefaultExpandedLevels), typeof(int), typeof(TableView), new PropertyMetadata(0, OnDefaultExpandedLevelsChanged));

    /// <summary>
    /// Identifies the <see cref="HierarchyIndent"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty HierarchyIndentProperty = DependencyProperty.Register(nameof(HierarchyIndent), typeof(double), typeof(TableView), new PropertyMetadata(16d, OnHierarchyVisualPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="HierarchyColumn"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty HierarchyColumnProperty = DependencyProperty.Register(nameof(HierarchyColumn), typeof(TableViewColumn), typeof(TableView), new PropertyMetadata(null, OnHierarchyVisualPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="HierarchyExpanderStyle"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty HierarchyExpanderStyleProperty = DependencyProperty.Register(nameof(HierarchyExpanderStyle), typeof(Style), typeof(TableView), new PropertyMetadata(null, OnHierarchyVisualPropertyChanged));

    /// <summary>
    /// Gets or sets the path of the property that holds an item's child items, which turns the table into a tree.
    /// </summary>
    /// <remarks>
    /// The items of <see cref="ItemsSource"/> are the roots. A child collection that raises collection change
    /// notifications keeps the rows of an expanded item up to date. Use <see cref="ChildrenSelector"/> instead
    /// where the path cannot be read by reflection, such as in a trimmed or Native AOT app.
    /// </remarks>
    public string? ChildrenPath
    {
        get => (string?)GetValue(ChildrenPathProperty);
        set => SetValue(ChildrenPathProperty, value);
    }

    /// <summary>
    /// Gets or sets the function that returns an item's child items, which turns the table into a tree. It takes
    /// precedence over <see cref="ChildrenPath"/>.
    /// </summary>
    public Func<object, IEnumerable?>? ChildrenSelector
    {
        get;
        set
        {
            if (ReferenceEquals(field, value)) return;

            field = value;
            UpdateHierarchy();
        }
    }

    /// <summary>
    /// Gets or sets the path of a <see cref="bool"/> property that says whether an item has child items, without
    /// the table reading them. Use it for children that are loaded when their parent is first expanded.
    /// </summary>
    public string? HasChildrenPath
    {
        get => (string?)GetValue(HasChildrenPathProperty);
        set => SetValue(HasChildrenPathProperty, value);
    }

    /// <summary>
    /// Gets or sets the function that says whether an item has child items, without the table reading them. It
    /// takes precedence over <see cref="HasChildrenPath"/>.
    /// </summary>
    public Func<object, bool>? HasChildrenSelector
    {
        get;
        set
        {
            if (ReferenceEquals(field, value)) return;

            field = value;
            UpdateHierarchy();
        }
    }

    /// <summary>
    /// Gets or sets the path of a <see cref="bool"/> property of the items that holds whether an item is expanded.
    /// The table reads it and, when the property can be set, writes it as rows are expanded and collapsed.
    /// </summary>
    /// <remarks>
    /// Without it the table keeps the expanded state itself, for as long as the item lives.
    /// </remarks>
    public string? IsExpandedPath
    {
        get => (string?)GetValue(IsExpandedPathProperty);
        set => SetValue(IsExpandedPathProperty, value);
    }

    /// <summary>
    /// Gets or sets the number of levels of the tree that start out expanded: 0 for none, 1 for the root items,
    /// and a negative number for every level. An item that has been expanded or collapsed since, or that says so
    /// through <see cref="IsExpandedPath"/>, keeps its own state.
    /// </summary>
    public int DefaultExpandedLevels
    {
        get => (int)GetValue(DefaultExpandedLevelsProperty);
        set => SetValue(DefaultExpandedLevelsProperty, value);
    }

    /// <summary>
    /// Gets or sets the width each level of the tree indents the content of the <see cref="HierarchyColumn"/> by.
    /// </summary>
    public double HierarchyIndent
    {
        get => (double)GetValue(HierarchyIndentProperty);
        set => SetValue(HierarchyIndentProperty, value);
    }

    /// <summary>
    /// Gets or sets the column that shows the tree: the expander and the indent of each row. The first visible
    /// column when it is <see langword="null"/>.
    /// </summary>
    public TableViewColumn? HierarchyColumn
    {
        get => (TableViewColumn?)GetValue(HierarchyColumnProperty);
        set => SetValue(HierarchyColumnProperty, value);
    }

    /// <summary>
    /// Gets or sets the style of the <see cref="Microsoft.UI.Xaml.Controls.Primitives.ToggleButton"/> that expands
    /// and collapses a row.
    /// </summary>
    public Style? HierarchyExpanderStyle
    {
        get => (Style?)GetValue(HierarchyExpanderStyleProperty);
        set => SetValue(HierarchyExpanderStyleProperty, value);
    }

    /// <summary>
    /// Gets a value indicating whether the table shows its items as a tree, which it does when
    /// <see cref="ChildrenPath"/> or <see cref="ChildrenSelector"/> is set.
    /// </summary>
    public bool IsHierarchical => _collectionView.IsHierarchical;

    /// <summary>
    /// Occurs before a row is expanded through the table, and can cancel it. The place to load the children of
    /// the item.
    /// </summary>
    public event EventHandler<TableViewRowExpansionChangingEventArgs>? RowExpanding;

    /// <summary>
    /// Occurs after a row has been expanded through the table.
    /// </summary>
    public event EventHandler<TableViewRowExpansionChangedEventArgs>? RowExpanded;

    /// <summary>
    /// Occurs before a row is collapsed through the table, and can cancel it.
    /// </summary>
    public event EventHandler<TableViewRowExpansionChangingEventArgs>? RowCollapsing;

    /// <summary>
    /// Occurs after a row has been collapsed through the table.
    /// </summary>
    public event EventHandler<TableViewRowExpansionChangedEventArgs>? RowCollapsed;

    /// <summary>
    /// Called before the <see cref="RowExpanding"/> event occurs.
    /// </summary>
    /// <param name="args">Cancelable event args.</param>
    protected virtual void OnRowExpanding(TableViewRowExpansionChangingEventArgs args)
    {
        RowExpanding?.Invoke(this, args);
    }

    /// <summary>
    /// Called before the <see cref="RowExpanded"/> event occurs.
    /// </summary>
    /// <param name="args">The event args.</param>
    protected virtual void OnRowExpanded(TableViewRowExpansionChangedEventArgs args)
    {
        RowExpanded?.Invoke(this, args);
    }

    /// <summary>
    /// Called before the <see cref="RowCollapsing"/> event occurs.
    /// </summary>
    /// <param name="args">Cancelable event args.</param>
    protected virtual void OnRowCollapsing(TableViewRowExpansionChangingEventArgs args)
    {
        RowCollapsing?.Invoke(this, args);
    }

    /// <summary>
    /// Called before the <see cref="RowCollapsed"/> event occurs.
    /// </summary>
    /// <param name="args">The event args.</param>
    protected virtual void OnRowCollapsed(TableViewRowExpansionChangedEventArgs args)
    {
        RowCollapsed?.Invoke(this, args);
    }

    /// <summary>
    /// Expands an item, so its child items are shown below it.
    /// </summary>
    /// <param name="item">The item to expand.</param>
    /// <returns>Whether the item was collapsed and is now expanded.</returns>
    public bool ExpandItem(object? item)
    {
        return SetItemExpanded(item, isExpanded: true);
    }

    /// <summary>
    /// Collapses an item, which hides every row below it.
    /// </summary>
    /// <param name="item">The item to collapse.</param>
    /// <returns>Whether the item was expanded and is now collapsed.</returns>
    public bool CollapseItem(object? item)
    {
        return SetItemExpanded(item, isExpanded: false);
    }

    /// <summary>
    /// Expands every item of the tree.
    /// </summary>
    /// <remarks>
    /// Reads the children of every item. <see cref="RowExpanding"/> and <see cref="RowExpanded"/> are not raised.
    /// </remarks>
    public void ExpandAll()
    {
        _collectionView.SetDefaultExpandedLevels(int.MaxValue, resetItems: true);
    }

    /// <summary>
    /// Collapses every item of the tree.
    /// </summary>
    /// <remarks>
    /// <see cref="RowCollapsing"/> and <see cref="RowCollapsed"/> are not raised.
    /// </remarks>
    public void CollapseAll()
    {
        _collectionView.SetDefaultExpandedLevels(0, resetItems: true);
    }

    /// <summary>
    /// Expands the items of the first levels of the tree and collapses the items below them.
    /// </summary>
    /// <param name="levels">The number of levels to expand: 1 expands the root items.</param>
    public void ExpandToLevel(int levels)
    {
        _collectionView.SetDefaultExpandedLevels(levels, resetItems: true);
    }

    /// <summary>
    /// Expands the collapsed items an item is below, so the item has a row.
    /// </summary>
    /// <param name="item">The item to show.</param>
    /// <returns>Whether the item is in the tree.</returns>
    /// <remarks>
    /// Searches the tree for the item, reading the children of the items on the way.
    /// </remarks>
    public bool ExpandToItem(object? item)
    {
        return _collectionView.RevealHierarchyItem(item);
    }

    /// <summary>
    /// Returns whether an item is expanded.
    /// </summary>
    /// <param name="item">The item to check.</param>
    public bool IsItemExpanded(object? item)
    {
        return _collectionView.IsExpanded(item);
    }

    /// <summary>
    /// Returns whether an item has child items the table would show.
    /// </summary>
    /// <param name="item">The item to check.</param>
    public bool HasChildItems(object? item)
    {
        return _collectionView.HasChildren(item);
    }

    /// <summary>
    /// Returns the depth of an item in the tree: 0 for a root item, or -1 when no row shows the item.
    /// </summary>
    /// <param name="item">The item to look up.</param>
    public int GetItemLevel(object? item)
    {
        var index = item is null ? -1 : _collectionView.IndexOf(item);

        return index < 0 ? -1 : _collectionView.GetLevel(index);
    }

    /// <summary>
    /// Returns the item whose row an item's row is below, or <see langword="null"/> for a root item and for an
    /// item no row shows.
    /// </summary>
    /// <param name="item">The item to look up.</param>
    public object? GetParentItem(object? item)
    {
        var index = item is null ? -1 : _collectionView.IndexOf(item);
        var parent = index < 0 ? -1 : _collectionView.GetParentIndex(index);

        return parent < 0 ? null : _collectionView[parent];
    }

    /// <summary>
    /// Expands or collapses an item on behalf of the user or the application, raising the events.
    /// </summary>
    internal bool SetItemExpanded(object? item, bool isExpanded)
    {
        if (item is null || !_collectionView.IsHierarchical || _collectionView.IsExpanded(item) == isExpanded)
        {
            return false;
        }

        var level = GetItemLevel(item);
        var changing = new TableViewRowExpansionChangingEventArgs(item, level);

        if (isExpanded)
        {
            OnRowExpanding(changing);
        }
        else
        {
            OnRowCollapsing(changing);
        }

        if (changing.Cancel || !_collectionView.SetExpanded(item, isExpanded))
        {
            return false;
        }

        var changed = new TableViewRowExpansionChangedEventArgs(item, level);

        if (isExpanded)
        {
            OnRowExpanded(changed);
        }
        else
        {
            OnRowCollapsed(changed);
        }

        return true;
    }

    /// <summary>
    /// Returns the index of the column that shows the tree among the visible columns, or -1 when there is none.
    /// </summary>
    internal int GetHierarchyColumnIndex()
    {
        if (!_collectionView.IsHierarchical || Columns.VisibleColumns.Count == 0)
        {
            return -1;
        }

        if (HierarchyColumn is { Visibility: Visibility.Visible } column
            && ((TableViewColumnsCollection)Columns).GetVisibleColumnIndex(column, 0) is >= 0 and var index)
        {
            return index;
        }

        return 0;
    }

    private static void OnHierarchyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        (d as TableView)?.UpdateHierarchy();
    }

    private static void OnDefaultExpandedLevelsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            var levels = (int)e.NewValue;

            tableView._collectionView.SetDefaultExpandedLevels(levels < 0 ? int.MaxValue : levels, resetItems: false);
        }
    }

    private static void OnHierarchyVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        (d as TableView)?.RefreshHierarchyVisuals();
    }

    /// <summary>
    /// Tells the collection view how to read the tree, or that there is none.
    /// </summary>
    private void UpdateHierarchy()
    {
        var childrenSelector = ChildrenSelector;
        var childrenPath = ChildrenPath;
        var wasHierarchical = _collectionView.IsHierarchical;

        _hasChildrenAccessor = null;
        _childrenPropertyName = null;

        if (childrenSelector is null && string.IsNullOrWhiteSpace(childrenPath))
        {
            _collectionView.Hierarchy = null;
        }
        else
        {
            if (childrenSelector is null)
            {
                var accessor = new ItemPathAccessor(childrenPath!);

                childrenSelector = item => accessor.GetValue(item) as IEnumerable;
                _childrenPropertyName = childrenPath;
            }

            Func<object, bool?>? hasChildren = null;

            if (HasChildrenSelector is { } hasChildrenSelector)
            {
                hasChildren = item => hasChildrenSelector(item);
            }
            else if (!string.IsNullOrWhiteSpace(HasChildrenPath))
            {
                var accessor = _hasChildrenAccessor = new ItemPathAccessor(HasChildrenPath);

                hasChildren = item => accessor.GetValue(item) as bool?;
            }

            Func<object, bool?>? isExpanded = null;
            Func<object, bool, bool>? setIsExpanded = null;

            if (!string.IsNullOrWhiteSpace(IsExpandedPath))
            {
                var accessor = new ItemPathAccessor(IsExpandedPath);

                isExpanded = item => accessor.GetValue(item) as bool?;
                setIsExpanded = accessor.TrySetValue;
            }

            _collectionView.Hierarchy = new HierarchyDescription
            {
                Children = childrenSelector,
                HasChildren = hasChildren,
                IsExpanded = isExpanded,
                SetIsExpanded = setIsExpanded,
                ChildrenPropertyName = _childrenPropertyName,
                HasChildrenPropertyName = _hasChildrenAccessor is null ? null : HasChildrenPath,
                IsExpandedPropertyName = isExpanded is null ? null : IsExpandedPath,
            };
        }

        if (wasHierarchical != _collectionView.IsHierarchical)
        {
            // The rows of a flat table have no expander and no indent, and pooled rows keep what they had.
            RefreshHierarchyVisuals();
        }
    }

    /// <summary>
    /// Brings the expander and the indent of every row up to date.
    /// </summary>
    private void RefreshHierarchyVisuals()
    {
        foreach (var row in _rows)
        {
            row.RowPresenter?.UpdateHierarchy();
        }
    }

    /// <summary>
    /// Refreshes the expander of the row of an item whose expanded state changed in the collection view.
    /// </summary>
    private void OnRowExpansionChanged(int index)
    {
        if (ContainerFromIndex(index) is not TableViewRow row) return;

        row.RowPresenter?.UpdateHierarchy();
#if WINDOWS
        if (AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged) && FrameworkElementAutomationPeer.FromElement(row) is { } peer)
        {
            var isExpanded = _collectionView.IsRowExpanded(index);

            peer.RaisePropertyChangedEvent(
                ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
                isExpanded ? ExpandCollapseState.Collapsed : ExpandCollapseState.Expanded,
                isExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
        }
#endif
    }

    /// <summary>
    /// Refreshes the expander of an item's row when the property that says whether it has children changed.
    /// </summary>
    private void OnHierarchyItemPropertyChanged(TableViewRow? row, PropertyChangedEventArgs e)
    {
        if (row is null || !_collectionView.IsHierarchical) return;

        if (e.PropertyName == _childrenPropertyName || (_hasChildrenAccessor is not null && e.PropertyName == HasChildrenPath))
        {
            row.RowPresenter?.UpdateHierarchy();
        }
    }

    /// <summary>
    /// Returns the selected items among rows that are about to leave the view, or <see langword="null"/> when none is.
    /// </summary>
    private List<object>? GetSelectedItems(int index, IReadOnlyList<object?> items)
    {
        if (_rowSelection.Count == 0) return null;

        List<object>? selected = null;

        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is { } item && _rowSelection.Contains(index + i))
            {
                (selected ??= []).Add(item);
            }
        }

        return selected;
    }

    /// <summary>
    /// Moves what the table remembers by row index (the current cell, the selection anchors and the selected
    /// cells) with the rows, when rows are inserted into or removed from a tree.
    /// </summary>
    /// <param name="index">The index of the first row inserted or removed.</param>
    /// <param name="count">The number of rows: positive when inserted, negative when removed.</param>
    private void ShiftRowAnchors(int index, int count)
    {
        if (!_collectionView.IsHierarchical || count == 0) return;

        CurrentRowIndex = ShiftRow(CurrentRowIndex, index, count, out _);
        SelectionStartRowIndex = ShiftRow(SelectionStartRowIndex, index, count, out _);

        if (SelectionStartCellSlot is { } anchor)
        {
            SelectionStartCellSlot = ShiftRow(anchor.Row, index, count, out _) is { } row ? new(row, anchor.Column) : null;
        }

        ShiftSelectedCells(index, count);

        if (CurrentCellSlot is not { } current) return;

        var newRow = ShiftRow(current.Row, index, count, out var wasRemoved);

        if (wasRemoved)
        {
            // Its row is one of the removed ones: the row above them, the one they were below, takes over.
            CurrentCellSlot = newRow is { } parent ? new(parent, current.Column) : null;
        }
        else if (newRow != current.Row)
        {
            // The same cell at its new index. The rows show it as they are given their new indexes.
            _isAdjustingCurrentCell = true;

            try
            {
                CurrentCellSlot = newRow is { } row ? new(row, current.Column) : null;
            }
            finally
            {
                _isAdjustingCurrentCell = false;
            }
        }
    }

    private static int? ShiftRow(int? row, int index, int count, out bool wasRemoved)
    {
        wasRemoved = false;

        if (row is not { } value || value < index) return row;

        if (count > 0) return value + count;

        if (value >= index - count) return value + count;

        wasRemoved = true;

        return index > 0 ? index - 1 : null;
    }

    private void ShiftSelectedCells(int index, int count)
    {
        if (SelectedCellRanges.Count == 0) return;

        List<TableViewCellSlotRange>? shifted = null;

        foreach (var range in SelectedCellRanges)
        {
            if (range.LastRow >= index)
            {
                (shifted ??= []).Add(range);
            }
        }

        if (shifted is null) return;

        foreach (var range in shifted)
        {
            SelectedCellRanges.Remove(range);

            // The rows above the change stay, and the rows below it move by as many rows as were inserted or removed.
            var removedEnd = count < 0 ? index - count : index;
            var rowsAbove = Math.Max(0, index - range.FirstRow);
            var rowsBelow = Math.Max(0, range.LastRow - Math.Max(removedEnd, range.FirstRow) + 1);

            if (count < 0)
            {
                // What is left of the range closes up over the removed rows.
                if (rowsAbove + rowsBelow > 0)
                {
                    SelectedCellRanges.Add(new(Math.Min(range.FirstRow, index), range.FirstColumn, rowsAbove + rowsBelow, range.Columns));
                }

                continue;
            }

            if (rowsAbove > 0)
            {
                SelectedCellRanges.Add(new(range.FirstRow, range.FirstColumn, rowsAbove, range.Columns));
            }

            if (rowsBelow > 0)
            {
                SelectedCellRanges.Add(new(Math.Max(range.FirstRow, index) + count, range.FirstColumn, rowsBelow, range.Columns));
            }
        }

        OnCellSelectionChanged();
    }

    /// <summary>
    /// Handles the keys that expand and collapse the current row of a tree.
    /// </summary>
    /// <returns>Whether the key was used.</returns>
    internal bool HandleHierarchyKey(VirtualKey key, bool altKey)
    {
        if (!_collectionView.IsHierarchical || IsEditing) return false;

        var isRowUnit = LastSelectionUnit is TableViewSelectionUnit.Row;
        var row = (isRowUnit ? CurrentRowIndex : CurrentCellSlot?.Row) ?? -1;

        if (row < 0 || row >= _collectionView.Count || _collectionView[row] is not { } item) return false;

        if (FlowDirection is FlowDirection.RightToLeft)
        {
            key = key switch { VirtualKey.Left => VirtualKey.Right, VirtualKey.Right => VirtualKey.Left, _ => key };
        }

        switch (key)
        {
            case VirtualKey.Add:
            case VirtualKey.Right when altKey:
                return _collectionView.HasChildren(item) && (SetItemExpanded(item, true) || _collectionView.IsRowExpanded(row));

            case VirtualKey.Subtract:
            case VirtualKey.Left when altKey:
                return _collectionView.IsRowExpanded(row) && (SetItemExpanded(item, false) || true);

            // With whole rows selected the arrows walk the tree, as they do in a tree view.
            case VirtualKey.Right when isRowUnit:
                if (!_collectionView.HasChildren(item)) return true;

                if (!_collectionView.IsRowExpanded(row))
                {
                    SetItemExpanded(item, true);
                }
                else if (row + 1 < _collectionView.Count && _collectionView.GetLevel(row + 1) > _collectionView.GetLevel(row))
                {
                    MakeSelection(new TableViewCellSlot(row + 1, CurrentCellSlot?.Column ?? -1), false);
                }

                return true;

            case VirtualKey.Left when isRowUnit:
                if (_collectionView.IsRowExpanded(row) && _collectionView.HasChildren(item))
                {
                    SetItemExpanded(item, false);
                }
                else if (_collectionView.GetParentIndex(row) is >= 0 and var parent)
                {
                    MakeSelection(new TableViewCellSlot(parent, CurrentCellSlot?.Column ?? -1), false);
                }

                return true;
        }

        return false;
    }

    /// <summary>
    /// Reads and writes a property path on items of any type, keeping the compiled accessors of each type it meets.
    /// </summary>
    /// <remarks>
    /// The items of a tree are often of several types, such as folders and files, and an accessor is compiled for
    /// the type it was first used with. The cache holds one entry per item type.
    /// </remarks>
    private sealed class ItemPathAccessor(string path)
    {
        private readonly Dictionary<Type, Func<object, object?>?> _getters = [];
        private readonly Dictionary<Type, Action<object, object?>?> _setters = [];
        private Type? _lastType;
        private Func<object, object?>? _lastGetter;

        public object? GetValue(object item)
        {
            var type = item.GetType();

            if (!ReferenceEquals(type, _lastType))
            {
                if (!_getters.TryGetValue(type, out var getter))
                {
                    _getters[type] = getter = item.GetCompiledValueGetter(path);
                }

                _lastType = type;
                _lastGetter = getter;
            }

            return _lastGetter?.Invoke(item);
        }

        public bool TrySetValue(object item, bool value)
        {
            var type = item.GetType();

            if (!_setters.TryGetValue(type, out var setter))
            {
                _setters[type] = setter = item.GetCompiledValueSetter(path);
            }

            if (setter is null) return false;

            try
            {
                setter(item, value);
                return true;
            }
            catch (Exception)
            {
                // A property without a setter: the table keeps the state itself.
                _setters[type] = null;
                return false;
            }
        }
    }
}
