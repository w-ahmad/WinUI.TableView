# Styling rows, cells, and headers

`TableView` provides several ways to customize the appearance of rows, cells, and column headers. You can apply global styles, per-column styles, grid line settings, and alternate row colors.

## When to use it

Use styling to match your application's design language, improve readability with alternating row colors, or add visual structure with grid lines.

## Cell style

Apply a style to all cells in the table:

```xml
<tv:TableView ItemsSource="{x:Bind Products}">
    <tv:TableView.CellStyle>
        <Style TargetType="tv:TableViewCell">
            <Setter Property="Padding" Value="8,4" />
            <Setter Property="FontSize" Value="13" />
        </Style>
    </tv:TableView.CellStyle>
</tv:TableView>
```

Apply a style to all cells in a specific column:

```xml
<tv:TableViewTextColumn Header="Name" Binding="{Binding Name}">
    <tv:TableViewTextColumn.CellStyle>
        <Style TargetType="tv:TableViewCell">
            <Setter Property="Background" Value="#F0F4FF" />
        </Style>
    </tv:TableViewTextColumn.CellStyle>
</tv:TableViewTextColumn>
```

## Column header style

Apply a style to all column headers:

```xml
<tv:TableView ItemsSource="{x:Bind Products}">
    <tv:TableView.ColumnHeaderStyle>
        <Style TargetType="tv:TableViewColumnHeader">
            <Setter Property="Background" Value="{ThemeResource AccentFillColorDefaultBrush}" />
            <Setter Property="Foreground" Value="White" />
            <Setter Property="FontWeight" Value="SemiBold" />
        </Style>
    </tv:TableView.ColumnHeaderStyle>
</tv:TableView>
```

Apply a style to a specific column's header:

```xml
<tv:TableViewTextColumn Header="Price" Binding="{Binding Price}">
    <tv:TableViewTextColumn.HeaderStyle>
        <Style TargetType="tv:TableViewColumnHeader">
            <Setter Property="HorizontalContentAlignment" Value="Right" />
        </Style>
    </tv:TableViewTextColumn.HeaderStyle>
</tv:TableViewTextColumn>
```

## Element style and editing element style

For bound column types, use [`ElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.ElementStyle) to style the display element and [`EditingElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.EditingElementStyle) to style the editing element:

```xml
<tv:TableViewTextColumn Header="Notes" Binding="{Binding Notes}">
    <tv:TableViewTextColumn.ElementStyle>
        <Style TargetType="TextBlock" BasedOn="{StaticResource DefaultTableViewTextBlockElementStyle}">
            <Setter Property="Foreground" Value="{ThemeResource TextFillColorSecondaryBrush}" />
            <Setter Property="FontStyle" Value="Italic" />
        </Style>
    </tv:TableViewTextColumn.ElementStyle>
    <tv:TableViewTextColumn.EditingElementStyle>
        <Style TargetType="TextBox" BasedOn="{StaticResource DefaultTableViewTextBoxEditingElementStyle}">
            <Setter Property="MaxLength" Value="200" />
        </Style>
    </tv:TableViewTextColumn.EditingElementStyle>
</tv:TableViewTextColumn>
```

A style set here replaces the column's defaults for the element, such as its margin and alignment. Base your style on the matching default style, as above, to keep them. See [Default element styles](column-types.md#default-element-styles) for the keys and how to make them available to your app.

## Alternating row colors

Set background and/or foreground for even-indexed rows:

```xml
<tv:TableView AlternateRowBackground="#50515C6B"
              AlternateRowForeground="#FF00FFFF" />
```

The alternate style is applied to even rows (0-based index: rows 0, 2, 4, …).

![Alternating row background colors](../images/styling-alternating-rows.png)

## Grid lines

Control the visibility and appearance of grid lines:

```xml
<tv:TableView GridLinesVisibility="All"
              HorizontalGridLinesStrokeThickness="1"
              VerticalGridLinesStrokeThickness="1"
              HorizontalGridLinesStroke="#E0E0E0"
              VerticalGridLinesStroke="#E0E0E0" />
```

