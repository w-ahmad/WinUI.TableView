using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Windows.Foundation.Collections;
using WinUI.TableView.Helpers;

namespace WinUI.TableView;

/// <summary>
/// The tree a <see cref="CollectionView"/> shows: its source holds the root items, and the items below them come
/// from <see cref="HierarchyDescription.Children"/>.
/// </summary>
/// <remarks>
/// The view stays one flat list. It holds every root and, after each expanded item, that item's children, so the
/// rows, the selection and the clipboard keep working by item index. A second list holds each row's depth. Sorting
/// orders the items that share a parent, and a filter keeps an item that passes it or has a descendant that does.
/// Only the children of expanded items are read, so the cost of the view follows the rows it shows and not the
/// size of the tree.
/// </remarks>
partial class CollectionView
{
    /// <summary>
    /// The depth below which rows are neither expanded nor searched, which also ends a tree that never does.
    /// </summary>
    internal const int MaxHierarchyDepth = 512;

    private const int ExpandedFlag = 1 << 30;

    // The depth of each row of _view, with ExpandedFlag set on the rows whose children follow them. Empty when flat.
    private readonly List<int> _levels = [];
    private readonly Dictionary<object, HierarchyNode> _expandedNodes = new(ReferenceEqualityComparer.Instance);
    private readonly ConditionalWeakTable<object, TValue<bool>> _expansionStates = [];
    private readonly HashSet<object> _hierarchyPath = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<object> _filterPath = new(ReferenceEqualityComparer.Instance);

    // Whether an item that fails the filters has a descendant that passes them. Kept while the filters and the
    // tree stay as they are, since every row asks as it is shown.
    private readonly Dictionary<object, bool> _subtreeFilterCache = new(ReferenceEqualityComparer.Instance);
    private readonly List<int> _scratchIndexes = [];
    private readonly List<int> _scratchOccurrences = [];
    private bool _isWritingExpansion;

    /// <summary>
    /// Gets or sets how the view reads a tree out of its items, or <see langword="null"/> for a flat list.
    /// </summary>
    internal HierarchyDescription? Hierarchy
    {
        get;
        set
        {
            if (ReferenceEquals(field, value)) return;

            field = value;

            if (_deferCounter > 0) return;

            HandleSourceChanged();
        }
    }

    /// <summary>
    /// Gets a value indicating whether the view shows a tree.
    /// </summary>
    internal bool IsHierarchical => Hierarchy is not null;

    /// <summary>
    /// Gets or sets the number of levels that are expanded unless an item says otherwise.
    /// </summary>
    internal int DefaultExpandedLevels { get; private set; }

    /// <summary>
    /// Returns the depth of the row at an index, which is 0 for a root and in a flat view.
    /// </summary>
    internal int GetLevel(int index)
    {
        return (uint)index < (uint)_levels.Count ? _levels[index] & ~ExpandedFlag : 0;
    }

    /// <summary>
    /// Returns whether the row at an index shows its children.
    /// </summary>
    internal bool IsRowExpanded(int index)
    {
        return (uint)index < (uint)_levels.Count && (_levels[index] & ExpandedFlag) != 0;
    }

    /// <summary>
    /// Returns the index of the row a row is a child of, or -1 for a root.
    /// </summary>
    internal int GetParentIndex(int index)
    {
        if ((uint)index >= (uint)_levels.Count) return -1;

        var level = GetLevel(index);

        if (level == 0) return -1;

        for (var i = index - 1; i >= 0; i--)
        {
            if (GetLevel(i) < level) return i;
        }

        return -1;
    }

    /// <summary>
    /// Returns the index after the last row below the row at an index.
    /// </summary>
    internal int GetSubtreeEnd(int index)
    {
        var level = GetLevel(index);
        var end = index + 1;

        while (end < _levels.Count && GetLevel(end) > level)
        {
            end++;
        }

        return end;
    }

    /// <summary>
    /// Returns whether an item has children the view would show.
    /// </summary>
    internal bool HasChildren(object? item)
    {
        if (item is null || Hierarchy is not { } hierarchy) return false;

        // A hint stands for children that are not loaded yet, so it is not checked against the filters.
        if (hierarchy.HasChildren?.Invoke(item) is { } hasChildren) return hasChildren;

        if (GetChildrenSource(item) is not { } children) return false;

        if (_filterDescriptions.Count == 0 && children is ICollection { Count: var count }) return count > 0;

        foreach (var child in children)
        {
            if (PassesHierarchyFilters(child)) return true;
        }

        return false;
    }

    /// <summary>
    /// Returns the children collection of an item, or <see langword="null"/> when it has none.
    /// </summary>
    internal IEnumerable? GetChildrenSource(object item)
    {
        // A string is a sequence of characters, never of rows.
        return Hierarchy?.Children(item) is { } children and not string ? children : null;
    }

