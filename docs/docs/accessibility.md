# Accessibility

`TableView` exposes a complete UI Automation (UIA) tree so that screen readers, keyboard-only users, and accessibility testing tools can navigate and interact with the control. Custom `AutomationPeer` classes are registered for every interactive element: the table itself, rows, cells, column headers, and row headers.

## When to use it

You do not need to opt in. Accessibility support is always active. This page explains what is exposed, how to improve automation names for custom content, and what limitations apply.

## Supported UIA patterns

| Element | UIA patterns |
|---|---|
| [`TableView`](xref:WinUI.TableView.TableView) | `GridPattern`, `TablePattern`, `SelectionPattern`, `ScrollPattern`, `ItemContainerPattern` |
| [`TableViewRow`](xref:WinUI.TableView.TableViewRow) | `SelectionItemPattern`, `ExpandCollapsePattern` when `RowDetailsVisibilityMode` is `VisibleWhenExpanded` |
| [`TableViewCell`](xref:WinUI.TableView.TableViewCell) | `GridItemPattern`, `TableItemPattern`, `SelectionItemPattern` |
| [`TableViewColumnHeader`](xref:WinUI.TableView.TableViewColumnHeader) | `InvokePattern` when [`CanSort`](xref:WinUI.TableView.TableViewColumn.CanSort) is `true` |
| `TableViewRowHeader` | Structural header element |

### GridPattern / TablePattern (TableView)

`TableView` implements `IGridProvider` and `ITableProvider`:

- **`RowCount`** — number of data rows currently loaded
- **`ColumnCount`** — number of visible columns
- **`GetItem(row, column)`** — returns the automation element for the specified cell, creating the row and the cell when they are not on screen
- **`GetColumnHeaders()`** — returns automation elements for the column headers that exist, which are those of the frozen columns and the columns in or near the viewport
- **`RowOrColumnMajor`** — always `RowMajor`

### GridItemPattern / TableItemPattern (cells)

Each `TableViewCell` exposes `IGridItemProvider` and `ITableItemProvider`:

- **`Row`** — zero-based row index
- **`Column`** — zero-based column index
- **`RowSpan` / `ColumnSpan`** — always 1
- **`ContainingGrid`** — the owning `TableView`
- **`GetColumnHeaderItems()`** — the column header for this cell

### SelectionItemPattern (cells and rows)

- `IsSelected` reflects the current selection state
- `Select()`, `AddToSelection()`, and `RemoveFromSelection()` manipulate the selection programmatically
- `SelectionContainer` returns the owning `TableView`
- Row `SelectionItemPattern` is implemented by `TableView` itself and routes through the same selection logic as
  mouse and keyboard input, so `SelectionUnit` and the selection anchor stay consistent

### Virtualized rows

Rows that are scrolled out of view have no automation peer, which is normal for a virtualizing control. Clients
reach them two ways, both of which realize the row on demand:

- `IGridProvider.GetItem(row, column)` returns a cell provider for any row and column, on screen or not
- `IItemContainerProvider.FindItemByProperty` walks forward from a given row

### InvokePattern (column headers)

When a column is sortable ([`CanSort`](xref:WinUI.TableView.TableViewColumn.CanSort) is `true`), its header exposes `IInvokeProvider`. Invoking the header cycles the sort direction: ascending → descending → unsorted.

### ExpandCollapsePattern (row details)

When [`RowDetailsVisibilityMode`](xref:WinUI.TableView.TableView.RowDetailsVisibilityMode) is `VisibleWhenExpanded`, each row exposes `IExpandCollapseProvider` so automation clients can expand or collapse the details pane programmatically.

## Automation names

### TableView

Uses [`AutomationProperties.Name`](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.automation.automationproperties.name) if set; otherwise the peer's default name applies, so set one for every table a screen reader user will meet.

```xml
<tv:TableView AutomationProperties.Name="Products table" />
```

### Column headers

Format: `"{headerText}"`, with an optional sort-state suffix and filter suffix when applicable.

| State | Automation name example |
|---|---|
| Unsorted, unfiltered | `"Name"` |
| Sorted ascending | `"Name, Sort Ascending"` |
| Sorted descending | `"Name, Sort Descending"` |
| Sorted and filtered | `"Name, Sort Descending, Filtered"` |

### Rows

