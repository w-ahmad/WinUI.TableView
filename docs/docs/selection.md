# Selection

`TableView` supports selecting individual cells, whole rows, or a combination of both. You control the selection behavior through [`SelectionMode`](xref:WinUI.TableView.TableView.SelectionMode) and [`SelectionUnit`](xref:WinUI.TableView.TableView.SelectionUnit).

## When to use it

- Use **row selection** for list-style UIs where you act on entire records.
- Use **cell selection** for spreadsheet-style UIs where you need to reference or copy individual values.
- Use **combined** modes for data grids where users can do both.

## SelectionMode

[`SelectionMode`](xref:WinUI.TableView.TableView.SelectionMode) inherits from `ListViewSelectionMode` and controls how many rows (or cells) can be selected at once:

| Value | Description |
|---|---|
| `None` | Selection is disabled |
| `Single` | Only one row/cell can be selected at a time |
| `Multiple` | Multiple items can be selected individually |
| `Extended` (default) | Click to select; Shift+Click to range-select; Ctrl+Click to toggle |

```xml
<tv:TableView SelectionMode="Single" />
```

## SelectionUnit

[`SelectionUnit`](xref:WinUI.TableView.TableView.SelectionUnit) determines what the user can select:

| Value | Description |
|---|---|
| [`CellOrRow`](xref:WinUI.TableView.TableViewSelectionUnit.CellOrRow) (default) | Clicking a cell selects that cell; clicking a row header selects the row. Cell selection and row selection are independent. |
| [`CellWithRow`](xref:WinUI.TableView.TableViewSelectionUnit.CellWithRow) | Clicking a cell selects the cell and also selects the owning row. |
| [`Cell`](xref:WinUI.TableView.TableViewSelectionUnit.Cell) | Only cells can be selected; row headers do not select rows. |
| [`Row`](xref:WinUI.TableView.TableViewSelectionUnit.Row) | Only rows can be selected; clicking a cell selects the row. |

```xml
<tv:TableView SelectionUnit="Row" SelectionMode="Single" />
```

![Cell selection in action](../images/cell-selection.gif)

## Selection indicator

A selected row shows a short accent bar, the selection indicator, at its leading edge in the row header area. To keep selection but hide the indicator, set the `TableViewRowSelectionIndicatorVisualEnabled` theme resource to `False` in the table's, page's or app's resources:

```xml
<tv:TableView>
    <tv:TableView.Resources>
        <x:Boolean x:Key="TableViewRowSelectionIndicatorVisualEnabled">False</x:Boolean>
    </tv:TableView.Resources>
</tv:TableView>
```

The default row style uses this resource for `TableViewRow.SelectionIndicatorVisualEnabled`. Hiding the bar keeps the selection highlight and the check boxes in `Multiple` mode.

## Reading selected items

For row selection, use the familiar selection properties:

```csharp
// Single selected item
var item = tableView.SelectedItem as Product;

// Multiple selected items
foreach (var item in tableView.SelectedItems.OfType<Product>())
{
    // ...
}
```

For cell selection, use `SelectedCells` or listen to [`CellSelectionChanged`](xref:WinUI.TableView.TableView.CellSelectionChanged):

```csharp
tableView.CellSelectionChanged += (s, e) =>
{
    foreach (var slot in e.AddedCells)
    {
        int row = slot.Row;
        int col = slot.Column;
        Console.WriteLine($"Selected cell ({row}, {col})");
    }

    foreach (var slot in e.RemovedCells)
    {
        Console.WriteLine($"Deselected cell ({row}, {col})");
    }
};
```

## TableViewCellSlot

A [`TableViewCellSlot`](xref:WinUI.TableView.TableViewCellSlot) is a lightweight `record struct` that identifies a cell by its row and column indices:

```csharp
public readonly record struct TableViewCellSlot(int Row, int Column);
```

```csharp
// Navigate to a specific cell
tableView.CurrentCellSlot = new TableViewCellSlot(2, 1);
```

## CurrentCellSlot

