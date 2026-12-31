
# WinUI.TableView

**WinUI.TableView** is a lightweight and fast data grid control made for [WinUI](https://learn.microsoft.com/en-us/windows/apps/winui/winui3) apps and now supports the [Uno Platform](https://platform.uno/docs/index.html). It is easy to use, and capable of handling large numbers of items with a focus on performance. It hosts its rows in a virtualizing `ItemsRepeater`, so the number of row elements tracks the size of the viewport rather than the size of your data, while keeping the Fluent look and feel. It comes with all the essential features you need, plus extras like an Excel like column filter, options buttons (for columns and the TableView) and easy data export.

[![ci-build](https://github.com/w-ahmad/WinUI.TableView/actions/workflows/ci-build.yml/badge.svg)](https://github.com/w-ahmad/WinUI.TableView/actions/workflows/ci-build.yml)
[![cd-build](https://github.com/w-ahmad/WinUI.TableView/actions/workflows/cd-build.yml/badge.svg)](https://github.com/w-ahmad/WinUI.TableView/actions/workflows/cd-build.yml)
[![nuget](https://img.shields.io/nuget/v/WinUI.TableView)](https://www.nuget.org/packages/WinUI.TableView/)
[![nuget](https://img.shields.io/nuget/dt/WinUI.TableView)](https://www.nuget.org/packages/WinUI.TableView/)
[![docs](https://img.shields.io/badge/docs-available-blue)](https://w-ahmad.dev/WinUI.TableView/)

### [Samples App](https://github.com/w-ahmad/WinUI.TableView/tree/main/samples/WinUI.TableView.SampleApp)

Explore the interactive `WinUI.TableView` samples with code snippets in a Samples App on Microsoft Store or Uno Platorm WASM:

<a href="https://apps.microsoft.com/detail/9ntgb6lmjzx3?referrer=appbadge&mode=direct">
  <img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200"/>
</a>

<br>

<a href="https://tableview.samples.w-ahmad.dev/">
   <img align=center width="18%" src="https://raw.githubusercontent.com/unoplatform/styleguide/master/logo/uno-platform-logo-with-text.png" />
</a>

<br><br>

![WinUI.TableView Samples App](https://raw.githubusercontent.com/w-ahmad/WinUI.TableView/main/docs/images/sample-app-home.png)

## Features

- **Auto-generating Columns**: Automatically generate columns based on the data source.
- **Individual cell selection**: You can select any cell for the ease of access and better editing experience.
- **Copy row or cell content**: TableView allows you to copy rows or cells content, with the option to include or exclude column headers.
- **Editing**: Double-tap a cell or press F2 to edit it. Click a checkbox or switch once, or press Space in its cell, to toggle it. Selecting a row, moving focus outside the table, or unloading requests a commit that you can validate in `CellEditEnding`. [↗](https://w-ahmad.dev/WinUI.TableView/docs/editing.html)
- **Sorting**: Offers built in column sorting. [↗](https://w-ahmad.dev/WinUI.TableView/docs/sorting.html)
- **Grouping**: Multi-level column grouping with expand/collapse and full sort integration. [↗](https://w-ahmad.dev/WinUI.TableView/docs/grouping.html)
- **Hierarchical Data (Tree)**: Show a tree in the table with `ChildrenPath`: rows expand into their children at any depth, with per-level sorting, tree-aware filtering, load on demand and row virtualization. [↗](https://w-ahmad.dev/WinUI.TableView/docs/hierarchy.html)
- **Excel-like Column Filter**: TableView allows you to filter data within columns with an excel like flyout to enhance data exploration and analysis. [↗](https://w-ahmad.dev/WinUI.TableView/docs/filtering.html)
- **Export functionality**: Built-in export functionality to export data to CSV format. This feature can be enabled by setting the `ShowExportOptions = true`. [↗](https://w-ahmad.dev/WinUI.TableView/docs/export.html)
- **Grid Lines**: Display grid lines to improve data visibility and organization.
- **Localization**: Support for multiple languages to enhance usability for global audiences.
- **Alternate Row Colors**: Apply alternate row coloring for better readability and aesthetics.
- **Cell & Row Context Flyout**: Provides context flyouts for cells and rows to allow quick actions. [↗](https://w-ahmad.dev/WinUI.TableView/docs/context-flyouts.html)
- **Row Detail Template**: Displays expandable additional content for each row using `RowDetailsTemplate`. [↗](https://w-ahmad.dev/WinUI.TableView/docs/row-details.html)
- **Row Headers**: Adds header for each rows to display custom content using `RowHeaderTemplate`. [↗](https://w-ahmad.dev/WinUI.TableView/docs/row-headers.html)
- **Editing Events**: Provides events to control and respond to cell edit lifecycle actions. [↗](https://w-ahmad.dev/WinUI.TableView/docs/commands-events.html)
- **Column Clipboard Binding**: Enables custom clipboard copy behavior by binding column values for copy operations. [↗](https://w-ahmad.dev/WinUI.TableView/docs/clipboard.html)
- **Column Reordering**: Allows users to drag and rearrange columns at runtime. [↗](https://w-ahmad.dev/WinUI.TableView/docs/column-reordering.html)
- **Frozen Columns**: Keeps specified number of columns fixed in place while horizontally scrolling. [↗](https://w-ahmad.dev/WinUI.TableView/docs/frozen-columns.html)
- **Compact Mode Support**: Reduces row height and padding for higher data density layouts. [Fluent Compact sizing](https://learn.microsoft.com/en-us/windows/apps/design/style/spacing#fluent-compact-sizing)
- **Conditional Cell Styling**: Applies dynamic styles to rows or cells based on data-driven conditions. [↗](https://w-ahmad.dev/WinUI.TableView/docs/conditional-styling.html)

> 📖 Browse the full documentation at [**w-ahmad.dev/WinUI.TableView**](https://w-ahmad.dev/WinUI.TableView/)

## Uno Platform Support

`WinUI.TableView` is compatible with the Uno Platform, enabling you to use the control across multiple platforms.
Try the [Uno WASM Sample App](https://github.com/w-ahmad/WinUI.TableView/tree/main/samples/WinUI.TableView.SampleApp.Uno) here 👉 https://tableview.samples.w-ahmad.dev/

See the [Uno Platform getting started guide](https://w-ahmad.dev/WinUI.TableView/docs/getting-started-with-uno.html) for setup instructions.

## C++ Support

The same NuGet package carries a native build of the control for C++/WinRT WinUI apps: a WinRT component, `WinUI.TableView.Native`, that needs no .NET runtime. A [C++ sample app](https://github.com/w-ahmad/WinUI.TableView/tree/main/samples/CppSampleApp) is in the repository.

See the [C++ getting started guide](https://w-ahmad.dev/WinUI.TableView/docs/getting-started-with-cpp.html) for setup instructions and for what differs from C#.

## Getting Started

For a complete walkthrough, see the [**Getting Started guide**](https://w-ahmad.dev/WinUI.TableView/docs/getting-started.html) in the documentation.

### 1. Create a New WinUI 3 or Uno Project

If you don't already have a WinUI 3 project or Uno project, create one in Visual Studio.

### 2. Install NuGet Package

Install `WinUI.TableView` NuGet package to your app with your preferred method. Here is the one using NuGet Package Manager:

```bash
Install-Package WinUI.TableView
```
### 3. Add `WinUI.TableView` to Your XAML

In your `MainWindow.xaml`, add the `WinUI.TableView` control:

```xaml
<Window
    x:Class="App1.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:local="using:App1"
    xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
    xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
    mc:Ignorable="d"
    xmlns:tv="using:WinUI.TableView">

    <Grid>
        <tv:TableView x:Name="MyTableView"
            ItemsSource="{x:Bind ViewModel.Items}" />
    </Grid>
</Window>
```

### 4. Bind Data to `TableView`

In your `MainPage.xaml.cs`, set up the data context and bind data to the `TableView`:

```csharp
public sealed partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; } = new MainViewModel();

    public MainWindow()
    {
        this.InitializeComponent();
    }
}
```

Create a simple `MainViewModel` with a collection of items to display:

```csharp
public class MainViewModel
{
    public ObservableCollection<Item> Items { get; set; }

    public MainViewModel()
    {
        Items = new ObservableCollection<Item>
        {
            new Item { Name = "Item 1", Price = 10.0, Quantity = 1 },
            new Item { Name = "Item 2", Price = 15.0, Quantity = 2 },
            new Item { Name = "Item 3", Price = 20.0, Quantity = 3 },
            // Add more items here
        };
    }
}

public class Item 
{
    public string Name { get; set; }
    public double Price { get; set; }
    public int Quantity { get; set; }
}
```

### 5. Run Your Application

Build and run your application. You should see the `TableView` populated with the rows and cells from your `ViewModel`.

## Native AOT Compatibility

TableView relies heavily on runtime bindings and dynamic value resolution, which are not fully compatible with IL trimming and Native AOT by default.

In a Native AOT application, each type shown in a TableView needs two things. Mark it with the `WinRT.GeneratedBindableCustomProperty` attribute, which generates the code that bindings use to show and edit its values:

```cs
[WinRT.GeneratedBindableCustomProperty]
public partial class Person
{
    public string Name { get; set; }

    public int Age { get; set; }
}
```

Then keep its properties from being trimmed, with `DynamicDependency` on a method that always runs. TableView finds properties by name for auto-generated columns, sorting, filtering, grouping, copying and export, and none of these work with the first attribute alone:

```cs
using System.Diagnostics.CodeAnalysis;

public partial class App : Application
{
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(Person))]
    public App()
    {
        InitializeComponent();
    }
}
```

See the [AOT compatibility docs](https://w-ahmad.dev/WinUI.TableView/docs/aot-compatibility.html) for more details.

## Customization

You can customize the appearance and behavior of the `TableView` by modifying its properties, templates, and styles. For example:

- **Column Customization**: Define custom columns based on data types.
- **Is ReadOnly**: You can make any column or the TableView itself read only.
- **Sorting, Grouping, and Filtering**: Enable sorting, grouping, and filtering on specific columns or for the all columns.
- **Corner Button Mode**: Use the `CornerButtonMode` property to configure the corner button's behavior. You can select from:
    - `None`: No corner button.
    - `SelectAll`: Displays a "Select All" button.
    - `Options`: Displays an options menu.
- **Column Header and Cell Styles**: Customize the styles for column headers and cells to match your application's theme or specific design requirements.

```xml
<tv:TableView x:Name="MyTableView"
              ItemsSource="{x:Bind ViewModel.Items}"
              AutoGenerateColumns="False"
              xmlns:tv="using:WinUI.TableView">
    <tv:TableView.Columns>
        <tv:TableViewTextColumn Header="Name" Binding="{Binding Name}" />
        <tv:TableViewNumberColumn Header="Price" Binding="{Binding Price}" />
        <tv:TableViewTemplateColumn Header="Quantity">
            <tv:TableViewTemplateColumn.CellTemplate>
                <DataTemplate>
                    <TextBlock Text="{Binding Quantity}" />
                </DataTemplate>
            </tv:TableViewTemplateColumn.CellTemplate>
            <tv:TableViewTemplateColumn.EditingTemplate>
                <DataTemplate>
                    <NumberBox Value="{Binding Quantity, Mode=TwoWay}" />
                </DataTemplate>
            </tv:TableViewTemplateColumn.EditingTemplate>
        </tv:TableViewTemplateColumn>
    </tv:TableView.Columns>
</tv:TableView>
```

### Available Column Types

For full details on each column type, see the [Column Types documentation](https://w-ahmad.dev/WinUI.TableView/docs/column-types.html).

1. TableViewTextColumn
2. TableViewCheckBoxColumn
3. TableViewComboBoxColumn
4. TableViewNumberColumn
5. TableViewToggleSwitchColumn
6. TableViewTemplateColumn
7. TableViewTimeColumn
8. TableViewDateColumn
9. TableViewHyperlinkColumn

## Documentation

Full documentation is available at **[w-ahmad.dev/WinUI.TableView](https://w-ahmad.dev/WinUI.TableView/)**, including:

- [Getting Started](https://w-ahmad.dev/WinUI.TableView/docs/getting-started.html)
- [Getting Started with Uno Platform](https://w-ahmad.dev/WinUI.TableView/docs/getting-started-with-uno.html)
- [Defining Columns](https://w-ahmad.dev/WinUI.TableView/docs/defining-columns.html)
- [Column Types](https://w-ahmad.dev/WinUI.TableView/docs/column-types.html)
- [Binding Data](https://w-ahmad.dev/WinUI.TableView/docs/binding-data.html)
- [Editing](https://w-ahmad.dev/WinUI.TableView/docs/editing.html)
- [Sorting](https://w-ahmad.dev/WinUI.TableView/docs/sorting.html)
- [Grouping](https://w-ahmad.dev/WinUI.TableView/docs/grouping.html)
- [Hierarchical Data (Tree)](https://w-ahmad.dev/WinUI.TableView/docs/hierarchy.html)
- [Filtering](https://w-ahmad.dev/WinUI.TableView/docs/filtering.html)
- [Selection](https://w-ahmad.dev/WinUI.TableView/docs/selection.html)
- [Styling & Theming](https://w-ahmad.dev/WinUI.TableView/docs/styling.html)
- [Performance](https://w-ahmad.dev/WinUI.TableView/docs/performance.html)
- [API Reference](https://w-ahmad.dev/WinUI.TableView/api/)

## Contributing

Contributions are welcome from the community! If you find any issues or have suggestions for improvements, please submit them through the GitHub issue tracker or consider making a pull request.

#### Contributors
[![ci-build](https://contrib.rocks/image?repo=w-ahmad/WinUI.TableView)](https://github.com/w-ahmad/WinUI.TableView/graphs/contributors)

## License

This project is licensed under the [MIT License](https://github.com/w-ahmad/WinUI.TableView?tab=MIT-1-ov-file).
