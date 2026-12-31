using System;

namespace WinUI.TableView;

/// <summary>
/// Provides data for the <see cref="TableView.RowExpanded"/> and <see cref="TableView.RowCollapsed"/> events.
/// </summary>
/// <param name="item">The item whose row expanded or collapsed.</param>
/// <param name="level">The depth of the item in the tree, 0 for a root item, or -1 when no row shows it.</param>
public class TableViewRowExpansionChangedEventArgs(object item, int level) : EventArgs
{
    /// <summary>
    /// Gets the item whose row expanded or collapsed.
    /// </summary>
    public object Item { get; } = item;

    /// <summary>
    /// Gets the depth of the item in the tree, 0 for a root item, or -1 when no row shows it.
    /// </summary>
    public int Level { get; } = level;
}