[`CurrentCellSlot`](xref:WinUI.TableView.TableView.CurrentCellSlot) is a nullable dependency property that identifies the currently focused cell:

```csharp
var current = tableView.CurrentCellSlot;
if (current.HasValue)
{
    Console.WriteLine($"Current cell: row {current.Value.Row}, column {current.Value.Column}");
}
```

Handle [`CurrentCellChanged`](xref:WinUI.TableView.TableView.CurrentCellChanged) to react when focus moves to a different cell:

```csharp
tableView.CurrentCellChanged += (s, e) =>
{
    var slot = tableView.CurrentCellSlot;
};
```

## Corner button

The corner button appears in the top-left cell above the row headers. Its behavior is controlled by the [`CornerButtonMode`](xref:WinUI.TableView.TableView.CornerButtonMode) property.

```xml
<tv:TableView CornerButtonMode="Options" />
```

### CornerButtonMode values

| Value | Description |
|---|---|
| [`None`](xref:WinUI.TableView.TableViewCornerButtonMode.None) | No corner button is shown |
| [`SelectAll`](xref:WinUI.TableView.TableViewCornerButtonMode.SelectAll) | Shows a **Select All** checkbox/button that selects all rows |
| [`Options`](xref:WinUI.TableView.TableViewCornerButtonMode.Options) (default) | Shows a table-level options menu (flyout) |

### Options flyout

When [`CornerButtonMode`](xref:WinUI.TableView.TableView.CornerButtonMode) is `Options` (the default), clicking the corner button opens a flyout menu with the following commands:

| Menu item | Description |
|---|---|
| **Select All** | Selects all rows |
| **Deselect All** | Clears all selections |
| **Copy** | Copies selected rows/cells to clipboard (**Ctrl+C**) |
| **Copy with Headers** | Copies selection with column headers (**Ctrl+Shift+C**) |
| **Paste** | Pastes clipboard content into the table (**Ctrl+V**) |
| **Clear Sorting** | Removes all active sort descriptions |
| **Clear Filter** | Removes all active column filters |
| **Export All to CSV** | Exports all rows to a CSV file |
| **Export Selected to CSV** | Exports only the selected rows to a CSV file |

Items are automatically disabled when not applicable — for example, **Paste** is hidden when [`CanPaste`](xref:WinUI.TableView.TableView.CanPaste) is `false`, and the **Export** items are only visible when [`ShowExportOptions`](xref:WinUI.TableView.TableView.ShowExportOptions) is `true`.

```xml
<!-- Disable the corner button entirely -->
<tv:TableView CornerButtonMode="None" />

<!-- Show only a Select All button (no flyout) -->
<tv:TableView CornerButtonMode="SelectAll" />

<!-- Show the full Options flyout (default) -->
<tv:TableView CornerButtonMode="Options" />
```

## ForceRowOrCellSelectionOnContextRequested

When showing a context menu, you may want to ensure the right-clicked row or cell becomes selected. Set this property to `true`:

```xml
<tv:TableView ForceRowOrCellSelectionOnContextRequested="True" />
```

## Cell selection changed event

```csharp
tableView.CellSelectionChanged += (s, e) =>
{
    // e.AddedCells: newly selected cells
    // e.RemovedCells: newly deselected cells
};
```

## Notes and limitations

- When [`SelectionUnit`](xref:WinUI.TableView.TableView.SelectionUnit) is `Row`, the `SelectedCells` collection and [`CellSelectionChanged`](xref:WinUI.TableView.TableView.CellSelectionChanged) are not used.
- Drag selection works for rows and cells. The selection rectangle is shown by default; hide it with `ShowDragRectangle = false`. Dragging still selects without the rectangle, but a drag must then start on a row or cell, not on the empty space around them.
- In [`CellOrRow`](xref:WinUI.TableView.TableViewSelectionUnit.CellOrRow) mode, row and cell selections are tracked independently. A selected row does not mean its cells are in `SelectedCells`.

## Related articles

- [Row headers](row-headers.md)
- [Clipboard and copy/paste](clipboard.md)
- [Editing](editing.md)
