# Column reordering

Users can drag column headers to rearrange the columns in any order. This is enabled by default.

## When to use it

Enable column reordering in data-heavy applications where different users may prefer different column orders for their workflow. For example, a sales rep might want the customer name first, while an accountant might prefer the order total first.

## Basic example

Column reordering is enabled by default:

```xml
<tv:TableView ItemsSource="{x:Bind Products}" />
```

Users can drag any column header to a new position.

![Dragging a column header to reorder](../images/column-reordering-drag.gif)

## Disabling reordering

Disable reordering for all columns:

```xml
<tv:TableView CanReorderColumns="False" />
```

Disable reordering for a specific column while allowing it for others:

```xml
<tv:TableViewTextColumn Header="ID" Binding="{Binding Id}" CanReorder="False" />
```

## Reordering events

### ColumnReordering

Fires before a column is moved. Set `e.Cancel = true` to prevent the move:

```csharp
tableView.ColumnReordering += (s, e) =>
{
    // Prevent moving the ID column
    if (e.Column.Header?.ToString() == "ID")
    {
        e.Cancel = true;
    }
};
```

[`TableViewColumnReorderingEventArgs`](xref:WinUI.TableView.TableViewColumnReorderingEventArgs) properties:

| Property | Description |
|---|---|
| [`Column`](xref:WinUI.TableView.TableViewColumnReorderingEventArgs.Column) | The column being moved |
| [`DropIndex`](xref:WinUI.TableView.TableViewColumnReorderingEventArgs.DropIndex) | The index among the visible columns where the column is dropped |
| `Cancel` | Set `true` to prevent the reorder |

### ColumnReordered

Fires after a column has been successfully moved:

```csharp
tableView.ColumnReordered += (s, e) =>
{
    Console.WriteLine($"Column '{e.Column.Header}' moved to index {e.Index}");
};
```

[`TableViewColumnReorderedEventArgs`](xref:WinUI.TableView.TableViewColumnReorderedEventArgs) properties:

| Property | Description |
|---|---|
| [`Column`](xref:WinUI.TableView.TableViewColumnReorderedEventArgs.Column) | The column that was reordered. |
| [`Index`](xref:WinUI.TableView.TableViewColumnReorderedEventArgs.Index) | The column's new index among the visible columns |

## Setting column order programmatically

Use the [`Order`](xref:WinUI.TableView.TableViewColumn.Order) property on each column to set the display order:

```xml
<tv:TableViewTextColumn Header="Name"  Binding="{Binding Name}"  Order="0" />
<tv:TableViewTextColumn Header="Email" Binding="{Binding Email}" Order="1" />
<tv:TableViewTextColumn Header="Phone" Binding="{Binding Phone}" Order="2" />
```

Or reorder by moving columns in the [`Columns`](xref:WinUI.TableView.TableView.Columns) collection in code:

```csharp
var column = tableView.Columns[3];
tableView.Columns.Move(3, 0); // Move column at index 3 to index 0
```

## Common options

| Property / Event | Description |
|---|---|
| [`CanReorderColumns`](xref:WinUI.TableView.TableView.CanReorderColumns) | Enables or disables drag reordering for all columns |
| [`TableViewColumn.CanReorder`](xref:WinUI.TableView.TableViewColumn.CanReorder) | Per-column drag reorder toggle |
| [`TableViewColumn.Order`](xref:WinUI.TableView.TableViewColumn.Order) | Explicit display order index |
| [`ColumnReordering`](xref:WinUI.TableView.TableView.ColumnReordering) | Fires before a column is moved; can be cancelled |
| [`ColumnReordered`](xref:WinUI.TableView.TableView.ColumnReordered) | Fires after a column is successfully moved |

## Notes and limitations

- Reordering changes the column's position in `TableView.Columns`. The [`Order`](xref:WinUI.TableView.TableViewColumn.Order) property, if set, may conflict with dragged positions; prefer one approach or the other.
- Frozen columns cannot be dragged past the frozen boundary. See [Frozen columns](frozen-columns.md).

## Related articles

- [Frozen columns](frozen-columns.md)
- [Defining columns](defining-columns.md)
- [Column sizing](column-sizing.md)