    /// <summary>
    /// Returns whether an item is expanded, whether or not a row shows it.
    /// </summary>
    internal bool IsExpanded(object? item)
    {
        if (item is null || Hierarchy is null) return false;

        var index = IndexOfReference(item);

        return index >= 0 ? IsRowExpanded(index) : IsHiddenNodeExpanded(item);
    }

    /// <summary>
    /// Expands or collapses an item, in every row that shows it. An item no row shows keeps the state for when one does.
    /// </summary>
    /// <returns>Whether the state of the item changed.</returns>
    internal bool SetExpanded(object? item, bool isExpanded)
    {
        if (item is null or ValueType || Hierarchy is null) return false;

        var index = IndexOfReference(item);
        var wasExpanded = index >= 0 ? IsRowExpanded(index) : IsHiddenNodeExpanded(item);

        if (wasExpanded == isExpanded && (index < 0 || IsNodeExpanded(item, GetLevel(index)) == isExpanded))
        {
            return false;
        }

        WriteExpansionState(item, isExpanded);

        if (_deferCounter > 0 || index < 0) return true;

        if (GroupDescriptions.Count > 0)
        {
            HandleGroupChanged();
            return true;
        }

        CollectOccurrences(item, index, expandedOnly: false);

        // Last first, so a change does not move the rows still to do.
        for (var i = _scratchOccurrences.Count - 1; i >= 0; i--)
        {
            if (isExpanded)
            {
                ExpandRow(_scratchOccurrences[i]);
            }
            else
            {
                CollapseRow(_scratchOccurrences[i]);
            }
        }

        return true;
    }

    /// <summary>
    /// Sets how many levels are expanded by default and, with <paramref name="resetItems"/>, forgets what single
    /// items were set to, so every item follows the default.
    /// </summary>
    internal void SetDefaultExpandedLevels(int levels, bool resetItems)
    {
        levels = Math.Max(0, levels);

        if (DefaultExpandedLevels == levels && !resetItems) return;

        DefaultExpandedLevels = levels;

        if (resetItems)
        {
            _expansionStates.Clear();

            if (Hierarchy is { SetIsExpanded: not null })
            {
                WriteExpansionStates(Source, 0);
            }
        }

        if (!IsHierarchical || _deferCounter > 0) return;

        RefreshHierarchy();
    }

    /// <summary>
    /// Expands the collapsed items an item is below. Returns whether the item is in the tree.
    /// </summary>
    internal bool RevealHierarchyItem(object? item)
    {
        if (item is null || Hierarchy is null || IndexOfReference(item) >= 0) return item is not null && Hierarchy is not null;

        var path = new List<object>();

        if (!FindPath(_groupingSourceItems, item, path, 0)) return false;

        using (DeferRefresh())
        {
            foreach (var ancestor in path)
            {
                SetExpanded(ancestor, true);
            }
        }

        return true;
    }

    /// <summary>
    /// Returns every item of the tree under <paramref name="roots"/>, each before its children, whatever is
    /// expanded, filtered or sorted.
    /// </summary>
    internal IEnumerable<object?> EnumerateHierarchy(IEnumerable roots)
    {
        var path = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var pending = new Stack<IEnumerator>();
        var parents = new Stack<object?>();

        pending.Push(roots.GetEnumerator());
        parents.Push(null);

        while (pending.Count > 0)
        {
            var enumerator = pending.Peek();

            if (!enumerator.MoveNext())
            {
                (enumerator as IDisposable)?.Dispose();
                pending.Pop();

                if (parents.Pop() is { } parent)
                {
                    path.Remove(parent);
                }

                continue;
            }

            var item = enumerator.Current;

            yield return item;

            if (item is not null and not ValueType
                && pending.Count < MaxHierarchyDepth
                && GetChildrenSource(item) is { } children
                && path.Add(item))
            {
                pending.Push(children.GetEnumerator());
                parents.Push(item);
            }
        }
    }

    private bool FindPath(IEnumerable items, object target, List<object> path, int depth)
    {
        foreach (var item in items)
        {
            if (ReferenceEquals(item, target)) return true;

            if (item is null or ValueType || depth >= MaxHierarchyDepth || !_filterPath.Add(item)) continue;

            path.Add(item);

            var found = GetChildrenSource(item) is { } children && FindPath(children, target, path, depth + 1);

            _filterPath.Remove(item);

            if (found) return true;

            path.RemoveAt(path.Count - 1);
        }

        return false;
    }

