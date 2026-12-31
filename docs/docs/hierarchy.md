# Hierarchical Data (Tree)

`TableView` can show a tree: every item can have child items, which are shown as rows below it when it is expanded. The table keeps its columns, so a tree row has the same cells, editing, selection, sorting and filtering as any other row.

The tree works on every target: Windows and all Uno Platform targets. Rows stay virtualized, and only the children of expanded items are read, so a tree of a million items opens as fast as a flat list of its root items.

![A tree of people in a TableView, with three levels expanded](../images/hierarchy-tree.png)

## When to use it

Use a tree when the items themselves form a hierarchy - folders and files, an organization chart, a bill of materials, tasks and subtasks. Use [grouping](grouping.md) instead when a flat list should be organized by the values of a column, and [row details](row-details.md) when a row has extra content that is not more rows.

## Basic example

Set `ChildrenPath` to the name of the property that holds an item's children. The items of `ItemsSource` are the roots:

```csharp
public partial class Employee
{
    public string Name { get; set; }
    public string Title { get; set; }
    public ObservableCollection<Employee> Reports { get; } = [];
}
```

```xml
<tv:TableView ItemsSource="{x:Bind People}"
              ChildrenPath="Reports"
              AutoGenerateColumns="False">
    <tv:TableView.Columns>
        <tv:TableViewTextColumn Header="Name" Binding="{Binding Name}" />
        <tv:TableViewTextColumn Header="Title" Binding="{Binding Title}" />
    </tv:TableView.Columns>
</tv:TableView>
```

A row whose item has children shows an expander. Each level is indented in the first visible column, and the other columns stay aligned.

The items of a tree do not have to be of one type. A folder and a file can be different classes, as long as the columns can bind to both; an item without the `ChildrenPath` property simply has no children.

## Describing the tree

| Property | Description |
|---|---|
| [`ChildrenPath`](xref:WinUI.TableView.TableView.ChildrenPath) | The property that holds an item's children. Setting it turns the table into a tree. |
| [`ChildrenSelector`](xref:WinUI.TableView.TableView.ChildrenSelector) | A function that returns an item's children. It takes precedence over `ChildrenPath` and uses no reflection. |
| [`HasChildrenPath`](xref:WinUI.TableView.TableView.HasChildrenPath) | A `bool` property that says whether an item has children, without the table reading them. |
| [`HasChildrenSelector`](xref:WinUI.TableView.TableView.HasChildrenSelector) | The same as a function. It takes precedence over `HasChildrenPath`. |
| [`IsExpandedPath`](xref:WinUI.TableView.TableView.IsExpandedPath) | A `bool` property of the items that holds whether an item is expanded. |
| [`DefaultExpandedLevels`](xref:WinUI.TableView.TableView.DefaultExpandedLevels) | How many levels start out expanded: `0` for none (the default), `1` for the roots, a negative number for every level. |
| [`IsHierarchical`](xref:WinUI.TableView.TableView.IsHierarchical) | Whether the table shows a tree. |

With functions instead of paths:

```csharp
tableView.ChildrenSelector = item => ((Employee)item).Reports;
tableView.HasChildrenSelector = item => ((Employee)item).Reports.Count > 0;
```

Setting both `ChildrenPath` and `ChildrenSelector` back to `null` shows the root items as a flat list again.

### Changes to the tree

The table follows the tree as it changes. When a children collection raises change notifications (`INotifyCollectionChanged`, such as `ObservableCollection<T>`), adding, removing, moving or replacing a child of an expanded item inserts or removes just the rows concerned, and the selection, the current cell and the scroll position stay where they are. A row also gains or loses its expander when its first child is added or its last child is removed.

An item that assigns a new collection to its children property is followed too when it raises `PropertyChanged` for that property.

The table only listens to the collections of expanded items and of the rows in view, and stops listening when it is unloaded.

## Expanding and collapsing

