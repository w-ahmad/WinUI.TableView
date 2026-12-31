using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using Windows.System;
using WinUI.TableView.Extensions;

namespace WinUI.TableView;

/// <summary>
/// Keyboard navigation over group headers: a header is a stop between the rows above and below it, and opens
/// and closes its group from the keyboard.
/// </summary>
public partial class TableView
{
    // The column to go back to when the arrow keys leave a header for a row.
    private int _groupHeaderColumn;

    private bool _isTogglingGroup;

    /// <summary>
    /// Handles a key pressed on a focused group header. Returns whether the key was used.
    /// </summary>
    internal bool ProcessGroupHeaderKey(TableViewGroupHeaderRow header, VirtualKey key, bool shiftKey, bool ctrlKey)
    {
        if (header.GroupInfo is not { } group || header.VisualIndex < 0 || _visualRows is null)
        {
            return false;
        }

        switch (key)
        {
            case VirtualKey.Space or VirtualKey.Enter:
                header.TakeFocus(FocusState.Keyboard);
                header.ToggleExpanded();
                return true;

            case VirtualKey.Left or VirtualKey.Right:
                header.TakeFocus(FocusState.Keyboard);
                var expand = (key is VirtualKey.Right) == (FlowDirection is FlowDirection.LeftToRight);

                if (group.IsExpanded != expand)
                {
                    header.ToggleExpanded();
                }
                else if (!expand && group.GroupPath.Length > 1)
                {
                    // A closed nested group steps out to the group it is in.
                    FocusGroupHeader(group.GroupPath[..^1], FocusState.Keyboard);
                }

                return true;

            case VirtualKey.Up or VirtualKey.Down:
                if (ctrlKey)
                {
                    SelectRowFromGroupHeader(key is VirtualKey.Up ? 0 : Items.Count - 1, shiftKey);
                }
                else
                {
                    MoveFromGroupHeader(header.VisualIndex, key is VirtualKey.Down ? 1 : -1, shiftKey);
                }

                return true;

            case VirtualKey.PageUp or VirtualKey.PageDown:
                var pageSize = CalculateAvailablePageSize();
                MoveFromGroupHeader(header.VisualIndex, key is VirtualKey.PageDown ? pageSize : -pageSize, shiftKey);
                return true;

            case VirtualKey.Home or VirtualKey.End:
                if (ctrlKey)
                {
                    var column = key is VirtualKey.Home ? 0 : Columns.VisibleColumns.Count - 1;
                    SelectRowFromGroupHeader(key is VirtualKey.Home ? 0 : Items.Count - 1, shiftKey, column);
                }

                return true;
        }

        return false;
    }

    /// <summary>
    /// Moves from a row to the group header directly above or below it, when there is one.
    /// </summary>
    private bool TryMoveToAdjacentGroupHeader(int row, bool down)
    {
        if (_visualRows is not { HasGroups: true } visualRows)
        {
            return false;
        }

        var visualIndex = visualRows.GetVisualIndex(row);
        var target = visualIndex + (down ? 1 : -1);

        if (visualIndex < 0 || target < 0 || target >= visualRows.Count || visualRows.GetGroupHeader(target) is null)
        {
            return false;
        }

        FocusGroupHeader(target, FocusState.Keyboard);

        return true;
    }

    /// <summary>
    /// Moves from the header at a visual index to the row or header a number of visual rows away.
    /// </summary>
    private void MoveFromGroupHeader(int visualIndex, int distance, bool shiftKey)
    {
        if (_visualRows is not { Count: > 0 } visualRows)
        {
            return;
        }

        var target = Math.Clamp(visualIndex + distance, 0, visualRows.Count - 1);

        // Without a selection or a current cell, rows cannot be moved onto; only the headers are stops.
        if (visualRows.GetGroupHeader(target) is null && SelectionMode is ListViewSelectionMode.None && IsReadOnly)
        {
            target = distance > 0
                ? visualRows.FindHeaderAfter(visualIndex)
                : visualIndex > 0 ? visualRows.FindHeaderAtOrBefore(visualIndex - 1) : -1;
        }

        if (target < 0 || target == visualIndex)
        {
            return;
        }

        if (visualRows.GetGroupHeader(target) is not null)
        {
            FocusGroupHeader(target, FocusState.Keyboard);
        }
        else
        {
            SelectRowFromGroupHeader(visualRows.GetItemIndex(target), shiftKey);
        }
    }

