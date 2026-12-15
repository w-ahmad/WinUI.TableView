# Column types

WinUI.TableView provides a set of built-in column types to handle the most common data types. All column types inherit from [`TableViewColumn`](xref:WinUI.TableView.TableViewColumn). Columns that bind to a data property inherit from [`TableViewBoundColumn`](xref:WinUI.TableView.TableViewBoundColumn), which adds the [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding), [`ElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.ElementStyle), and [`EditingElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.EditingElementStyle) properties.

## Choosing a column type

| Need | Recommended column type |
|---|---|
| Display and edit text | [`TableViewTextColumn`](xref:WinUI.TableView.TableViewTextColumn) |
| Display and edit numbers | [`TableViewNumberColumn`](xref:WinUI.TableView.TableViewNumberColumn) |
| Display and toggle a boolean value | [`TableViewCheckBoxColumn`](xref:WinUI.TableView.TableViewCheckBoxColumn) |
| Display and toggle a boolean with on/off labels | [`TableViewToggleSwitchColumn`](xref:WinUI.TableView.TableViewToggleSwitchColumn) |
| Select from a list of options | [`TableViewComboBoxColumn`](xref:WinUI.TableView.TableViewComboBoxColumn) |
| Display and edit a date | [`TableViewDateColumn`](xref:WinUI.TableView.TableViewDateColumn) |
| Display and edit a time | [`TableViewTimeColumn`](xref:WinUI.TableView.TableViewTimeColumn) |
| Show a clickable hyperlink | [`TableViewHyperlinkColumn`](xref:WinUI.TableView.TableViewHyperlinkColumn) |
| Use a completely custom cell UI | [`TableViewTemplateColumn`](xref:WinUI.TableView.TableViewTemplateColumn) |
| Custom UI with sort, filter, and export support | [`TableViewTemplateColumn`](xref:WinUI.TableView.TableViewTemplateColumn) with [`OperationContentBinding`](xref:WinUI.TableView.TableViewColumn.OperationContentBinding) |

## TableViewTextColumn

Displays a `TextBlock` and edits with a `TextBox`.

```xml
<tv:TableViewTextColumn Header="Name" Binding="{Binding Name}" />
```

| Property | Description |
|---|---|
| [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) | Two-way binding to the data property |
| [`ElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.ElementStyle) | Style for the display `TextBlock` |
| [`EditingElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.EditingElementStyle) | Style for the editing `TextBox` |

## TableViewNumberColumn

Displays a right-aligned `TextBlock` and edits with a `NumberBox`.

```xml
<tv:TableViewNumberColumn Header="Price" Binding="{Binding Price}" />
```

| Property | Description |
|---|---|
| [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) | Two-way binding to a numeric property |
| [`ElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.ElementStyle) | Style for the display `TextBlock` |
| [`EditingElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.EditingElementStyle) | Style for the editing `NumberBox` |

## TableViewCheckBoxColumn

Displays a `CheckBox`. A single click starts editing and toggles the checkbox. The checkbox is read-only when the column or `TableView` is read-only.

```xml
<tv:TableViewCheckBoxColumn Header="In Stock" Binding="{Binding InStock}" />
```

| Property | Description |
|---|---|
| [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) | Two-way binding to a `bool` property |
| [`ElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.ElementStyle) | Style for the `CheckBox` |

## TableViewToggleSwitchColumn

Displays a `ToggleSwitch`. Like [`TableViewCheckBoxColumn`](xref:WinUI.TableView.TableViewCheckBoxColumn), uses a single element for display and editing.

```xml
<tv:TableViewToggleSwitchColumn Header="Active" Binding="{Binding IsActive}" />
```

| Property | Description |
|---|---|
| [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) | Two-way binding to a `bool` property |
| [`OnContent`](xref:WinUI.TableView.TableViewToggleSwitchColumn.OnContent) | Content shown on the switch when it is on |
| [`OffContent`](xref:WinUI.TableView.TableViewToggleSwitchColumn.OffContent) | Content shown on the switch when it is off |
| [`ElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.ElementStyle) | Style for the `ToggleSwitch` |

```xml
<tv:TableViewToggleSwitchColumn Header="Active"
                                Binding="{Binding IsActive}"
                                OnContent="Yes"
                                OffContent="No" />
```

## TableViewComboBoxColumn

Displays a `TextBlock` and edits with a `ComboBox`.

```xml
<tv:TableViewComboBoxColumn Header="Category"
                            Binding="{Binding Category}"
                            ItemsSource="{x:Bind Categories}" />
```

