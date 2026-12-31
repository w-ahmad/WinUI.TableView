# Grouping

`TableView` supports multi-level column grouping: collapsing rows into collapsible headers by one or more column values, with expand/collapse control per group and full integration with column sorting.

Grouping works on every target: Windows and all Uno Platform targets. Group headers are virtualized alongside the rows they cover, so scrolling a large grouped collection realizes only what is on screen, just as it does ungrouped.

## When to use it

Use grouping when users need to see data organized into categories - for example, orders grouped by status, or employees grouped by department and then by role. Combine it with [sorting](sorting.md) to control the order of both the groups and the items inside them.

## Basic example

Grouping is off by default. The simplest way to enable it is through the column header's options menu - open a column's options flyout and choose **Group**:

```xml
<tv:TableView ItemsSource="{x:Bind Products}" />
```

Clicking **Group** on the **Category** column collapses the rows into headers, one per distinct category value.

## Grouping programmatically

Grouping descriptions live on `TableView.GroupDescriptions`, similar to [`SortDescriptions`](sorting.md):

```csharp
tableView.GroupDescriptions.Add(new GroupDescription("Category"));
```

Add a second `GroupDescription` to group by more than one level - each additional description nests inside the previous one:

```csharp
tableView.GroupDescriptions.Add(new GroupDescription("Department"));
tableView.GroupDescriptions.Add(new GroupDescription("Role"));
```

This produces a two-level hierarchy: a header per department, and inside each, a header per role.

Remove all grouping:

```csharp
tableView.UngroupAll();
```

Or clear the `GroupDescriptions` collection directly - both have the same effect, and both reset the sort indicator on any column that was driving a group.