    private bool IsNodeExpanded(object item, int level)
    {
        if (Hierarchy?.IsExpanded?.Invoke(item) is { } stated) return stated;

        return _expansionStates.TryGetValue(item, out var state) ? state.Value : level < DefaultExpandedLevels;
    }

    // No row shows the item, so its depth, which the default goes by, has to be looked up.
    private bool IsHiddenNodeExpanded(object item)
    {
        if (Hierarchy?.IsExpanded?.Invoke(item) is { } stated) return stated;

        if (_expansionStates.TryGetValue(item, out var state)) return state.Value;

        if (DefaultExpandedLevels is 0 or int.MaxValue) return DefaultExpandedLevels > 0;

        var path = new List<object>();

        return FindPath(Source, item, path, 0) && path.Count < DefaultExpandedLevels;
    }

    private void WriteExpansionState(object item, bool isExpanded)
    {
        _isWritingExpansion = true;

        try
        {
            if (Hierarchy?.SetIsExpanded?.Invoke(item, isExpanded) is true) return;
        }
        finally
        {
            _isWritingExpansion = false;
        }

        _expansionStates.AddOrUpdate(item, isExpanded);
    }

    // Brings the items that keep their own state in line with the default, in the whole tree.
    private void WriteExpansionStates(IEnumerable items, int level)
    {
        if (level >= MaxHierarchyDepth) return;

        foreach (var item in items)
        {
            if (item is null or ValueType || !_filterPath.Add(item)) continue;

            var isExpanded = level < DefaultExpandedLevels;

            if (Hierarchy?.IsExpanded?.Invoke(item) is { } stated && stated != isExpanded)
            {
                WriteExpansionState(item, isExpanded);
            }

            if (GetChildrenSource(item) is { } children)
            {
                WriteExpansionStates(children, level + 1);
            }

            _filterPath.Remove(item);
        }
    }

    /// <summary>
    /// Rebuilds the rows from the roots the view already holds, and reports a reset.
    /// </summary>
    private void RefreshHierarchy()
    {
        if (GroupDescriptions.Count > 0)
        {
            HandleGroupChanged();
            return;
        }

        var currentItem = CurrentItem;

        // The rows that stay keep their selection, as they do when a filter changes.
        IsResettingForFilter = true;

        try
        {
            RebuildFlatView();
            OnVectorChanged(new VectorChangedEventArgs(CollectionChange.Reset));
        }
        finally
        {
            IsResettingForFilter = false;
        }

        MoveCurrentTo(currentItem);
    }

    /// <summary>
    /// Rebuilds the view after a change to the tree that a filter can turn into any number of rows coming or
    /// going, keeping the selected rows that stay.
    /// </summary>
    private void RefreshFilteredHierarchy()
    {
        IsResettingForFilter = true;

        try
        {
            HandleSourceChanged();
        }
        finally
        {
            IsResettingForFilter = false;
        }
    }

    private bool PassesViewFilters(object? item)
    {
        return IsHierarchical ? PassesHierarchyFilters(item) : PassesFilters(item);
    }

    // An item stays when it passes the filters or, so that the path to a match stays, when a descendant does.
    private bool PassesHierarchyFilters(object? item, int depth = 0)
    {
        if (PassesFilters(item)) return true;

        if (item is null or ValueType || depth >= MaxHierarchyDepth) return false;

        if (_subtreeFilterCache.TryGetValue(item, out var cached)) return cached;

        var passes = false;

        if (_filterPath.Add(item))
        {
            if (GetChildrenSource(item) is { } children)
            {
                foreach (var child in children)
                {
                    if (PassesHierarchyFilters(child, depth + 1))
                    {
                        passes = true;
                        break;
                    }
                }
            }

            _filterPath.Remove(item);
            _subtreeFilterCache[item] = passes;
        }

        return passes;
    }

    /// <summary>
    /// Empties the view, and lets go of the children collections its rows came from.
    /// </summary>
    private void ClearView()
    {
        ReleaseAllNodes();
        _view.Clear();
        _levels.Clear();
    }

    /// <summary>
    /// Adds root items to the view: as they are, or each followed by the rows below it.
    /// </summary>
    private void AppendRoots(List<object?> roots)
    {
        if (!IsHierarchical)
        {
            _view.AddRange(roots);
            return;
        }

        for (var i = 0; i < roots.Count; i++)
        {
            AppendSubtree(_view, _levels, roots[i], 0);
        }
    }

    private void AppendSubtree(List<object?> rows, List<int> levels, object? item, int level)
    {
        var position = rows.Count;

        rows.Add(item);
        levels.Add(level);

        if (item is null or ValueType
            || level >= MaxHierarchyDepth - 1
            || !IsNodeExpanded(item, level)
            || !_hierarchyPath.Add(item)) // an item below itself is shown, and not expanded again
        {
            return;
        }

        levels[position] = level | ExpandedFlag;
        AppendChildren(rows, levels, AcquireNode(item), level + 1);
        _hierarchyPath.Remove(item);
    }

