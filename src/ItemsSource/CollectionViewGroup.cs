using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Windows.Foundation.Collections;
using WinUI.TableView.Collections;

namespace WinUI.TableView;

/// <summary>
/// A single flattened entry in <see cref="CollectionView.CollectionGroups"/>. For a leaf-level group,
/// <see cref="GroupItems"/> holds the actual items; for a non-leaf (parent) group it's always empty, since
/// <see cref="CollectionView"/> flattens the group tree depth-first so a plain <see cref="ICollectionView.CollectionGroups"/>
/// consumer (like a grouped ListView) can render nested grouping without needing to understand the hierarchy itself.
/// </summary>
internal partial class CollectionViewGroup : DependencyObject, ICollectionViewGroup
{
    /// <summary>
    /// Gets the <see cref="TableViewGroupInfo"/> describing this group (its name, nesting level, item count,
    /// and expanded/collapsed state).
    /// </summary>
    public object? Group
    {
        get
        {
            GroupInfo?.PublishBindableValues();
            return GroupInfo;
        }
    }

    /// <summary>
    /// Gets the <see cref="TableViewGroupInfo"/> describing this group.
    /// </summary>
    internal TableViewGroupInfo? GroupInfo { get; init; }

    /// <summary>
    /// Gets a value indicating whether the group is inside a collapsed group, so the table shows no header for it.
    /// </summary>
    internal bool IsHidden { get; init; }

    /// <summary>
    /// Gets the items belonging to this group. Empty for a non-leaf (parent) group, a collapsed group or a hidden one.
    /// </summary>
    public IObservableVector<object?>? GroupItems { get; init; }

    /// <summary>
    /// Returns the group's key, which is the name a list showing the groups gives its items for screen readers.
    /// </summary>
    public override string? ToString()
    {
        return GroupInfo?.ToString();
    }
}