| Property | Type | Default | Description |
|---|---|---|---|
| [`GridLinesVisibility`](xref:WinUI.TableView.TableView.GridLinesVisibility) | [`TableViewGridLinesVisibility`](xref:WinUI.TableView.TableViewGridLinesVisibility) | `All` | Which grid lines to show for data rows |
| [`HeaderGridLinesVisibility`](xref:WinUI.TableView.TableView.HeaderGridLinesVisibility) | [`TableViewGridLinesVisibility`](xref:WinUI.TableView.TableViewGridLinesVisibility) | `All` | Which grid lines to show in the header row |
| [`HorizontalGridLinesStrokeThickness`](xref:WinUI.TableView.TableView.HorizontalGridLinesStrokeThickness) | `double` | `1` | Thickness of horizontal lines |
| [`VerticalGridLinesStrokeThickness`](xref:WinUI.TableView.TableView.VerticalGridLinesStrokeThickness) | `double` | `1` | Thickness of vertical lines |
| [`HorizontalGridLinesStroke`](xref:WinUI.TableView.TableView.HorizontalGridLinesStroke) | `Brush` | theme default | Color of horizontal lines |
| [`VerticalGridLinesStroke`](xref:WinUI.TableView.TableView.VerticalGridLinesStroke) | `Brush` | theme default | Color of vertical lines |

[`TableViewGridLinesVisibility`](xref:WinUI.TableView.TableViewGridLinesVisibility) values:

| Value | Description |
|---|---|
| [`All`](xref:WinUI.TableView.TableViewGridLinesVisibility.All) | Both horizontal and vertical grid lines |
| [`Horizontal`](xref:WinUI.TableView.TableViewGridLinesVisibility.Horizontal) | Only horizontal lines |
| [`Vertical`](xref:WinUI.TableView.TableViewGridLinesVisibility.Vertical) | Only vertical lines |
| [`None`](xref:WinUI.TableView.TableViewGridLinesVisibility.None) | No grid lines |

### Hide all grid lines

```xml
<tv:TableView GridLinesVisibility="None"
              HeaderGridLinesVisibility="None" />
```

## Summary of styling properties

| Property | Target | Level |
|---|---|---|
| [`CellStyle`](xref:WinUI.TableView.TableView.CellStyle) | [`TableViewCell`](xref:WinUI.TableView.TableViewCell) | Table or column |
| [`ColumnHeaderStyle`](xref:WinUI.TableView.TableView.ColumnHeaderStyle) | [`TableViewColumnHeader`](xref:WinUI.TableView.TableViewColumnHeader) | Table |
| [`TableViewColumn.HeaderStyle`](xref:WinUI.TableView.TableViewColumn.HeaderStyle) | [`TableViewColumnHeader`](xref:WinUI.TableView.TableViewColumnHeader) | Column |
| [`TableViewColumn.CellStyle`](xref:WinUI.TableView.TableViewColumn.CellStyle) | [`TableViewCell`](xref:WinUI.TableView.TableViewCell) | Column |
| [`TableViewBoundColumn.ElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.ElementStyle) | Display element (e.g. `TextBlock`) | Column |
| [`TableViewBoundColumn.EditingElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.EditingElementStyle) | Editing element (e.g. `TextBox`) | Column |
| [`AlternateRowBackground`](xref:WinUI.TableView.TableView.AlternateRowBackground) | Row background | Table |
| [`AlternateRowForeground`](xref:WinUI.TableView.TableView.AlternateRowForeground) | Row foreground | Table |
| [`GridLinesVisibility`](xref:WinUI.TableView.TableView.GridLinesVisibility) | Grid lines | Table |
| [`HierarchyExpanderStyle`](xref:WinUI.TableView.TableView.HierarchyExpanderStyle) | The `ToggleButton` that expands and collapses a row of a [tree](hierarchy.md#appearance) | Table |
| [`HierarchyIndent`](xref:WinUI.TableView.TableView.HierarchyIndent) | The indent of each level of a tree | Table |
| [`HeaderGridLinesVisibility`](xref:WinUI.TableView.TableView.HeaderGridLinesVisibility) | Header grid lines | Table |

## Related articles

- [Conditional cell styling](conditional-styling.md)
- [Column types](column-types.md)
- [Row details](row-details.md)