| Property | Description |
|---|---|
| [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) | Two-way binding to the selected value/item |
| [`ItemsSource`](xref:WinUI.TableView.TableViewComboBoxColumn.ItemsSource) | The list of items to show in the dropdown. A list (`List<T>`, `ObservableCollection<T>`) works best; see [Performance guidance](performance.md#collection-type) |
| [`DisplayMemberPath`](xref:WinUI.TableView.TableViewComboBoxColumn.DisplayMemberPath) | Property path used to display the item text |
| [`SelectedValuePath`](xref:WinUI.TableView.TableViewComboBoxColumn.SelectedValuePath) | Property path for the selected value |
| [`IsEditable`](xref:WinUI.TableView.TableViewComboBoxColumn.IsEditable) | Whether the ComboBox allows free-form text input |
| [`TextBinding`](xref:WinUI.TableView.TableViewComboBoxColumn.TextBinding) | Optional separate binding for the ComboBox text when [`IsEditable`](xref:WinUI.TableView.TableViewComboBoxColumn.IsEditable) is true |
| [`SelectedValueBinding`](xref:WinUI.TableView.TableViewComboBoxColumn.SelectedValueBinding) | Optional binding for the selected value when using [`SelectedValuePath`](xref:WinUI.TableView.TableViewComboBoxColumn.SelectedValuePath) |
| [`ElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.ElementStyle) | Style for the display `TextBlock` |
| [`EditingElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.EditingElementStyle) | Style for the editing `ComboBox` |

### Example with a complex object list

```csharp
public record Category(int Id, string Name);

// In your ViewModel:
public IList<Category> Categories { get; } = new List<Category>
{
    new(1, "Electronics"),
    new(2, "Clothing"),
    new(3, "Food"),
};
```

```xml
<tv:TableViewComboBoxColumn Header="Category"
                            Binding="{Binding CategoryId}"
                            ItemsSource="{x:Bind ViewModel.Categories}"
                            DisplayMemberPath="Name"
                            SelectedValuePath="Id" />
```

## TableViewDateColumn

Displays a formatted date string and edits with a custom `TableViewDatePicker`. Supports `DateOnly`, `DateTime`, and `DateTimeOffset` property types.

```xml
<tv:TableViewDateColumn Header="Order Date" Binding="{Binding OrderDate}" />
```

| Property | Type | Default | Description |
|---|---|---|---|
| [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) | [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) | — | Two-way binding to the date property |
| [`DateFormat`](xref:WinUI.TableView.TableViewDateColumn.DateFormat) | `string` | `"shortdate"` | Display format string (WinRT format) |
| [`MinDate`](xref:WinUI.TableView.TableViewDateColumn.MinDate) | `DateTimeOffset` | `DateTimeOffset.MinValue` | Minimum selectable date |
| [`MaxDate`](xref:WinUI.TableView.TableViewDateColumn.MaxDate) | `DateTimeOffset` | `DateTimeOffset.MaxValue` | Maximum selectable date |
| [`IsTodayHighlighted`](xref:WinUI.TableView.TableViewDateColumn.IsTodayHighlighted) | `bool` | `true` | Highlights today in the calendar |
| [`IsOutOfScopeEnabled`](xref:WinUI.TableView.TableViewDateColumn.IsOutOfScopeEnabled) | `bool` | `true` | Enables out-of-scope dates |
| [`IsGroupLabelVisible`](xref:WinUI.TableView.TableViewDateColumn.IsGroupLabelVisible) | `bool` | `true` | Shows the month/year label |
| [`FirstDayOfWeek`](xref:WinUI.TableView.TableViewDateColumn.FirstDayOfWeek) | `DayOfWeek` | `Sunday` | First day of the week in the calendar |
| [`PlaceHolderText`](xref:WinUI.TableView.TableViewDateColumn.PlaceHolderText) | `string?` | localized | Placeholder when no date is selected |
| [`ElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.ElementStyle) | `Style` | — | Style for the display `TextBlock` |
| [`EditingElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.EditingElementStyle) | `Style` | — | Style for the `TableViewDatePicker` |

## TableViewTimeColumn

Displays a formatted time string and edits with a custom `TableViewTimePicker`. Supports `TimeOnly`, `TimeSpan`, `DateTime`, and `DateTimeOffset` property types.

```xml
<tv:TableViewTimeColumn Header="Meeting Time" Binding="{Binding MeetingTime}" />
```

| Property | Type | Default | Description |
|---|---|---|---|
| [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) | [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) | — | Two-way binding to the time property |
| [`ClockIdentifier`](xref:WinUI.TableView.TableViewTimeColumn.ClockIdentifier) | `string` | system clock | `"12HourClock"` or `"24HourClock"` |
| [`MinuteIncrement`](xref:WinUI.TableView.TableViewTimeColumn.MinuteIncrement) | `int` | `1` | Minute step in the time picker |
| [`PlaceholderText`](xref:WinUI.TableView.TableViewTimeColumn.PlaceholderText) | `string?` | localized | Placeholder when no time is selected |
| [`ElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.ElementStyle) | `Style` | — | Style for the display `TextBlock` |
| [`EditingElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.EditingElementStyle) | `Style` | — | Style for the `TableViewTimePicker` |

## TableViewHyperlinkColumn

Displays a `HyperlinkButton`. The [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) property sets the navigation URI.

```xml
<tv:TableViewHyperlinkColumn Header="Website" Binding="{Binding WebsiteUrl}" />
```

| Property | Description |
|---|---|
| [`Binding`](xref:WinUI.TableView.TableViewBoundColumn.Binding) | Binding for the `NavigateUri`; also used for content if [`ContentBinding`](xref:WinUI.TableView.TableViewHyperlinkColumn.ContentBinding) is not set |
| [`ContentBinding`](xref:WinUI.TableView.TableViewHyperlinkColumn.ContentBinding) | Optional separate binding for the visible link text |
| [`ElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.ElementStyle) | Style for the `HyperlinkButton` |
| [`EditingElementStyle`](xref:WinUI.TableView.TableViewBoundColumn.EditingElementStyle) | Style for the editing `TextBox` |

```xml
<!-- Show a friendly label instead of the raw URL -->
<tv:TableViewHyperlinkColumn Header="Website"
                             Binding="{Binding WebsiteUrl}"
                             ContentBinding="{Binding WebsiteLabel}" />
```

## TableViewTemplateColumn

The most flexible column type. Uses `DataTemplate`s for both display and editing. By default, [`CanSort`](xref:WinUI.TableView.TableViewColumn.CanSort) and [`CanFilter`](xref:WinUI.TableView.TableViewColumn.CanFilter) are `false` because there is no bound property path to sort or filter on.

```xml
<tv:TableViewTemplateColumn Header="Rating">
    <tv:TableViewTemplateColumn.CellTemplate>
        <DataTemplate>
            <RatingControl Value="{Binding Rating}" IsReadOnly="True" />
        </DataTemplate>
    </tv:TableViewTemplateColumn.CellTemplate>
    <tv:TableViewTemplateColumn.EditingTemplate>
        <DataTemplate>
            <RatingControl Value="{Binding Rating, Mode=TwoWay}" />
        </DataTemplate>
    </tv:TableViewTemplateColumn.EditingTemplate>
</tv:TableViewTemplateColumn>
```

| Property | Description |
|---|---|
| [`CellTemplate`](xref:WinUI.TableView.TableViewTemplateColumn.CellTemplate) | `DataTemplate` for the display element (the content property) |
| [`CellTemplateSelector`](xref:WinUI.TableView.TableViewTemplateColumn.CellTemplateSelector) | `DataTemplateSelector` to choose the display template per item |
| [`EditingTemplate`](xref:WinUI.TableView.TableViewTemplateColumn.EditingTemplate) | `DataTemplate` for the editing element |
| [`EditingTemplateSelector`](xref:WinUI.TableView.TableViewTemplateColumn.EditingTemplateSelector) | `DataTemplateSelector` to choose the editing template per item |

If [`EditingTemplate`](xref:WinUI.TableView.TableViewTemplateColumn.EditingTemplate) is not set, the display [`CellTemplate`](xref:WinUI.TableView.TableViewTemplateColumn.CellTemplate) is reused during editing.

### Using OperationContentBinding for sort/filter

To enable sorting or filtering on a [`TableViewTemplateColumn`](xref:WinUI.TableView.TableViewTemplateColumn), set [`OperationContentBinding`](xref:WinUI.TableView.TableViewColumn.OperationContentBinding) to point to the underlying property:

```xml
<tv:TableViewTemplateColumn Header="Rating" CanSort="True" CanFilter="True">
    <tv:TableViewTemplateColumn.OperationContentBinding>
        <Binding Path="Rating" />
    </tv:TableViewTemplateColumn.OperationContentBinding>
    <tv:TableViewTemplateColumn.CellTemplate>
        <DataTemplate>
            <RatingControl Value="{Binding Rating}" IsReadOnly="True" />
        </DataTemplate>
    </tv:TableViewTemplateColumn.CellTemplate>
</tv:TableViewTemplateColumn>
```

## ElementStyle and EditingElementStyle

[`TableViewBoundColumn`](xref:WinUI.TableView.TableViewBoundColumn) exposes two style properties for the generated display and editing elements:

```xml
<tv:TableViewTextColumn Header="Name" Binding="{Binding Name}">
    <tv:TableViewTextColumn.ElementStyle>
        <Style TargetType="TextBlock" BasedOn="{StaticResource DefaultTableViewTextBlockElementStyle}">
            <Setter Property="FontWeight" Value="Bold" />
        </Style>
    </tv:TableViewTextColumn.ElementStyle>
    <tv:TableViewTextColumn.EditingElementStyle>
        <Style TargetType="TextBox" BasedOn="{StaticResource DefaultTableViewTextBoxEditingElementStyle}">
            <Setter Property="Background" Value="LightYellow" />
        </Style>
    </tv:TableViewTextColumn.EditingElementStyle>
</tv:TableViewTextColumn>
```

### Default element styles

The built-in columns give their elements what they need to sit well in a cell, such as the `12,0,12,0` margin of a `TextBlock`. A column whose `ElementStyle` or `EditingElementStyle` is not set applies these defaults itself. The library also publishes them as styles, so a style of your own can build on them. Columns that show the same kind of element share one style.

| Key | Target type | Used by |
|---|---|---|
| `DefaultTableViewTextBlockElementStyle` | `TextBlock` | Text, combo box, date and time columns |
| `DefaultTableViewNumberTextBlockElementStyle` | `TextBlock` | Number column (based on `DefaultTableViewTextBlockElementStyle`, right-aligned) |
| `DefaultTableViewCheckBoxElementStyle` | `CheckBox` | Check box column |
| `DefaultTableViewToggleSwitchElementStyle` | `ToggleSwitch` | Toggle switch column |
| `DefaultTableViewHyperlinkButtonElementStyle` | `HyperlinkButton` | Hyperlink column |
| `DefaultTableViewTextBoxEditingElementStyle` | `TextBox` | Text and hyperlink columns |
| `DefaultTableViewNumberBoxEditingElementStyle` | `NumberBox` | Number column |
| `DefaultTableViewComboBoxEditingElementStyle` | `ComboBox` | Combo box column |
| `DefaultTableViewDatePickerEditingElementStyle` | `TableViewDatePicker` | Date column |
| `DefaultTableViewTimePickerEditingElementStyle` | `TableViewTimePicker` | Time column |

A style of your own replaces the defaults, so base it on the matching default style to keep the margin and alignment. Merge the library's dictionary into the resources of your app, or of the page that uses the keys, to make them available:

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <XamlControlsResources xmlns="using:Microsoft.UI.Xaml.Controls" />
            <ResourceDictionary Source="ms-appx:///WinUI.TableView/Themes/TableViewColumnStyles.xaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

The same styles suit a column type of your own that shows one of these elements:

```xml
<local:MyTextColumn ElementStyle="{StaticResource DefaultTableViewTextBlockElementStyle}" />
```

## Notes and limitations

- [`TableViewCheckBoxColumn`](xref:WinUI.TableView.TableViewCheckBoxColumn) and [`TableViewToggleSwitchColumn`](xref:WinUI.TableView.TableViewToggleSwitchColumn) use a single element (`UseSingleElement = true`). Clicking the control or pressing **Space** starts an edit and toggles the value. Press **Enter** or **Tab** to commit, or **Escape** to cancel.
- [`TableViewTemplateColumn`](xref:WinUI.TableView.TableViewTemplateColumn) does not support sorting or filtering by default. Set [`OperationContentBinding`](xref:WinUI.TableView.TableViewColumn.OperationContentBinding) to enable these features.
- [`TableViewDateColumn`](xref:WinUI.TableView.TableViewDateColumn) and [`TableViewTimeColumn`](xref:WinUI.TableView.TableViewTimeColumn) automatically detect the property type (`DateOnly`, `DateTime`, `DateTimeOffset`, `TimeOnly`, `TimeSpan`) and configure the picker accordingly.

## Related articles

- [Defining columns](defining-columns.md)
- [Column sizing](column-sizing.md)
- [Editing](editing.md)
- [Styling rows, cells, and headers](styling.md)
