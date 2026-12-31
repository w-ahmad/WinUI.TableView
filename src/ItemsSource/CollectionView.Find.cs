using System.Collections.Generic;

namespace WinUI.TableView;

partial class CollectionView
{
    /// <summary>
    /// Gets the number of items left by filtering, including the ones collapsed groups keep out of the view.
    /// </summary>
    internal int ShapedCount => _groupingSourceItems.Count;

    /// <summary>
    /// Gets a value indicating whether collapsed groups keep items out of the view.
    /// </summary>
    internal bool HasCollapsedItems => GroupDescriptions.Count > 0 && _view.Count != _groupingSourceItems.Count;

    /// <summary>
    /// Gets a filtered and sorted item by its position among all of them, whether or not the view shows it.
    /// </summary>
    internal object? GetShapedItem(int index) => _groupingSourceItems[index];

    /// <summary>
    /// Creates a lookup from an item to the collapsed group hiding it, or <see langword="null"/> when no group is
    /// collapsed. It holds for as long as the view is not rebuilt.
    /// </summary>
    internal CollapsedGroupLookup? CreateCollapsedGroupLookup()
    {
        if (!HasCollapsedItems || CollectionGroups is null)
        {
            return null;
        }

        var collapsed = new Dictionary<object[], TableViewGroupInfo>(ObjectArrayComparer.Instance);

        foreach (var entry in CollectionGroups)
        {
            // A collapsed group's subgroups are not built, so every collapsed entry is the topmost one over its items.
            if (entry is CollectionViewGroup { GroupInfo: { IsExpanded: false } info })
            {
                collapsed[info.GroupPath] = info;
            }
        }

        return collapsed.Count is 0 ? null : new CollapsedGroupLookup(collapsed, [.. GroupDescriptions]);
    }

    /// <summary>
    /// Finds the collapsed group an item is inside of.
    /// </summary>
    internal sealed class CollapsedGroupLookup
    {
        private readonly Dictionary<object[], TableViewGroupInfo> _collapsed;
        private readonly GroupDescription[] _descriptions;

        // One reused key array per group level, so looking an item up allocates nothing.
        private readonly object[][] _paths;

        internal CollapsedGroupLookup(Dictionary<object[], TableViewGroupInfo> collapsed, GroupDescription[] descriptions)
        {
            _collapsed = collapsed;
            _descriptions = descriptions;
            _paths = new object[descriptions.Length][];

            for (var level = 0; level < _paths.Length; level++)
            {
                _paths[level] = new object[level + 1];
            }
        }

        /// <summary>
        /// Returns the collapsed group hiding <paramref name="item"/>, or <see langword="null"/> when the view shows it.
        /// </summary>
        public TableViewGroupInfo? Find(object? item)
        {
            for (var level = 0; level < _descriptions.Length; level++)
            {
                var key = _descriptions[level].GetPropertyValue(item);

                for (var deeper = level; deeper < _paths.Length; deeper++)
                {
                    _paths[deeper][level] = key!;
                }

                if (_collapsed.TryGetValue(_paths[level], out var info))
                {
                    return info;
                }
            }

            return null;
        }
    }
}
