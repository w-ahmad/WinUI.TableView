using System.ComponentModel;

namespace WinUI.TableView;

/// <summary>
/// Provides data for the <see cref="TableView.RowExpanding"/> and <see cref="TableView.RowCollapsing"/> events.
/// </summary>
/// <param name="item">The item whose row is about to expand or collapse.</param>
/// <param name="level">The depth of the item in the tree, 0 for a root item, or -1 when no row shows it.</param>
public class TableViewRowExpansionChangingEventArgs(object item, int level) : CancelEventArgs
{
    /// <summary>
    /// Gets the item whose row is about to expand or collapse.
    /// </summary>
    public object Item { get; } = item;

    /// <summary>
    /// Gets the depth of the item in the tree, 0 for a root item, or -1 when no row shows it.
    /// </summary>
    public int Level { get; } = level;
}