    private void AppendChildren(List<object?> rows, List<int> levels, HierarchyNode? node, int level)
    {
        if (node is not { Children: { Count: > 0 } children }) return;

        var isFiltered = _filterDescriptions.Count > 0;
        var isSorted = _sortDescriptions.Count > 0;

        if (isFiltered || isSorted)
        {
            var shaped = new List<object?>(children.Count);

            foreach (var child in children)
            {
                if (!isFiltered || PassesHierarchyFilters(child))
                {
                    shaped.Add(child);
                }
            }

            if (isSorted)
            {
                SortItems(shaped);
            }

            children = shaped;
        }

        // By index: reading the rows below a child runs the application's code, which the snapshot has to survive.
        for (var i = 0; i < children.Count; i++)
        {
            AppendSubtree(rows, levels, children[i], level);
        }
    }

    /// <summary>
    /// Shows the children of the row at an index.
    /// </summary>
    private void ExpandRow(int index)
    {
        if (IsRowExpanded(index) || _view[index] is not { } item) return;

        var level = GetLevel(index);

        if (level >= MaxHierarchyDepth - 1) return;

        var rows = new List<object?>();
        var levels = new List<int>();

        CollectAncestors(index);

        if (_hierarchyPath.Add(item))
        {
            _levels[index] = level | ExpandedFlag;
            AppendChildren(rows, levels, AcquireNode(item), level + 1);
        }

        _hierarchyPath.Clear();
        InsertRows(index + 1, rows, levels);
        RowExpansionChanged?.Invoke(index);
    }

    /// <summary>
    /// Takes the rows below the row at an index out of the view.
    /// </summary>
    private void CollapseRow(int index)
    {
        if (!IsRowExpanded(index)) return;

        _levels[index] = GetLevel(index);

        if (_view[index] is { } item)
        {
            ReleaseNode(item);
        }

        RemoveRows(index + 1, GetSubtreeEnd(index) - index - 1);
        RowExpansionChanged?.Invoke(index);
    }

    // Puts the items the row at an index is below on the path, so a row built below it does not repeat one.
    private void CollectAncestors(int index)
    {
        _hierarchyPath.Clear();

        for (var parent = GetParentIndex(index); parent >= 0; parent = GetParentIndex(parent))
        {
            if (_view[parent] is { } ancestor)
            {
                _hierarchyPath.Add(ancestor);
            }
        }
    }

    private void InsertRows(int index, List<object?> rows, List<int> levels)
    {
        if (rows.Count == 0) return;

        _view.InsertRange(index, rows);
        _levels.InsertRange(index, levels);

        if (index <= CurrentPosition)
        {
            CurrentPosition += rows.Count;
        }

        OnVectorChanged(new VectorChangedEventArgs(CollectionChange.ItemInserted, index, rows[0], rows));
    }

    private void RemoveRows(int index, int count, bool releaseNodes = true)
    {
        if (count <= 0) return;

        if (releaseNodes && _expandedNodes.Count > 0)
        {
            for (var i = index; i < index + count; i++)
            {
                if (IsRowExpanded(i) && _view[i] is { } item)
                {
                    ReleaseNode(item);
                }
            }
        }

        var first = _view[index];
        var removed = count > 1 ? _view.GetRange(index, count) : null;

        _view.RemoveRange(index, count);
        _levels.RemoveRange(index, count);

        if (CurrentPosition >= index + count)
        {
            CurrentPosition -= count;
        }
        else if (CurrentPosition >= index)
        {
            CurrentPosition = index - 1;
        }

        OnVectorChanged(new VectorChangedEventArgs(CollectionChange.ItemRemoved, index, first, removed));
    }

    private int IndexOfReference(object item, int start = 0)
    {
        for (var i = start; i < _view.Count; i++)
        {
            if (ReferenceEquals(_view[i], item)) return i;
        }

        return -1;
    }

    // Fills _scratchOccurrences with the rows that show an item. An item is in several when the tree lists it more than once.
    private void CollectOccurrences(object item, int first, bool expandedOnly)
    {
        _scratchOccurrences.Clear();

        for (var i = first; i >= 0; i = IndexOfReference(item, i + 1))
        {
            if (!expandedOnly || IsRowExpanded(i))
            {
                _scratchOccurrences.Add(i);
            }
        }
    }

