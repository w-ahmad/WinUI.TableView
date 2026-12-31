using System.ComponentModel;

namespace WinUI.TableView;

/// <summary>
/// Provides data for the <see cref="TableView.CellReplacing"/> event.
/// </summary>
public class TableViewCellReplacingEventArgs : CancelEventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TableViewCellReplacingEventArgs"/> class.
    /// </summary>
    /// <param name="dataItem">The data item behind the row.</param>
    /// <param name="column">The column of the cell.</param>
    /// <param name="oldText">The text the cell shows.</param>
    /// <param name="newText">The text the cell is about to be given.</param>
    public TableViewCellReplacingEventArgs(object dataItem, TableViewColumn column, string oldText, string newText)
    {
        DataItem = dataItem;
        Column = column;
        OldText = oldText;
        NewText = newText;
    }

    /// <summary>
    /// Gets the data item behind the row.
    /// </summary>
    public object DataItem { get; }

    /// <summary>
    /// Gets the column of the cell.
    /// </summary>
    public TableViewColumn Column { get; }

    /// <summary>
    /// Gets the text the cell shows.
    /// </summary>
    public string OldText { get; }

    /// <summary>
    /// Gets or sets the text the cell is given, which the column converts to the type of its value.
    /// </summary>
    public string NewText { get; set; }
}
