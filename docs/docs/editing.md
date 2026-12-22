# Editing

`TableView` supports in-place cell editing. Double-tapping a cell, or pressing **F2** when a cell has focus, enters edit mode. The column provides the editing control. Press **Enter** or **Tab** to commit the change, or **Escape** to cancel it. Selecting another cell, pressing a row (including **Ctrl+click**), or moving focus to another control outside the table also requests a commit. If a `CellEditEnding` handler refuses a row press, selection stays unchanged.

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

## Programmatic commit and cancellation

Call `CommitEdit()` or `CancelEdit()` before closing a dialog or replacing its data. Each returns `true` when there is no active edit or the requested action succeeds. A `CellEditEnding` handler can refuse either action, in which case the method returns `false` and the editor remains open while its row is available. These methods handle a cell edit only; they do not commit or roll back transactions maintained by the data source.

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

Fires before a commit or cancellation. Setting `e.Cancel = true` keeps the editor open while its row is available. For example, refusing **Escape** returns focus to the editor with the pending value intact.

When the table unloads or a row leaves the view, the table requests a commit. If a handler refuses it, the table discards the pending value because the editor cannot stay open. If a handler sorts the view or replaces `ItemsSource`, the table waits for all handlers before applying an accepted edit to the original item.

This example rejects a price of zero or less.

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
| `Cancel` | Set `true` to refuse the action. The editor stays open if its row remains available. |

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

- [`TableViewCheckBoxColumn`](xref:WinUI.TableView.TableViewCheckBoxColumn) and [`TableViewToggleSwitchColumn`](xref:WinUI.TableView.TableViewToggleSwitchColumn) use `UseSingleElement = true`. Even with `SelectionMode="None"`, click or tap the control once or press **Space** in its cell to start editing and toggle the value. **F2** starts editing without changing it. With the default binding, the change stays pending until you commit the edit. **Escape** restores the original value.
- The [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) on bound columns is automatically set to `TwoWay` with `UpdateSourceTrigger = Explicit`. Changes are written back to the source only when [`CellEditEnding`](xref:WinUI.TableView.TableView.CellEditEnding) runs with `Commit`.
- Pressing **Tab** commits the current cell and moves to the next editable cell. From the last editable cell (or the first, with **Shift+Tab**) it commits the edit and moves focus out of the table.

## Related articles

- [Column types](column-types.md)
- [Selection](selection.md)
- [Commands and events reference](commands-events.md)
