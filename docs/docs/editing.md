# Editing

`TableView` supports in-place cell editing. Double-tapping a cell, or pressing **F2** when a cell has focus, enters edit mode. The column provides the editing control. Pressing **Enter** or tabbing out commits the change; pressing **Escape** cancels it.

## When to use it

Use editing when users need to modify data values directly in the table, without opening a separate form or dialog.

## Basic example

Editing is enabled by default. No extra configuration is required:

```xml
<tv:TableView ItemsSource="{x:Bind Products}" AutoGenerateColumns="False">
    <tv:TableView.Columns>
        <tv:TableViewTextColumn   Header="Name"  Binding="{Binding Name}" />
        <tv:TableViewNumberColumn Header="Price" Binding="{Binding Price}" />
    </tv:TableView.Columns>
</tv:TableView>
```

![Editing a cell in edit mode](../images/editing-cell-in-edit-mode.png)

Double-tap any cell to edit it.

## Making the table read-only

Make the entire table read-only:

```xml
<tv:TableView IsReadOnly="True" />
```

Make a single column read-only:

```xml
<tv:TableViewTextColumn Header="ID" Binding="{Binding Id}" IsReadOnly="True" />
```

Making the table, or the column of the cell being edited, read-only cancels the open edit.

## Editing lifecycle

The editing lifecycle fires four events in order:

```
BeginningEdit  →  PreparingCellForEdit  →  [user edits]  →  CellEditEnding  →  CellEditEnded
```

### BeginningEdit

Fires before a cell enters edit mode. Setting `e.Cancel = true` prevents editing:

```csharp
tableView.BeginningEdit += (s, e) =>
{
    // Block editing of locked rows
    if (e.DataItem is Product p && p.IsLocked)
    {
        e.Cancel = true;
    }
};
```

[`TableViewBeginningEditEventArgs`](xref:WinUI.TableView.TableViewBeginningEditEventArgs) properties:

| Property | Description |
|---|---|
| [`Cell`](xref:WinUI.TableView.TableViewBeginningEditEventArgs.Cell) | The cell entering edit mode |
| [`DataItem`](xref:WinUI.TableView.TableViewBeginningEditEventArgs.DataItem) | The data object for the row |
| [`Column`](xref:WinUI.TableView.TableViewBeginningEditEventArgs.Column) | The column containing the cell |
| [`EditingArgs`](xref:WinUI.TableView.TableViewBeginningEditEventArgs.EditingArgs) | The original input event (double-tap, F2, etc.) |
| `Cancel` | Set `true` to block editing |

### PreparingCellForEdit

Fires after the editing element has been created and placed in the cell. Use this to set focus, select text, or pre-populate the editing control:

```csharp
tableView.PreparingCellForEdit += (s, e) =>
{
    // Select all text in the TextBox when editing starts
    if (e.EditingElement is TextBox tb)
    {
        tb.SelectAll();
    }
};
```

[`TableViewPreparingCellForEditEventArgs`](xref:WinUI.TableView.TableViewPreparingCellForEditEventArgs) properties:

| Property | Description |
|---|---|
| [`Cell`](xref:WinUI.TableView.TableViewPreparingCellForEditEventArgs.Cell) | The cell in edit mode |
| [`DataItem`](xref:WinUI.TableView.TableViewPreparingCellForEditEventArgs.DataItem) | The data object for the row |
| [`Column`](xref:WinUI.TableView.TableViewPreparingCellForEditEventArgs.Column) | The column containing the cell |
| [`EditingElement`](xref:WinUI.TableView.TableViewPreparingCellForEditEventArgs.EditingElement) | The editing control that was created |

### CellEditEnding

Fires just before the edit is committed or cancelled. Setting `e.Cancel = true` keeps the cell in edit mode:

```csharp
tableView.CellEditEnding += (s, e) =>
{
    if (e.EditAction == TableViewEditAction.Commit)
    {
        // Validate: price must be positive
        if (e.Column.Header?.ToString() == "Price" &&
            e.EditingElement is NumberBox nb &&
            nb.Value <= 0)
        {
            e.Cancel = true; // Stay in edit mode
        }
    }
};
```