Ungrouping and later re-grouping the same column starts every group at [`DefaultGroupState`](#default-expandedcollapsed-state) again - any groups a user had individually expanded or collapsed before ungrouping do not carry over.

## Group headers: name and count

By default, each group header shows the group's key and item count. This comes from `TableView.DefaultGroupStyle`, which is used whenever `TableView.GroupStyle` is empty. Add your own `GroupStyle` entry to replace it:

```xml
<tv:TableView ItemsSource="{x:Bind Products}">
    <tv:TableView.GroupStyle>
        <GroupStyle>
            <GroupStyle.HeaderTemplate>
                <DataTemplate>
                    <StackPanel Orientation="Horizontal" Spacing="8">
                        <FontIcon Glyph="&#xE8B7;" />
                        <TextBlock Text="{Binding Key}" FontWeight="Bold" />
                        <TextBlock Text="{Binding Count}" Opacity="0.6" />
                    </StackPanel>
                </DataTemplate>
            </GroupStyle.HeaderTemplate>
        </GroupStyle>
    </tv:TableView.GroupStyle>
</tv:TableView>
```

`TableView.GroupStyle` holds one entry per nesting level: the first styles top-level group headers, the second styles the groups nested inside them, and so on. The last entry is reused for any level deeper than the list goes, so a single entry styles every level. A `GroupStyle.HeaderTemplateSelector`, when set, takes priority over its `HeaderTemplate`.

The header itself is always a [`TableViewGroupHeaderRow`](xref:WinUI.TableView.TableViewGroupHeaderRow); restyle it with an implicit style targeting that type. `GroupStyle.HeaderContainerStyle` is not applied.

The header's `DataContext` is a `TableViewGroupInfo` with these members:

| Member | Type | Description |
|---|---|---|
| `Key` | `object?` | The group's key value |
| `Count` | `int` | Total item count in the group, including nested subgroups |
| `IsExpanded` | `bool` | Whether the group's items are currently shown |
| `Level` | `int` | The group's zero-based nesting level: 0 for an outermost group |

## Expanding and collapsing groups

Each group header has a built-in expand/collapse button. Clicking it toggles `IsExpanded` for that group and shows or hides its items (or, for a non-leaf group in a multi-level hierarchy, its descendant subgroups and items).

Group headers are also reachable from the keyboard: the **Up** and **Down** arrow keys stop on a header between the rows around it, where **Space** or **Enter** toggles the group, **Left** collapses it and **Right** expands it. See [Keyboard navigation](accessibility.md#keyboard-navigation) for the full list of keys.

### Default expanded/collapsed state

Control whether newly created groups start out expanded or collapsed with `TableView.DefaultGroupState`:

```xml
<tv:TableView DefaultGroupState="Collapsed" />
```

| Value | Description |
|---|---|
| `Expanded` | Groups start expanded (all items visible) |
| `Collapsed` | Groups start collapsed (only headers visible) - the default |

Changing `DefaultGroupState` at runtime re-applies it to every group that has not been individually toggled away from the previous default. A group a user has explicitly expanded or collapsed keeps that state until toggled again.

### Toggling a group programmatically

Each entry in `TableView.CollectionView.CollectionGroups` implements the standard `ICollectionViewGroup` interface; its `Group` property is the `TableViewGroupInfo` whose `IsExpanded` you can set directly:

```csharp
var firstGroup = tableView.CollectionView.CollectionGroups?
    .Select(g => ((ICollectionViewGroup)g).Group)
    .OfType<TableViewGroupInfo>()
    .FirstOrDefault();

if (firstGroup is not null)
{
    firstGroup.IsExpanded = !firstGroup.IsExpanded;
}
```

### Hiding the expand/collapse button

To let groups start collapsed/expanded via `DefaultGroupState` without exposing a user-facing toggle, hide the button with `ShowGroupExpandCollapseButton`:

```xml
<tv:TableView ShowGroupExpandCollapseButton="False" />
```

Groups can still be toggled programmatically while the button is hidden.

### Sticky group headers

Enable sticky group headers so the current group's header stays pinned to the top of the viewport while scrolling through its items:

```xml
<tv:TableView AreStickyGroupHeadersEnabled="True" />
```

The pinned header is the one for the group the top visible row belongs to. It stays at the top edge until the next group's header scrolls up and pushes it out of the way. While pinned, it is drawn over the rows beneath it with an opaque background (the `TableViewGroupHeaderRowPinnedBackground` theme resource), and keyboard navigation keeps the current row below it rather than underneath it.

> **Note:** This only pins a single level of header at a time - with multi-level grouping, ancestor headers above the innermost one do not stack.

## Jumping between groups with SemanticZoom

On Windows, a grouped `TableView` can be the zoomed-in view of a [`SemanticZoom`](https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.semanticzoom). Give the zoomed-out view the table's `CollectionView.CollectionGroups` as its items; each entry's `Group` is a [`TableViewGroupInfo`](xref:WinUI.TableView.TableViewGroupInfo). Picking a group there scrolls the table to that group's header, and zooming out lands on the group at the top of the table. Clicking or tapping a group header in the table zooms out to that group; its expand/collapse button still only expands and collapses.

```xml
<SemanticZoom>
    <SemanticZoom.ZoomedInView>
        <tv:TableView x:Name="tableView" ItemsSource="{x:Bind Products}" />
    </SemanticZoom.ZoomedInView>
    <SemanticZoom.ZoomedOutView>
        <GridView x:Name="groupsView">
            <GridView.ItemTemplate>
                <DataTemplate>
                    <TextBlock Text="{Binding Group.Key}" />
                </DataTemplate>
            </GridView.ItemTemplate>
        </GridView>
    </SemanticZoom.ZoomedOutView>
</SemanticZoom>
```

```csharp
// CollectionGroups is null while the table is not grouped, so assign it once the table is grouped,
// and again whenever the table is grouped after having been ungrouped. Regrouping keeps the same collection.
groupsView.ItemsSource = tableView.CollectionView.CollectionGroups;
```

With nested grouping, `CollectionGroups` lists every group of every level in display order, and a subgroup can be picked just like an outer group. While the other view of the `SemanticZoom` is showing, the subgroups of collapsed groups are listed too, and picking one expands the groups it is nested in. Each group's `Level` tells the levels apart, for example to indent subgroups; read it in code or through an `x:Bind` function, as the Nested Semantic Zoom page of the sample app does. A zoomed-out view with items of its own can also be used when each item is an item of the table, which is scrolled into view with its collapsed groups expanded, or the key of an outermost group: picking a key scrolls the table to that group, but zooming out does not land on the matching item, because the table reports a `CollectionGroups` entry. Uno Platform does not implement `SemanticZoom`, so this is not available there.

## Sorting and grouping together

Grouping a column and sorting it are unified: grouping a column also drives its order, so a grouped column shows a sort direction indicator like any other sorted column, and clicking it toggles that direction instead of adding a separate sort.

- If the column already had its own sort applied when it's grouped, that sort description is kept (not discarded) and seeds the group's initial direction. Clicking the header keeps cycling through it three-state (ascending → descending → cleared) until it's eventually cleared - only then does ordering hand off fully to the group, which cycles two-state (ascending ↔ descending) from that point on. "Clear Sorting" is available up until that hand-off, as a shortcut past the three-state cycle.
- Grouping a column with no prior sort starts the group directly in two-state mode with a default ascending direction - there's no independent sort description to cycle through first.
- Either way, the chosen direction reorders both the group headers and the items inside each group.
- Ungrouping a column (via the header's **Ungroup** option, or `UngroupAll()`) removes any sort description tied to it and clears its sort direction indicator.

```csharp
// Groups by Category, then reorders both headers and each group's items descending
var categoryGroup = tableView.GroupDescriptions
    .OfType<GroupDescription>()
    .First();

categoryGroup.Direction = SortDirection.Descending;
tableView.RefreshGrouping();
```

### Sorting groups by item count

By default, groups are ordered by their key value. Set `GroupSortMode` on a `GroupDescription` to order groups by how many items they contain instead - "show the biggest group first":

```csharp
categoryGroup.SortMode = GroupSortMode.Count;
categoryGroup.Direction = SortDirection.Descending; // biggest group first
tableView.RefreshGrouping();
```

`Direction` still controls ascending/descending of whichever `SortMode` is set to. Groups with equal counts always break ties ascending by key, regardless of `Direction`. This is also available from a grouped column's own header flyout, as **Sort Groups by Count** / **Sort Groups by Value**.

## Refreshing groups

Call `TableView.RefreshGrouping()` to rebuild groups from the current data without user interaction - useful after mutating data outside an `ObservableCollection`:

```csharp
tableView.RefreshGrouping();
```

## Row and header indentation

For multi-level grouping, row cells and column headers automatically shift right by 24px for each grouping level beyond the first, keeping the deepest group header's content aligned with the columns beneath it. The first grouping level adds no indent.

## The Grouping event

Handle `TableView.Grouping` to intercept or supplement the built-in group logic when a column's **Group** option is used. Setting `e.Handled = true` prevents the default grouping from running:

```csharp
tableView.Grouping += (s, e) =>
{
    if (e.Column.Header?.ToString() == "Id")
    {
        // Don't allow grouping by Id
        e.Handled = true;
    }
};
```

`TableViewGroupingEventArgs` properties:

| Property | Description |
|---|---|
| `Column` | The column being grouped |
| `Handled` | Set `true` to suppress default grouping behavior |

## Checking grouping state

```csharp
bool isGrouped = tableView.IsGrouped; // true if any GroupDescription is applied
```

## Common options

| Property / Method / Event | Description |
|---|---|
| [`CanGroupColumns`](xref:WinUI.TableView.TableView.CanGroupColumns) | Enables or disables grouping for all columns |
| [`CanGroup`](xref:WinUI.TableView.TableViewColumn.CanGroup) | Per-column grouping toggle |
| [`GroupDescriptions`](xref:WinUI.TableView.TableView.GroupDescriptions) | Collection of active group descriptions |
| [`GroupSortMode`](xref:WinUI.TableView.GroupDescription.SortMode) | Orders groups by key (default) or item count |
| [`DefaultGroupStyle`](xref:WinUI.TableView.TableView.DefaultGroupStyle) | The `GroupStyle` applied when no custom `GroupStyle` entry is set |
| [`DefaultGroupState`](xref:WinUI.TableView.TableView.DefaultGroupState) | Whether new groups start expanded or collapsed |
| [`ShowGroupExpandCollapseButton`](xref:WinUI.TableView.TableView.ShowGroupExpandCollapseButton) | Shows or hides the per-group expand/collapse button |
| [`AreStickyGroupHeadersEnabled`](xref:WinUI.TableView.TableView.AreStickyGroupHeadersEnabled) | Pins the current group header to the top while scrolling |
| [`IsGrouped`](xref:WinUI.TableView.TableView.IsGrouped) | `true` if any grouping is applied |
| [`UngroupAll()`](xref:WinUI.TableView.TableView.UngroupAll) | Removes all grouping and resets affected columns' sort indicators |
| [`RefreshGrouping()`](xref:WinUI.TableView.TableView.RefreshGrouping) | Rebuilds groups from the current data without user interaction |
| [`Grouping`](xref:WinUI.TableView.TableView.Grouping) | Fires before the default group action runs; can be handled/suppressed |

## Notes and limitations

- Anything that rebuilds the view - grouping or ungrouping, expanding or collapsing a group, sorting, or adding or removing an item while grouped - clears the row and cell selection, because the row indexes it was based on change. `SelectionChanged` reports the rows that were deselected.
- A grouped column's order always needs a direction, so it never truly clears to unsorted the way an ungrouped column's third click does - see [Sorting and grouping together](#sorting-and-grouping-together) for the three-state-until-cleared-then-two-state cycle.
- Grouping and its implicit sort operate on the internal collection view. They do not mutate the original collection.
- Sticky group headers pin only one header level at a time.

## Related articles

- [Sorting](sorting.md)
- [Filtering](filtering.md)
- [Styling rows, cells, and headers](styling.md)
- [Events and commands reference](commands-events.md)
