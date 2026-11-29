using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using System.Threading.Tasks;

namespace WinUI.TableView;

/// <summary>
/// Lets the table be a view of a <see cref="SemanticZoom"/>, where picking a group in the other view scrolls to it.
/// </summary>
/// <remarks>
/// Windows only: Uno does not implement <see cref="SemanticZoom"/>.
/// </remarks>
#if WINDOWS
public partial class TableView : ISemanticZoomInformation
#else
public partial class TableView
#endif
{
#if WINDOWS
    private TableViewGroupInfo? _zoomOutGroup;

    /// <summary>
    /// Gets or sets the <see cref="SemanticZoom"/> that hosts the table.
    /// </summary>
    public SemanticZoom? SemanticZoomOwner
    {
        get;
        set
        {
            field = value;

            if (value is null)
            {
                _collectionView.CollapsedSubgroups = false;
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the table is the active view of its <see cref="SemanticZoom"/>.
    /// </summary>
    public bool IsActiveView
    {
        get;
        set
        {
            field = value;

            // The other view is shown: it lists every group, also those inside collapsed groups.
            if (!value && SemanticZoomOwner is not null)
            {
                _collectionView.CollapsedSubgroups = true;
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the table is the zoomed-in view of its <see cref="SemanticZoom"/>.
    /// </summary>
    public bool IsZoomedInView { get; set; }

    /// <inheritdoc/>
    public void InitializeViewChange()
    {
    }

    /// <inheritdoc/>
    public void CompleteViewChange()
    {
    }

    /// <summary>
    /// Scrolls to the group or item of a location: a group's header goes to the top of the viewport.
    /// </summary>
    /// <param name="item">
    /// The location, whose item is an entry of the view's <see cref="ICollectionView.CollectionGroups"/>, a
    /// <see cref="TableViewGroupInfo"/>, the key of an outermost group, or an item of the table.
    /// </param>
    public void MakeVisible(SemanticZoomLocation item)
    {
        if (item?.Item is { } target)
        {
            _ = ScrollGroupOrItemIntoView(target);
        }
    }

    /// <summary>
    /// Switches the <see cref="SemanticZoom"/> to its other view, landing on a group. Returns whether it did.
    /// </summary>
    internal bool ZoomOutToGroup(TableViewGroupInfo group)
    {
        if (!IsZoomedInView || !IsActiveView || SemanticZoomOwner is not { CanChangeViews: true } owner)
        {
            return false;
        }

        _zoomOutGroup = group;

        try
        {
            owner.ToggleActiveView();
        }
        finally
        {
            _zoomOutGroup = null;
        }

        return true;
    }

    /// <summary>
    /// Sets the source to the first item in view and the destination to the group it is in, or to the group whose
    /// header was tapped.
    /// </summary>
    /// <param name="source">The location in the table.</param>
    /// <param name="destination">The location in the other view.</param>
    public void StartViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination)
    {
        if (source is null || destination is null)
        {
            return;
        }

        _collectionView.CollapsedSubgroups = true;
        GetFirstItemAndGroupInView(out var item, out var group);

        if (_zoomOutGroup is { } tapped)
        {
            group = FindCollectionGroup(tapped) ?? group;
        }

        if (item is not null)
        {
            source.Item = item;
        }

        if (group is not null)
        {
            destination.Item = group;
        }
    }

    /// <summary>
    /// Sets the destination to the group or item picked in the other view, which is what the table scrolls to.
    /// </summary>
    /// <param name="source">The location in the other view.</param>
    /// <param name="destination">The location in the table.</param>
    public void StartViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination)
    {
        if (source?.Item is { } item && destination is { Item: null })
        {
            destination.Item = item;
        }
    }

    /// <inheritdoc/>
    public void CompleteViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination)
    {
    }

    /// <summary>
    /// Completes the change to the table.
    /// </summary>
    /// <param name="source">The location in the other view.</param>
    /// <param name="destination">The location in the table.</param>
    public void CompleteViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination)
    {
        _collectionView.CollapsedSubgroups = false;
    }

#endif

    /// <summary>
    /// Scrolls a group's header to the top of the viewport, or an item into view.
    /// </summary>
    internal async Task ScrollGroupOrItemIntoView(object target)
    {
        var headerIndex = FindGroupHeader(target);

        if (headerIndex < 0
            && _visualRows is { } visualRows
            && GetGroupInfo(target) is { } group
            && _collectionView.RevealGroup(group) is { } revealed)
        {
            headerIndex = visualRows.FindHeader(revealed);
        }

        if (headerIndex >= 0)
        {
            await ScrollVisualRowIntoView(headerIndex, alignToTop: true);
        }
        else
        {
            await ScrollRowIntoView(_collectionView.IndexOf(target));
        }
    }

    /// <summary>
    /// Gets the first item in view and the <see cref="ICollectionView.CollectionGroups"/> entry of the group at the
    /// top of the viewport, each null when there is none.
    /// </summary>
    internal void GetFirstItemAndGroupInView(out object? item, out object? group)
    {
        item = null;
        group = null;

        var firstRow = RealizedRows.FindAtOffset(RowsViewportTop, out _);

        if (firstRow < 0 || _visualRows is null)
        {
            return;
        }

        var itemIndex = _visualRows.FindItemIndexAtOrAfter(firstRow);

        if (itemIndex >= 0)
        {
            item = _collectionView[itemIndex];
        }

        if (_visualRows.GetGroupHeader(FindGroupHeaderAtOrBefore(firstRow)) is { } groupInfo)
        {
            group = FindCollectionGroup(groupInfo);
        }
    }

    /// <summary>
    /// Returns the <see cref="ICollectionView.CollectionGroups"/> entry of a group, or null.
    /// </summary>
    private object? FindCollectionGroup(TableViewGroupInfo groupInfo)
    {
        if (_collectionView.CollectionGroups is { } groups)
        {
            foreach (var entry in groups)
            {
                if (entry is CollectionViewGroup collectionGroup && ReferenceEquals(collectionGroup.GroupInfo, groupInfo))
                {
                    return entry;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Returns the visual index of the header of the group a target stands for, or -1.
    /// </summary>
    private int FindGroupHeader(object target)
    {
        if (_visualRows is not { HasGroups: true } visualRows)
        {
            return -1;
        }

        return GetGroupInfo(target) is { } group ? visualRows.FindHeader(group) : visualRows.FindTopLevelHeader(target);
    }

    private static TableViewGroupInfo? GetGroupInfo(object target)
    {
        return target switch
        {
            CollectionViewGroup collectionGroup => collectionGroup.GroupInfo,
            ICollectionViewGroup viewGroup => viewGroup.Group as TableViewGroupInfo,
            _ => target as TableViewGroupInfo
        };
    }
}
