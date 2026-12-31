namespace WinUI.TableView;

/// <summary>
/// Defines which cells of a TableView find and replace searches.
/// </summary>
public enum TableViewFindScope
{
    /// <summary>
    /// Every cell of every visible column.
    /// </summary>
    AllCells,

    /// <summary>
    /// The cells of the current cell's column.
    /// </summary>
    CurrentColumn,

    /// <summary>
    /// The cells of the current cell's row.
    /// </summary>
    CurrentRow,

    /// <summary>
    /// The selected rows and cells.
    /// </summary>
    Selection
}