Format: `"Row {N}"` (1-based index). The help text contains a summary of all cells in the row, for example `"Name: Waheed Ahmad, Age: 30, City: London"`.

### Cells

Format: `"{columnHeader}, Row {N}, {cellValue}"`.

Examples:

- `"Name, Row 3, Waheed Ahmad"`
- `"Salary, Row 7, 95000"`

Override the name for a specific column by setting `AutomationProperties.Name` through a `CellStyle`:

```xml
<tv:TableViewTextColumn Header="Status">
    <tv:TableViewTextColumn.CellStyle>
        <Style TargetType="tv:TableViewCell">
            <Setter Property="AutomationProperties.Name"
                    Value="{Binding StatusDescription}" />
        </Style>
    </tv:TableViewTextColumn.CellStyle>
</tv:TableViewTextColumn>
```

### Row headers

Uses `AutomationProperties.Name` if set on the `TableViewRowHeader`, otherwise derives the name from the header's content, or falls back to `"Row {N}"`.

## Keyboard navigation

| Key | Action |
|---|---|
| Arrow keys | Move the current cell or row |
| **Tab** / **Shift+Tab** | Move to the next / previous cell; move focus out of the table from the last / first cell |
| **Ctrl+Tab** / **Ctrl+Shift+Tab** | Move focus to the control after / before the table |
| **Enter** | Move to the next row cell, or commit an edit |
| **Space** | Select or deselect the current cell or row |
| **F2** | Begin editing the current cell |
| **Escape** | Cancel editing and return focus to the current cell |
| **Home** / **End** | Move to the first / last column in the row |
| **Ctrl+Home** / **Ctrl+End** | Move to the first / last row |
| **Page Up** / **Page Down** | Move by one page |
| **Ctrl+A** | Select all |
| **Ctrl+Shift+A** | Deselect all |
| **Ctrl+C** | Copy to clipboard |

In a grouped table, the **Up** and **Down** arrow keys stop on each group header on their way between rows. A header takes keyboard focus like a row, but is never selected, and **Shift** with an arrow key extends the selection across it without stopping. Clicking a header or its expand/collapse button also gives it focus, but the focus border shows only for keyboard focus. While a group header has focus:

| Key | Action |
|---|---|
| **Space** / **Enter** | Collapse or expand the group |
| **Left** | Collapse the group; on a collapsed nested group, move to its parent group's header |
| **Right** | Expand the group |
| **Up** / **Down** | Move to the row or group header above / below |
| **Page Up** / **Page Down** | Move by one page |
| **Ctrl+Up** / **Ctrl+Down**, **Ctrl+Home** / **Ctrl+End** | Move to the first / last row |
| **Tab** / **Shift+Tab** | Move focus out of the table |

**Left** and **Right** are swapped when `FlowDirection` is `RightToLeft`. The expand/collapse button in a header is not a tab stop of its own; the header is.

**Tab** steps through cells only when there are cells to step through: the table is editable and `SelectionUnit` is not `Row`, or a cell is being edited. Otherwise, for example in a read-only table or one that selects whole rows, **Tab** and **Shift+Tab** move focus straight to the next or previous control, so keyboard focus is never held inside the table. The same happens when focus is in the table but not on the current cell, for example on a control in another cell.

This relies on the default `TabNavigation="Once"`. `Local` behaves the same way. Setting `TabNavigation="Cycle"` on the `TableView` keeps focus inside the table: **Tab** on the last cell moves to the first cell, **Shift+Tab** on the first cell moves to the last, so **Tab** alone never leaves it. **Ctrl+Tab** and **Ctrl+Shift+Tab** still move focus to the control after or before the table.

## Screen reader behavior

When navigating with a screen reader such as Narrator:

1. Moving to the **TableView** announces it as a table with its row and column count.
2. Moving between **rows** announces the row number and a summary of its content.
3. Moving between **cells** announces the column header, row number, and current value.
4. **Column headers** announce their header text, current sort state, and filter state.
5. **Editing**: pressing **F2** (or double-tapping) enters edit mode. Focus moves to the editing control (for example, a `TextBox`), which announces itself independently with its own value. Pressing **Escape** returns focus to the cell, keeping Narrator on the correct cell.
6. **Selection changes** are announced through `SelectionItemPattern.IsSelected`.

## Custom automation names for template columns

`TableViewTemplateColumn` cells display developer-defined content. The cell automation name defaults to `"{columnHeader}, Row {N}"` unless overridden. Set `AutomationProperties.Name` directly on the root element of the template:

```xml
<tv:TableViewTemplateColumn Header="Actions">
    <tv:TableViewTemplateColumn.CellTemplate>
        <DataTemplate>
            <Button Content="Edit"
                    AutomationProperties.Name="Edit row" />
        </DataTemplate>
    </tv:TableViewTemplateColumn.CellTemplate>
</tv:TableViewTemplateColumn>
```

## Custom column header names

To override the automation name of a column header (for example, to provide a longer description for an abbreviated header):

```xml
<tv:TableViewTextColumn Header="DOB">
    <tv:TableViewTextColumn.HeaderStyle>
        <Style TargetType="tv:TableViewColumnHeader">
            <Setter Property="AutomationProperties.Name"
                    Value="Date of Birth" />
        </Style>
    </tv:TableViewTextColumn.HeaderStyle>
</tv:TableViewTextColumn>
```

## High contrast

In a Windows contrast theme the table draws with the system colors only: text, grid lines and the border use the window text color on the window background, and the header row uses the button colors.

Hover and selection are shown with outlines in the highlight color instead of fills, so the content of a highlighted row or cell, including check boxes, toggle switches and hyperlinks, stays on the window background:

| State | Cue |
|---|---|
| Pointer over a row | An outline around the row |
| Selected row | The outline, a band at the row's leading edge and the selection indicator or check box |
| Selected cell | A border in the highlight color |
| Current cell | A border in the window text color |

The outline's resources are `TableViewRowHighlightBorderBrush`, `TableViewRowHighlightBorderThickness` and `TableViewCellSelectedBorderBrush`. To change the look, override them, or the `TableViewRowBackground*` and `TableViewCellBackground*` brushes, in the `HighContrast` theme dictionary of your app's resources. A fill you bring back sits behind the cell content, so check the controls in your cells against it.

If an app hides the selection indicator (see [Selection indicator](selection.md#selection-indicator)), a selected row keeps the outline and the band.

On Uno Platform the high contrast look needs Uno 7 or later; earlier versions do not select the `HighContrast` theme dictionary.

## Notes and limitations

- **Virtualized cells**: `IGridProvider.GetItem(row, column)` realizes an off-screen row on demand (see [Virtualized rows](#virtualized-rows)), and the cell of a column that is out of view sideways, and returns `null` only for an index outside `RowCount` or `ColumnCount`. A cell created this way for a column out of view stays until the row next brings its cells in line with the columns in view, for example when the table scrolls sideways or the row is reused, unless it has become the current cell. A row's children are the cells that exist; its help text describes every visible column. Items inside a collapsed group are not rows until the group is expanded, so they are not counted in `RowCount`.
- **IValueProvider on cells**: `IValueProvider` is not implemented on the cell peer. Instead, the editing element (for example, a `TextBox`) exposes `IValueProvider` while the cell is in edit mode.
- **Custom column types**: cells in `TableViewTemplateColumn` show developer-defined content. Accessible names for those cells default to the column header and row index unless the template explicitly sets `AutomationProperties.Name`.
- **Non-Windows platforms**: automation peers are compiled and run on all platforms (WinUI and Uno Platform). However, not all Uno Platform targets expose a full UIA tree to assistive technologies. On WebAssembly (WASM), the platform relies on ARIA attributes managed by Uno. On Desktop Skia targets, accessibility support depends on the native platform's accessibility APIs.
- **Group headers**: each [`TableViewGroupHeaderRow`](xref:WinUI.TableView.TableViewGroupHeaderRow) is exposed as a `Group` with the `ExpandCollapse` pattern, so assistive technology can open and close a group without reaching for its chevron button. Its default automation name is `"{key} ({count})"`, built from [`TableViewGroupInfo.Key`](xref:WinUI.TableView.TableViewGroupInfo.Key) and [`TableViewGroupInfo.Count`](xref:WinUI.TableView.TableViewGroupInfo.Count). Realized group headers appear among the table's children in display order, and are not counted in `RowCount`.

## Related articles

- [Selection](selection.md)
- [Editing](editing.md)
- [Sorting](sorting.md)
- [Grouping](grouping.md)
- [Filtering](filtering.md)
- [Row details](row-details.md)
- [Row headers](row-headers.md)
- [Styling rows, cells, and headers](styling.md)

