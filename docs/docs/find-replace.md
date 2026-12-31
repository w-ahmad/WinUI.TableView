# Find and replace

`TableView` has a built-in find panel, like the one in a code editor: it opens over the top-right corner of the rows,
highlights every matching cell, counts the matches and moves between them. With its replace row shown it also
changes the matching cells, and it can hide the rows that have no match.

## When to use it

Use find to let users locate a value anywhere in a large table without filtering it, and replace to change the same
text in many cells at once.

## Basic use

Find and replace is on by default and needs no code:

```xml
<tv:TableView ItemsSource="{x:Bind Products}" />
```

| Shortcut | Action |
|---|---|
| **Ctrl+F** | Open the find panel |
| **Ctrl+H** | Open the find panel with the replace row |
| **Enter** / **Shift+Enter** in the find box | Next / previous match |
| **F3** / **Shift+F3** | Next / previous match, also while the panel is closed |
| **Enter** in the replace box | Replace the current match and move to the next |
| **Ctrl+Enter** in the replace box | Replace all |
| **Esc** | Close the panel |

The panel is also opened by **Find and Replace** in the options menu of the corner button.

![The find panel with its options menu open](../images/find-replace-panel.png)

![The find panel with the replace row in the dark theme](../images/find-replace-replace-row.png)

Turn it off, with its shortcuts and its menu entry:

```xml
<tv:TableView CanFindReplace="False" />
```