[`TableViewCellEditEndingEventArgs`](xref:WinUI.TableView.TableViewCellEditEndingEventArgs) properties:

| Property | Description |
|---|---|
| [`Cell`](xref:WinUI.TableView.TableViewCellEditEndingEventArgs.Cell) | The cell in edit mode |
| [`DataItem`](xref:WinUI.TableView.TableViewCellEditEndingEventArgs.DataItem) | The data object for the row |
| [`Column`](xref:WinUI.TableView.TableViewCellEditEndingEventArgs.Column) | The column containing the cell |
| [`EditingElement`](xref:WinUI.TableView.TableViewCellEditEndingEventArgs.EditingElement) | The editing control |
| [`EditAction`](xref:WinUI.TableView.TableViewCellEditEndingEventArgs.EditAction) | `Commit` or `Cancel` |
| `Cancel` | Set `true` to stay in edit mode |

### CellEditEnded

Fires after the edit is committed or cancelled. The data item has already been updated (on commit) or restored (on cancel):

```csharp
tableView.CellEditEnded += (s, e) =>
{
    if (e.EditAction == TableViewEditAction.Commit)
    {
        Console.WriteLine($"Cell committed: column={e.Column.Header}, item={e.DataItem}");
    }
};
```

[`TableViewCellEditEndedEventArgs`](xref:WinUI.TableView.TableViewCellEditEndedEventArgs) properties are the same as `CellEditEndingEventArgs` (without `Cancel`).

## TableViewEditAction

| Value | Description |
|---|---|
| [`Commit`](xref:WinUI.TableView.TableViewEditAction.Commit) | The user confirmed the edit (Enter, Tab, or clicking away) |
| `Cancel` | The user cancelled (Escape) |

## IsReadOnlyChanged event

`TableView` raises [`IsReadOnlyChanged`](xref:WinUI.TableView.TableView.IsReadOnlyChanged) when the [`IsReadOnly`](xref:WinUI.TableView.TableView.IsReadOnly) property changes:

```csharp
tableView.IsReadOnlyChanged += (s, e) =>
{
    bool isNowReadOnly = (bool)e.NewValue;
};
```

## Double-tap events

[`RowDoubleTapped`](xref:WinUI.TableView.TableView.RowDoubleTapped) and [`CellDoubleTapped`](xref:WinUI.TableView.TableView.CellDoubleTapped) fire when a row or cell is double-tapped, before editing begins. You can use these to take custom action (such as opening a details dialog) instead of entering edit mode:

```csharp
tableView.CellDoubleTapped += (s, e) =>
{
    Console.WriteLine($"Double-tapped row {e.Row}, column {e.Column}");
};
```

## Notes and limitations

- [`TableViewCheckBoxColumn`](xref:WinUI.TableView.TableViewCheckBoxColumn) and [`TableViewToggleSwitchColumn`](xref:WinUI.TableView.TableViewToggleSwitchColumn) use `UseSingleElement = true`. The checkbox or toggle responds to clicks directly and commits the value without a separate edit mode.
- The [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) on bound columns is automatically set to `TwoWay` with `UpdateSourceTrigger = Explicit`. Changes are written back to the source only when [`CellEditEnding`](xref:WinUI.TableView.TableView.CellEditEnding) runs with `Commit`.
- Pressing or tapping another cell, a row, a group header, a control in row details, or the empty area of the table commits the open edit, and so does moving focus to a control outside the table. A drop-down, picker, or context menu opened from the editing control keeps the edit open. When a `CellEditEnding` handler cancels the commit, focus moving elsewhere, such as into a dialog the handler shows, doesn't try again until focus has been back in the table. Unloading the table commits the open edit the same way; if the handler cancels that commit, the edit is discarded.
- Pressing **Tab** commits the current cell and moves to the next editable cell. From the last editable cell (or the first, with **Shift+Tab**) it commits the edit and moves focus out of the table.

## Related articles

- [Column types](column-types.md)
- [Selection](selection.md)
- [Commands and events reference](commands-events.md)