The user expands and collapses a row with its expander or the [keyboard](#keyboard). From code:

| Member | Description |
|---|---|
| [`ExpandItem`](xref:WinUI.TableView.TableView.ExpandItem*), [`CollapseItem`](xref:WinUI.TableView.TableView.CollapseItem*) | Expand or collapse one item. Raise the events below. |
| [`ExpandAll`](xref:WinUI.TableView.TableView.ExpandAll), [`CollapseAll`](xref:WinUI.TableView.TableView.CollapseAll) | Expand or collapse every item. `ExpandAll` reads the children of every item. |
| [`ExpandToLevel`](xref:WinUI.TableView.TableView.ExpandToLevel*) | Expand the first levels and collapse everything below them. |
| [`ExpandToItem`](xref:WinUI.TableView.TableView.ExpandToItem*) | Expand the items an item is below, so the item has a row. Follow it with `ScrollIntoView` to show the row. |
| [`IsItemExpanded`](xref:WinUI.TableView.TableView.IsItemExpanded*), [`HasChildItems`](xref:WinUI.TableView.TableView.HasChildItems*) | The state of an item. |
| [`GetItemLevel`](xref:WinUI.TableView.TableView.GetItemLevel*), [`GetParentItem`](xref:WinUI.TableView.TableView.GetParentItem*) | The depth of an item's row (`0` for a root) and the item its row is below. |

Collapsing a row deselects the rows it hides and raises `SelectionChanged` for them. If the current cell was in a hidden row, it moves to the row that was collapsed.

### Events

| Event | Description |
|---|---|
| [`RowExpanding`](xref:WinUI.TableView.TableView.RowExpanding) | Before a row is expanded. Set `Cancel = true` to keep it collapsed. |
| [`RowExpanded`](xref:WinUI.TableView.TableView.RowExpanded) | After a row has been expanded. |
| [`RowCollapsing`](xref:WinUI.TableView.TableView.RowCollapsing) | Before a row is collapsed. Set `Cancel = true` to keep it expanded. |
| [`RowCollapsed`](xref:WinUI.TableView.TableView.RowCollapsed) | After a row has been collapsed. |

The event arguments carry the `Item` and its `Level`. The events are raised when the user or `ExpandItem` and `CollapseItem` change a row, not by `ExpandAll`, `CollapseAll`, `ExpandToLevel` or a change of `DefaultExpandedLevels`.

### Keeping the expanded state in the items

Without `IsExpandedPath` the table remembers which items are expanded for as long as the items live, including across sorting and filtering.

With `IsExpandedPath` the state lives in your items: the table reads the property when it builds the rows, writes it when a row is expanded or collapsed (if the property can be set), and follows it when the item raises `PropertyChanged`.

```xml
<tv:TableView ItemsSource="{x:Bind Regions}"
              ChildrenPath="Children"
              IsExpandedPath="IsExpanded" />
```

## Loading children on demand

When reading the children is expensive, tell the table which items have children with `HasChildrenPath` or `HasChildrenSelector`, and load them in `RowExpanding`:

```xml
<tv:TableView x:Name="tableView"
              ItemsSource="{x:Bind Folders}"
              ChildrenPath="Children"
              HasChildrenPath="MayHaveChildren"
              RowExpanding="OnRowExpanding" />
```

```csharp
private async void OnRowExpanding(object? sender, TableViewRowExpansionChangingEventArgs e)
{
    if (e.Item is Folder { IsLoaded: false } folder)
    {
        folder.IsLoaded = true;

        foreach (var child in await LoadAsync(folder))
        {
            folder.Children.Add(child);
        }
    }
}
```

The row expands at once and the children appear as they are added to the collection. If it turns out that an item has no children, change the property behind `HasChildrenPath` and raise `PropertyChanged`; the expander goes away.

![Folders that load their content when they are first expanded](../images/hierarchy-load-on-demand.png)

## Sorting, filtering and grouping

- **Sorting** orders the children of every item among themselves, at every level. A child never leaves its parent.
- **Filtering** keeps an item that passes the filters, and every item above it, so the way to a match stays visible. The children of a matching item are still filtered themselves. The filter flyout of a column lists the values of every item of the tree, whether or not its row is expanded.
- **Grouping** groups the root items. Every root still expands into its children inside its group.

To show the matches of a search, expand the tree while a filter is active, for example with `ExpandAll()` or `DefaultExpandedLevels = -1`.

With [`AllowLiveShaping`](binding-data.md), an item whose property changes moves among its siblings, together with everything below it.

## Appearance

| Property | Description |
|---|---|
| [`HierarchyColumn`](xref:WinUI.TableView.TableView.HierarchyColumn) | The column that shows the expander and the indent. The first visible column when it is `null`. |
| [`HierarchyIndent`](xref:WinUI.TableView.TableView.HierarchyIndent) | The width of one level. The default is `16`. |
| [`HierarchyExpanderStyle`](xref:WinUI.TableView.TableView.HierarchyExpanderStyle) | The style of the `ToggleButton` that expands and collapses a row. |

The expander belongs to the row, not to the cell: any column type can be the tree column, including a [template column](column-types.md), and the cell's own content and editor are not changed. The cell only leaves room for the indent and the expander. The tree column can be [frozen](frozen-columns.md) so that the tree stays in view while the other columns scroll.

The expander is checked while its row is expanded. A custom style sets its `Width`, which is the room every row keeps for it:

```xml
<Style x:Key="PlusMinusExpanderStyle" TargetType="ToggleButton">
    <Setter Property="Width" Value="28" />
    <Setter Property="IsTabStop" Value="False" />
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="ToggleButton">
                <!-- A glyph that follows the Checked visual states -->
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

```xml
<tv:TableView HierarchyExpanderStyle="{StaticResource PlusMinusExpanderStyle}" />
```

The default expander follows these theme resources, which you can override: `TableViewHierarchyExpanderForeground`, `TableViewHierarchyExpanderForegroundPointerOver`, `TableViewHierarchyExpanderForegroundPressed`, `TableViewHierarchyExpanderBackgroundPointerOver`, `TableViewHierarchyExpanderBackgroundPressed`, `TableViewHierarchyExpanderWidth` and `TableViewHierarchyExpanderGlyphSize`.

## Keyboard

| Key | Action |
|---|---|
| **+** on the number pad, **Alt+Right** | Expand the current row |
| **-** on the number pad, **Alt+Left** | Collapse the current row |
| **Right**, when a whole row is current | Expand the row, or move to its first child when it is expanded |
| **Left**, when a whole row is current | Collapse the row, or move to its parent when it is collapsed or has no children |

While a cell is current, the plain arrow keys move between cells as usual. In a right-to-left layout the left and right keys are swapped.

## Accessibility

A row of a tree reports its level, and a row with children exposes the expand/collapse pattern, so a screen reader announces "expanded" or "collapsed" and can change it. See [Accessibility](accessibility.md).

## Native AOT and trimming

`ChildrenPath`, `HasChildrenPath` and `IsExpandedPath` read the properties by name, so in a trimmed or Native AOT app those properties must be [kept from trimming](aot-compatibility.md#how-to-keep-the-properties). `ChildrenSelector` and `HasChildrenSelector` use no reflection and need nothing.

## Notes and limitations

- The same item can appear in several places of the tree. Its expanded state is shared by all of its rows.
- An item that contains itself, directly or further down, is not expanded again inside itself, and a tree is followed to a depth of 512 levels.
- `ExpandAll` and `ExpandToItem` read the children of the items they pass, which defeats loading on demand for those items.
- `CollectionView`, `Items` and the row indexes of the table refer to the rows shown: the expanded part of the tree, in display order.
- In a C++ app the tree is described with `ChildrenSelector`; see [Getting Started with C++](getting-started-with-cpp.md#a-tree).

## Related articles

- [Grouping](grouping.md)
- [Row details](row-details.md)
- [Sorting](sorting.md)
- [Filtering](filtering.md)
- [Frozen columns](frozen-columns.md)
- [Styling](styling.md)