    private void SelectRowFromGroupHeader(int row, bool shiftKey, int? column = null)
    {
        var slot = new TableViewCellSlot(row, Math.Min(column ?? _groupHeaderColumn, Columns.VisibleColumns.Count - 1));

        if (slot.Column < 0 && SelectionUnit is TableViewSelectionUnit.Cell)
        {
            slot = new TableViewCellSlot(row, 0);
        }

        MakeSelection(slot, shiftKey);
    }

    /// <summary>
    /// Expands or collapses a group. Unless <paramref name="focusState"/> is <see cref="FocusState.Unfocused"/>,
    /// the group's header has focus afterwards and stays where it is in the viewport.
    /// </summary>
    internal void ToggleGroup(TableViewGroupInfo group, FocusState focusState)
    {
        if (focusState is FocusState.Unfocused)
        {
            group.IsExpanded = !group.IsExpanded;
            return;
        }

        double? top = null;

        if (_scrollViewer is not null
            && _visualRows?.FindHeader(group) is >= 0 and var visualIndex
            && RealizedRows.TryGetBounds(visualIndex, out var rowTop, out var rowHeight))
        {
            top = Math.Clamp(rowTop - RowsViewportTop, 0d, Math.Max(0d, _scrollViewer.ViewportHeight - rowHeight));
        }

        _isTogglingGroup = true;

        try
        {
            group.IsExpanded = !group.IsExpanded;

            // Where the rows go is only known once they are laid out.
            _rowsRepeater?.UpdateLayout();
        }
        finally
        {
            _isTogglingGroup = false;
        }

        FocusGroupHeader(group.GroupPath, focusState, top);
    }

    /// <summary>
    /// Keeps focus where it is while a toggled group's rows are laid out again. The repeater would pass it from each
    /// row it releases to the next, and the scroll viewer scrolls to every one that gets keyboard focus.
    /// </summary>
    private void OnRowsHostGettingFocus(UIElement sender, GettingFocusEventArgs e)
    {
        if (_isTogglingGroup)
        {
            e.TryCancel();
        }
    }

    /// <summary>
    /// Gives focus to the header of the group at a path, as the view is built now, and scrolls it to
    /// <paramref name="top"/> in the viewport, or by the shortest distance into view without one.
    /// </summary>
    private void FocusGroupHeader(object[] groupPath, FocusState focusState, double? top = null)
    {
        if (_visualRows is { } visualRows
            && _collectionView.FindGroupInfo(groupPath) is { } group
            && visualRows.FindHeader(group) is >= 0 and var visualIndex)
        {
            FocusGroupHeader(visualIndex, focusState, evenIfFocusLeft: true, top);
        }
    }

    private async void FocusGroupHeader(int visualIndex, FocusState focusState, bool evenIfFocusLeft = false, double? top = null)
    {
        var element = await ScrollVisualRowIntoView(visualIndex, alignToTop: top is not null, top);

        if (top is not null && element is not null)
        {
            // A header that was not realized was scrolled to where the layout estimated it to be.
            _rowsRepeater?.UpdateLayout();
            element = await ScrollVisualRowIntoView(visualIndex, alignToTop: true, top);
        }

        if (element is TableViewGroupHeaderRow header
            && (evenIfFocusLeft || this.IsFocusWithin()))
        {
            header.TakeFocus(focusState);
        }
    }

    /// <summary>
    /// A focused header takes the place of the current cell.
    /// </summary>
    internal void OnGroupHeaderGotFocus()
    {
        if (CurrentCellSlot is { } slot)
        {
            _groupHeaderColumn = slot.Column;
            CurrentCellSlot = null;
        }
    }
}