    // Fills _scratchIndexes with the rows directly below a row, or the roots for -1, and returns where they end.
    private int CollectChildRows(int parentIndex)
    {
        var level = parentIndex < 0 ? 0 : GetLevel(parentIndex) + 1;
        var end = parentIndex < 0 ? _view.Count : GetSubtreeEnd(parentIndex);

        _scratchIndexes.Clear();

        for (var i = parentIndex + 1; i < end; i++)
        {
            if (GetLevel(i) == level)
            {
                _scratchIndexes.Add(i);
            }
        }

        return end;
    }

    /// <summary>
    /// Returns the index of the row of the root at a position among the roots, or the row count past the last one.
    /// </summary>
    private int GetRootRowIndex(int rootIndex)
    {
        // With nothing expanded the rows are the roots.
        if (_view.Count == _levels.Count && !HasExpandedRows()) return Math.Min(rootIndex, _view.Count);

        var roots = 0;

        for (var i = 0; i < _levels.Count; i++)
        {
            if ((_levels[i] & ~ExpandedFlag) == 0 && roots++ == rootIndex) return i;
        }

        return _levels.Count;

        bool HasExpandedRows()
        {
            foreach (var level in _levels)
            {
                if (level != 0) return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Shows a root that was added to the roots at a position, with the rows below it.
    /// </summary>
    private void InsertRootRows(int rootIndex, object? root)
    {
        var rows = new List<object?>();
        var levels = new List<int>();

        _hierarchyPath.Clear();
        AppendSubtree(rows, levels, root, 0);
        InsertRows(GetRootRowIndex(rootIndex), rows, levels);
    }

    /// <summary>
    /// Takes the root that was at a position among the roots, and the rows below it, out of the view.
    /// </summary>
    private void RemoveRootRows(int rootIndex)
    {
        var index = GetRootRowIndex(rootIndex);

        if (index < _view.Count)
        {
            RemoveRows(index, GetSubtreeEnd(index) - index);
        }
    }

    private HierarchyNode? AcquireNode(object item)
    {
        if (_expandedNodes.TryGetValue(item, out var node))
        {
            node.Occurrences++;
            return node;
        }

        node = new HierarchyNode(this, item);
        node.Load();

        // Without a collection there is nothing to listen to or to show.
        if (node.Source is null) return null;

        node.Occurrences = 1;
        _expandedNodes[item] = node;

        return node;
    }

    private void ReleaseNode(object item)
    {
        if (_expandedNodes.TryGetValue(item, out var node) && --node.Occurrences <= 0)
        {
            node.Unsubscribe();
            _expandedNodes.Remove(item);
        }
    }

    // Whether the children of an expanded item are no longer the ones its rows were built from.
    private bool HaveNodesChanged()
    {
        foreach (var node in _expandedNodes.Values)
        {
            if (!ReferenceEquals(GetChildrenSource(node.Item), node.Source)) return true;

            var index = 0;

            foreach (var child in node.Source!)
            {
                if (index >= node.Children.Count || !ItemIdentityComparer.Instance.Equals(node.Children[index], child)) return true;

                index++;
            }

            if (index != node.Children.Count) return true;
        }

        return false;
    }

    /// <summary>
    /// Starts or stops listening to the children of the expanded items, as <see cref="AllowLiveShaping"/> says.
    /// </summary>
    private void UpdateNodesLiveShaping()
    {
        foreach (var node in _expandedNodes.Values)
        {
            if (!node.IsSubscribed) continue;

            if (AllowLiveShaping)
            {
                AttachPropertyChangedHandlers(node.Children);
            }
            else
            {
                DetachPropertyChangedHandlers(node.Children);
            }
        }
    }

    private void ReleaseAllNodes()
    {
        foreach (var node in _expandedNodes.Values)
        {
            node.Unsubscribe();
        }

        _expandedNodes.Clear();
        _hierarchyPath.Clear();
    }

    private void UnsubscribeNodes()
    {
        foreach (var node in _expandedNodes.Values)
        {
            node.Unsubscribe();
        }
    }

    /// <summary>
    /// Starts listening to the tree again after <see cref="DetachFromSource"/>. The view is left alone when the
    /// tree still produces the rows it holds.
    /// </summary>
    /// <returns><see langword="true"/> if the view has been reset.</returns>
    private bool AttachHierarchy(List<object?[]>? detachedGroupKeys)
    {
        _subtreeFilterCache.Clear();

        if (GroupDescriptions.Count > 0)
        {
            var items = GetFilteredSortedItems();

            if (_groupingSourceItems.SequenceEqual(items, ItemIdentityComparer.Instance)
                && HaveSameGroupKeys(detachedGroupKeys, GetGroupKeys())
                && !HaveNodesChanged())
            {
                foreach (var node in _expandedNodes.Values)
                {
                    node.Subscribe();
                }

                return false;
            }
        }
        else
        {
            var roots = GetFilteredSortedItems();
            var rows = new List<object?>(_view.Count);
            var levels = new List<int>(_levels.Count);

            // The nodes built here listen to the tree, which the ones from before the detach no longer do.
            _expandedNodes.Clear();
            _hierarchyPath.Clear();

            foreach (var root in roots)
            {
                AppendSubtree(rows, levels, root, 0);
            }

            if (levels.SequenceEqual(_levels) && rows.SequenceEqual(_view, ItemIdentityComparer.Instance))
            {
                return false;
            }
        }

        HandleSourceChanged();
        return true;
    }

    /// <summary>
    /// Follows a change of a property of an item of the tree: its expansion, its children, and its place under
    /// the filters and the sorting.
    /// </summary>
    private void ApplyHierarchyItemChange(object item, PropertyChangedEventArgs e)
    {
        if (Hierarchy is not { } hierarchy) return;

        var propertyName = e.PropertyName;

        if (propertyName == hierarchy.IsExpandedPropertyName && !_isWritingExpansion && hierarchy.IsExpanded?.Invoke(item) is { } isExpanded)
        {
            ApplyExpansion(item, isExpanded);
        }

        if (propertyName == hierarchy.ChildrenPropertyName)
        {
            ReloadChildren(item);
        }

        if (FilterDescriptions.Any(fd => string.IsNullOrEmpty(fd.PropertyName) || fd.PropertyName == propertyName))
        {
            // A change to one item can bring in or take out every item above it.
            RefreshFilteredHierarchy();
            return;
        }

        if (!SortDescriptions.Any(sd => string.IsNullOrEmpty(sd.PropertyName) || sd.PropertyName == propertyName))
        {
            return;
        }

        if (GroupDescriptions.Count > 0)
        {
            var rootIndex = _groupingSourceItems.IndexOf(item);

            if (rootIndex >= 0)
            {
                _groupingSourceItems.RemoveAt(rootIndex);
                rootIndex = _groupingSourceItems.BinarySearch(item, this);
                _groupingSourceItems.Insert(rootIndex < 0 ? ~rootIndex : rootIndex, item);
            }

            HandleGroupChanged();
            return;
        }

        var first = IndexOfReference(item);

        if (first < 0) return;

        CollectOccurrences(item, first, expandedOnly: false);

        var occurrences = _scratchOccurrences.Count == 1 ? null : _scratchOccurrences.ToArray();

        if (occurrences is null)
        {
            MoveRowToSortedPosition(first, item);
            return;
        }

        for (var i = occurrences.Length - 1; i >= 0; i--)
        {
            MoveRowToSortedPosition(occurrences[i], item);
        }
    }

    // The item changed its own state, so only the rows follow.
    private void ApplyExpansion(object item, bool isExpanded)
    {
        var first = IndexOfReference(item);

        if (first < 0 || _deferCounter > 0) return;

        if (GroupDescriptions.Count > 0)
        {
            if (IsRowExpanded(first) != isExpanded)
            {
                HandleGroupChanged();
            }

            return;
        }

        CollectOccurrences(item, first, expandedOnly: false);

        for (var i = _scratchOccurrences.Count - 1; i >= 0; i--)
        {
            if (isExpanded)
            {
                ExpandRow(_scratchOccurrences[i]);
            }
            else
            {
                CollapseRow(_scratchOccurrences[i]);
            }
        }
    }

    /// <summary>
    /// Moves a row, with the rows below it, to where the sorting puts it among the rows that share its parent.
    /// </summary>
    private void MoveRowToSortedPosition(int index, object item)
    {
        var level = GetLevel(index);
        var end = CollectChildRows(GetParentIndex(index));
        var siblings = _scratchIndexes;
        var position = siblings.BinarySearch(index);

        if (position < 0) return;

        var isInOrder = (position == 0 || Compare(_view[siblings[position - 1]], item) <= 0)
            && (position == siblings.Count - 1 || Compare(item, _view[siblings[position + 1]]) <= 0);

        // The usual case: the value changed and the row is still where it belongs.
        if (isInOrder) return;

        siblings.RemoveAt(position);

        var low = 0;
        var high = siblings.Count;

        while (low < high)
        {
            var middle = low + ((high - low) >> 1);

            if (Compare(_view[siblings[middle]], item) <= 0)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        var size = GetSubtreeEnd(index) - index;
        var target = low < siblings.Count ? siblings[low] : end;
        var rows = _view.GetRange(index, size);
        var levels = _levels.GetRange(index, size);

        if (level == 0)
        {
            // The roots are kept in the order of their rows.
            _groupingSourceItems.RemoveAt(position);
            _groupingSourceItems.Insert(low, item);
        }

        RemoveRows(index, size, releaseNodes: false);
        InsertRows(target > index ? target - size : target, rows, levels);
    }

    // Gets ready for a change to the rows below an item. A view that is deferred, grouped or filtered is rebuilt
    // instead, and false is returned.
    private bool BeginChildrenChange()
    {
        _subtreeFilterCache.Clear();

        if (_deferCounter > 0) return false;

        if (GroupDescriptions.Count > 0)
        {
            HandleGroupChanged();
            return false;
        }

        if (_filterDescriptions.Count > 0)
        {
            RefreshFilteredHierarchy();
            return false;
        }

        return true;
    }

    private void OnChildAdded(HierarchyNode node, int index, object? child)
    {
        if (index < 0 || index > node.Children.Count)
        {
            index = node.Children.Count;
        }

        node.Children.Insert(index, child);

        if (node.IsSubscribed && AllowLiveShaping && child is INotifyPropertyChanged observable)
        {
            observable.PropertyChanged += OnItemPropertyChanged;
        }

        if (!BeginChildrenChange()) return;

        CollectOccurrences(node.Item, IndexOfReference(node.Item), expandedOnly: true);

        var occurrences = _scratchOccurrences.ToArray();

        for (var i = occurrences.Length - 1; i >= 0; i--)
        {
            var parentIndex = occurrences[i];
            var end = CollectChildRows(parentIndex);
            var position = Math.Min(index, _scratchIndexes.Count);

            if (_sortDescriptions.Count > 0)
            {
                var low = 0;
                var high = _scratchIndexes.Count;

                while (low < high)
                {
                    var middle = low + ((high - low) >> 1);

                    if (Compare(_view[_scratchIndexes[middle]], child) <= 0)
                    {
                        low = middle + 1;
                    }
                    else
                    {
                        high = middle;
                    }
                }

                position = low;
            }

            var target = position < _scratchIndexes.Count ? _scratchIndexes[position] : end;
            var rows = new List<object?>();
            var levels = new List<int>();

            CollectAncestors(parentIndex);
            _hierarchyPath.Add(node.Item);
            AppendSubtree(rows, levels, child, GetLevel(parentIndex) + 1);
            _hierarchyPath.Clear();
            InsertRows(target, rows, levels);
        }
    }

    private void OnChildRemoved(HierarchyNode node, int index, object? child)
    {
        if (index < 0 || index >= node.Children.Count || !ReferenceEquals(node.Children[index], child))
        {
            index = -1;

            for (var i = 0; i < node.Children.Count; i++)
            {
                if (ReferenceEquals(node.Children[i], child))
                {
                    index = i;
                    break;
                }
            }
        }

        if (index >= 0)
        {
            node.Children.RemoveAt(index);

            if (node.IsSubscribed && child is INotifyPropertyChanged observable)
            {
                observable.PropertyChanged -= OnItemPropertyChanged;
            }
        }

        if (!BeginChildrenChange()) return;

        CollectOccurrences(node.Item, IndexOfReference(node.Item), expandedOnly: true);

        var occurrences = _scratchOccurrences.ToArray();

        for (var i = occurrences.Length - 1; i >= 0; i--)
        {
            CollectChildRows(occurrences[i]);

            foreach (var row in _scratchIndexes)
            {
                if (ReferenceEquals(_view[row], child))
                {
                    RemoveRows(row, GetSubtreeEnd(row) - row);
                    break;
                }
            }
        }
    }

    private void OnChildrenReset(HierarchyNode node)
    {
        node.Load();

        if (!BeginChildrenChange()) return;

        ReplaceChildRows(node);
    }

    // Shows the children a node has now in place of the rows below every row of its item.
    private void ReplaceChildRows(HierarchyNode node)
    {
        CollectOccurrences(node.Item, IndexOfReference(node.Item), expandedOnly: true);

        var occurrences = _scratchOccurrences.ToArray();

        for (var i = occurrences.Length - 1; i >= 0; i--)
        {
            var index = occurrences[i];
            var rows = new List<object?>();
            var levels = new List<int>();

            RemoveRows(index + 1, GetSubtreeEnd(index) - index - 1);
            CollectAncestors(index);
            _hierarchyPath.Add(node.Item);
            AppendChildren(rows, levels, node, GetLevel(index) + 1);
            _hierarchyPath.Clear();
            InsertRows(index + 1, rows, levels);
        }
    }

    /// <summary>
    /// Reads the children of an item again, after the item was given another collection.
    /// </summary>
    private void ReloadChildren(object item)
    {
        var first = IndexOfReference(item);

        _subtreeFilterCache.Clear();

        if (first < 0 || _deferCounter > 0) return;

        if (_expandedNodes.TryGetValue(item, out var node))
        {
            OnChildrenReset(node);
            return;
        }

        // Its rows were expanded with no collection to show.
        CollectOccurrences(item, first, expandedOnly: true);

        if (_scratchOccurrences.Count == 0 || AcquireNode(item) is not { } acquired) return;

        acquired.Occurrences = _scratchOccurrences.Count;

        if (BeginChildrenChange())
        {
            ReplaceChildRows(acquired);
        }
    }

    /// <summary>
    /// The children of an item whose rows are expanded: the collection they came from, and the children as last read.
    /// </summary>
    private sealed class HierarchyNode(CollectionView owner, object item)
    {
        public object Item => item;

        /// <summary>The number of rows that show the item expanded.</summary>
        public int Occurrences { get; set; }

        public IEnumerable? Source { get; private set; }

        /// <summary>The children as last read, which is what the view listens to and compares a change against.</summary>
        public List<object?> Children { get; } = [];

        public bool IsSubscribed { get; private set; }

        public void Load()
        {
            Unsubscribe();

            Source = owner.GetChildrenSource(item);
            Children.Clear();

            if (Source is not null)
            {
                foreach (var child in Source)
                {
                    Children.Add(child);
                }
            }

            Subscribe();
        }

        public void Subscribe()
        {
            // Nothing is listened to while the view is detached from its source.
            if (IsSubscribed || owner._isSourceDetached || Source is null) return;

            IsSubscribed = true;

            if (Source is INotifyCollectionChanged observable)
            {
                observable.CollectionChanged += OnCollectionChanged;
            }
            else if (Source is IObservableVector<object> vector)
            {
                vector.VectorChanged += OnVectorChanged;
            }

            owner.AttachPropertyChangedHandlers(Children);
        }

        public void Unsubscribe()
        {
            if (!IsSubscribed) return;

            IsSubscribed = false;

            if (Source is INotifyCollectionChanged observable)
            {
                observable.CollectionChanged -= OnCollectionChanged;
            }
            else if (Source is IObservableVector<object> vector)
            {
                vector.VectorChanged -= OnVectorChanged;
            }

            owner.DetachPropertyChangedHandlers(Children);
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add when e.NewItems is { Count: 1 }:
                    owner.OnChildAdded(this, e.NewStartingIndex, e.NewItems[0]);
                    break;

                case NotifyCollectionChangedAction.Remove when e.OldItems is { Count: 1 }:
                    owner.OnChildRemoved(this, e.OldStartingIndex, e.OldItems[0]);
                    break;

                default:
                    owner.OnChildrenReset(this);
                    break;
            }
        }

        private void OnVectorChanged(IObservableVector<object> sender, IVectorChangedEventArgs e)
        {
            var index = (int)e.Index;

            switch (e.CollectionChange)
            {
                case CollectionChange.ItemInserted when index < sender.Count:
                    owner.OnChildAdded(this, index, sender[index]);
                    break;

                case CollectionChange.ItemRemoved when index < Children.Count:
                    owner.OnChildRemoved(this, index, Children[index]);
                    break;

                default:
                    owner.OnChildrenReset(this);
                    break;
            }
        }
    }
}

/// <summary>
/// Describes how a <see cref="CollectionView"/> reads a tree out of its items.
/// </summary>
internal sealed class HierarchyDescription
{
    /// <summary>
    /// Gets the function that returns the children of an item, or <see langword="null"/> when it has none.
    /// </summary>
    public required Func<object, IEnumerable?> Children { get; init; }

    /// <summary>
    /// Gets the function that says whether an item has children without reading them, or <see langword="null"/>
    /// when it cannot tell.
    /// </summary>
    public Func<object, bool?>? HasChildren { get; init; }

    /// <summary>
    /// Gets the function that reads whether an item is expanded from the item, or <see langword="null"/> when the
    /// item does not say.
    /// </summary>
    public Func<object, bool?>? IsExpanded { get; init; }

    /// <summary>
    /// Gets the function that writes whether an item is expanded to the item, and returns whether it could.
    /// </summary>
    public Func<object, bool, bool>? SetIsExpanded { get; init; }

    /// <summary>
    /// Gets the name of the property of an item that says whether it is expanded.
    /// </summary>
    public string? IsExpandedPropertyName { get; init; }

    /// <summary>
    /// Gets the name of the property of an item that holds its children.
    /// </summary>
    public string? ChildrenPropertyName { get; init; }

    /// <summary>
    /// Gets the name of the property of an item that says whether it has children.
    /// </summary>
    public string? HasChildrenPropertyName { get; init; }
}