> [!NOTE]
> Find and replace is new in v2.1. A table in an application that is upgraded gets the panel and handles
> its shortcuts without a change to the code, so an application that handles **Ctrl+F**, **Ctrl+H**, **F3** or
> **Shift+F3** itself while the table has focus no longer receives them. Set `CanFindReplace="False"` on such a
> table. See [Behavior changes in v2.1](breaking-changes-v2.md#behavior-changes-in-v21).

## The panel

The panel opens as a find box with the match count, buttons for the previous and next match, a **More options**
button and a close button. The search options (**Match case**, **Match whole word**, **Show only matching rows**,
**Search in**) and **Replace** are in the More options menu. An option that is on shows as a button next to the find
box, and pressing that button turns it off again; the button of **Search in** opens its choices.

The options are properties of the `TableView`, so each table keeps its own and has them as they were left the next
time its panel opens. **Ctrl+F** always opens the find box alone; the replace row is shown by **Ctrl+H** or from the
menu.

## What is searched

Find looks at the text a cell shows, in every visible column:

| Column | Text searched |
|---|---|
| [`TableViewTextColumn`](xref:WinUI.TableView.TableViewTextColumn), [`TableViewNumberColumn`](xref:WinUI.TableView.TableViewNumberColumn) | The bound value, after the binding's converter |
| [`TableViewDateColumn`](xref:WinUI.TableView.TableViewDateColumn), [`TableViewTimeColumn`](xref:WinUI.TableView.TableViewTimeColumn) | The date or time as formatted by the column |
| [`TableViewComboBoxColumn`](xref:WinUI.TableView.TableViewComboBoxColumn) | The value's `DisplayMemberPath`, or the value itself |
| [`TableViewHyperlinkColumn`](xref:WinUI.TableView.TableViewHyperlinkColumn) | The link's content, or the link itself when it has none |
| [`TableViewTemplateColumn`](xref:WinUI.TableView.TableViewTemplateColumn) | The value of `ClipboardContentBinding` or `OperationContentBinding`; not searched when neither is set |
| [`TableViewCheckBoxColumn`](xref:WinUI.TableView.TableViewCheckBoxColumn), [`TableViewToggleSwitchColumn`](xref:WinUI.TableView.TableViewToggleSwitchColumn) | Not searched: they show no text |

Hidden columns are not searched. Rows removed by a filter are not searched either, but rows inside collapsed groups
are: they are counted, and moving to a match inside a collapsed group expands that group.

Matching ignores case unless **Match case** is on, and **Match whole word** only accepts a match that is not part of
a longer word.

## Scope

**Search in** in the panel's menu, and the [`FindScope`](xref:WinUI.TableView.TableView.FindScope) property, keep the
search to a part of the table:

| [`TableViewFindScope`](xref:WinUI.TableView.TableViewFindScope) | Searches |
|---|---|
| `AllCells` (default) | Every cell of every visible column |
| `CurrentColumn` | The column of the current cell. With no current cell, every column |
| `CurrentRow` | The row of the current cell. With no current cell, every row |
| `Selection` | The selected rows and cells |

Moving to a match makes it the current cell and scrolls it into view. It does not change the selection.

## Showing only the rows with a match

With **Show only matching rows** on in the panel, or
[`IsFindFilterEnabled`](xref:WinUI.TableView.TableView.IsFindFilterEnabled) set, the table hides every row that has no
matching cell while the panel is open, like a quick filter. It works alongside column filters, and closing the panel
or clearing the find box shows the rows again.

```xml
<tv:TableView IsFindFilterEnabled="True" />
```

Rows are filtered a moment after typing stops. Each change rebuilds the view, so it clears the selection, and it
re-applies the table's sorting; on a very large sorted table that takes noticeably longer than finding alone. The
filter is not applied with the `Selection` scope, since a selection does not outlive a change of the rows, nor with
`CurrentRow`.

## Replacing

Replace changes every match inside a cell and writes the result back through the column's binding, so a cell can be
replaced when:

- the table and the column are not read-only (the panel hides its replace row for a read-only table), and
- the column can turn the new text back into a value. A number column accepts `12` but not `1x`; a date column
  accepts text that parses as a date in the current culture; a combo box column with a `DisplayMemberPath` accepts
  the text of one of its choices.

A cell that cannot take the new text is left as it was and is not counted.

**Replace all** also changes rows inside collapsed groups. With `Selection` as the scope it changes only the
selection. As with a paste, the table refreshes its sorting, filtering and grouping once afterwards, which clears
the selection.

Items should implement `INotifyPropertyChanged` so that cells show their new values.

### The CellReplacing event

[`CellReplacing`](xref:WinUI.TableView.TableView.CellReplacing) is raised for each cell just before it is changed.
A handler can cancel the change or supply other text:

```csharp
tableView.CellReplacing += (s, e) =>
{
    if (e.Column.Header is "Id")
    {
        e.Cancel = true;            // never replace in this column
    }
    else
    {
        e.NewText = e.NewText.Trim();
    }
};
```

[`TableViewCellReplacingEventArgs`](xref:WinUI.TableView.TableViewCellReplacingEventArgs) properties:

| Property | Description |
|---|---|
| `DataItem` | The item behind the row |
| `Column` | The column of the cell |
| `OldText` | The text the cell shows |
| `NewText` | The text the cell is given; can be changed |
| `Cancel` | Set `true` to leave the cell as it is |

## From code

Everything the panel does is available on `TableView`:

```csharp
tableView.FindText = "smith";
tableView.FindMatchCase = false;
tableView.FindScope = TableViewFindScope.CurrentColumn;

bool found = await tableView.FindNext();      // or FindPrevious()

tableView.ReplaceText = "Smyth";
bool replaced = await tableView.Replace();    // replaces the current match, then moves on
int cells = await tableView.ReplaceAll();
```

| Member | Description |
|---|---|
| [`CanFindReplace`](xref:WinUI.TableView.TableView.CanFindReplace) | Turns the feature, its shortcuts and its menu entry on or off |
| [`FindText`](xref:WinUI.TableView.TableView.FindText), [`ReplaceText`](xref:WinUI.TableView.TableView.ReplaceText) | The text to find and the text that replaces it |
| [`FindMatchCase`](xref:WinUI.TableView.TableView.FindMatchCase), [`FindMatchWholeWord`](xref:WinUI.TableView.TableView.FindMatchWholeWord), [`FindScope`](xref:WinUI.TableView.TableView.FindScope) | The search options |
| [`IsFindFilterEnabled`](xref:WinUI.TableView.TableView.IsFindFilterEnabled) | Shows only the rows with a match while the panel is open |
| [`IsFindReplaceOpen`](xref:WinUI.TableView.TableView.IsFindReplaceOpen), [`IsReplaceExpanded`](xref:WinUI.TableView.TableView.IsReplaceExpanded) | Whether the panel, and its replace row, is shown |
| [`FindMatchCount`](xref:WinUI.TableView.TableView.FindMatchCount), [`CurrentFindMatchIndex`](xref:WinUI.TableView.TableView.CurrentFindMatchIndex) | The number of matches and the 1-based position of the current one, while the panel is open |
| [`ShowFind`](xref:WinUI.TableView.TableView.ShowFind), [`ShowReplace`](xref:WinUI.TableView.TableView.ShowReplace), [`CloseFindReplace`](xref:WinUI.TableView.TableView.CloseFindReplace) | Open and close the panel |
| [`FindNext`](xref:WinUI.TableView.TableView.FindNext), [`FindPrevious`](xref:WinUI.TableView.TableView.FindPrevious) | Move to a match; the task's result says whether there was one |
| [`Replace`](xref:WinUI.TableView.TableView.Replace), [`ReplaceAll`](xref:WinUI.TableView.TableView.ReplaceAll) | Replace the current match, or every match in scope |

`FindNext`, `FindPrevious`, `Replace` and `ReplaceAll` return tasks because a large table is searched in short
slices on the UI thread, so the table stays responsive; on a small table they complete at once.

## Large tables

Matches are highlighted and counted only while the panel is open. The count runs in the background and
`FindMatchCount` grows until every cell has been looked at; the panel shows a `+` after the number until then.
Matches are not stored, so memory does not grow with the number of matches.

The count starts again when the rows, the columns, the selection (for the `Selection` scope) or an item's
properties change.

## Styling

The highlight colors are theme resources that can be overridden:

| Resource | Used for |
|---|---|
| `TableViewCellFindMatchBackground` | A matching cell |
| `TableViewCellCurrentFindMatchBackground` | The current match |
| `TableViewCellFindMatchBorderBrush` | The border around a match (used in high contrast) |
| `TableViewCellCurrentFindMatchBorderBrush` | The border around the current match (used in high contrast) |
| `TableViewCellFindMatchMargin` | The space between the cell's edge and the highlight (used in high contrast) |

In a Windows contrast theme a match is not filled: it gets a ring in the highlight color just inside the cell, and
the current match a ring in the window text color, so the cell's text stays on the window background and the
borders of a selected or current cell still show around it. See [High contrast](accessibility.md#high-contrast).

The panel is a [`TableViewFindReplacePanel`](xref:WinUI.TableView.Controls.TableViewFindReplacePanel) with a default
style, `DefaultTableViewFindReplacePanelStyle`, that can be replaced.

## See also

- [Clipboard and copy/paste](clipboard.md)
- [Editing](editing.md)
- [Filtering](filtering.md)
