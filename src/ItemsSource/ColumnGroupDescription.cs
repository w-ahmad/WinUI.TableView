namespace WinUI.TableView;

/// <summary>
/// A <see cref="GroupDescription"/> created for grouping by a <see cref="TableViewColumn"/> from its header's
/// "Group" command - grouping by the column's bound property (or <see cref="TableViewColumn.SortMemberPath"/>
/// when set) if it has one, otherwise by its rendered cell content.
/// </summary>
internal class ColumnGroupDescription : GroupDescription
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ColumnGroupDescription"/> class.
    /// </summary>
    /// <param name="column">The column being grouped by.</param>
    /// <param name="propertyName">The property to group by, or <see langword="null"/> to group by the column's rendered cell content.</param>
    /// <param name="direction">The direction groups are ordered in.</param>
    public ColumnGroupDescription(TableViewColumn column,
                                  string? propertyName,
                                  SortDirection direction = SortDirection.Ascending)
        : base(propertyName, direction)
    {
        Column = column;
    }

    /// <inheritdoc/>
    public override object? GetPropertyValue(object? item)
    {
        // With a SortMemberPath, read it through the table's reader or by name; otherwise use the cell content.
        if (Column.SortMemberPath is { Length: > 0 } path)
        {
            return item is not null && Column.TableView?.SortMemberValueReader is { } reader ? reader(item, path) : base.GetPropertyValue(item);
        }
        return Column.GetCellContent(item);
    }

    /// <summary>
    /// Gets the column associated with this group description.
    /// </summary>
    public TableViewColumn Column { get; }
}
