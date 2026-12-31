# Native AOT compatibility

`TableView` relies on runtime bindings and dynamic value resolution for features like sorting, filtering, editing, clipboard, and export. These mechanisms are not fully compatible with IL trimming and Native AOT by default. This page explains what you need to do to make your app work correctly under `<PublishAot>true</PublishAot>`.

> **See also:** [Native AOT deployment overview (.NET)](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/) · [C#/WinRT overview](https://learn.microsoft.com/en-us/windows/apps/develop/platform/csharp-winrt/)

## When this applies

You need to follow this guidance if **any** of the following are true for your project:

- `<PublishAot>true</PublishAot>` is set in your `.csproj`
- `<PublishTrimmed>true</PublishTrimmed>` is set in your `.csproj`
- You see AOT/trimming warnings related to `WinRT` or binding at compile time

## The rule

Under Native AOT, a model class shown in a `TableView` needs two things:

1. **Binding code.** Mark the class with `[WinRT.GeneratedBindableCustomProperty]` and declare it as `partial`, so that `{Binding}` can read and write its properties.
2. **Its properties kept from trimming.** Add `[DynamicDependency]` for the class to a method that always runs, so that `TableView` can find its properties by name through reflection.

The attribute only generates binding code. It does not keep the properties for reflection, so on its own it is not enough:

| Feature | `[GeneratedBindableCustomProperty]` | Properties kept from trimming | If the properties are not kept |
|---|---|---|---|
| Showing and editing values in bound columns and `{Binding}` templates | Required | Not needed | |
| Editing in date columns | Required | Required | Picking a date throws `InvalidCastException`, unless the property is a `DateTimeOffset` |
| Editing in time columns | Required | Required | The picked time is not saved, unless the property is a `TimeSpan` |
| Auto-generated columns | Required to show the values | Required | No columns are created |
| Sorting | Not needed | Required | The order does not change |
| Grouping | Not needed | Required | The header's **Group** command throws `InvalidOperationException`; a `GroupDescription` with a property name puts all rows in one group |
| Filter flyout | Not needed | Required | Loading the values throws `ArgumentException` |
| Copy and CSV export | Not needed | Required | The type name is written instead of the value |
| Paste | Not needed | Required | The value is not changed |
| A tree with `ChildrenPath`, `HasChildrenPath` or `IsExpandedPath` | Not needed | Required | The rows have no expander, or do not follow the property. `ChildrenSelector` and `HasChildrenSelector` need nothing |

Traditional binding (`{Binding PropertyName}`) resolves property values at runtime using the WinRT binding infrastructure. Under Native AOT, that infrastructure requires the `[WinRT.GeneratedBindableCustomProperty]` attribute to generate the necessary binding metadata at compile time. This attribute is part of [C#/WinRT](https://github.com/microsoft/CsWinRT).

## What needs the attribute

This section is about the first part of the rule. The second part applies whichever column type you use; see [How to keep the properties](#how-to-keep-the-properties).

### Bound columns (attribute required)

Columns that use a `Binding` property — all built-in bound column types — resolve values at runtime through the WinRT binding system:

```xml
<tv:TableViewTextColumn    Header="Name"   Binding="{Binding Name}" />
<tv:TableViewNumberColumn  Header="Price"  Binding="{Binding Price}" />
<tv:TableViewCheckBoxColumn Header="Active" Binding="{Binding IsActive}" />
<tv:TableViewDateColumn    Header="Due"    Binding="{Binding DueDate}" />
<tv:TableViewTimeColumn    Header="Time"   Binding="{Binding ActiveAt}" />
<tv:TableViewComboBoxColumn Header="Role"  Binding="{Binding Role}" />
<tv:TableViewHyperlinkColumn Header="Url"  Binding="{Binding Url}" />
```

Any model class whose properties are accessed by these columns **must** have the attribute.

### Template columns with `{Binding}` (attribute required)

If your `CellTemplate` or `EditingTemplate` uses `{Binding}` to access model properties, the attribute is still required:

```xml
<tv:TableViewTemplateColumn Header="Status">
    <tv:TableViewTemplateColumn.CellTemplate>
        <DataTemplate>
            <!-- {Binding} requires the attribute on the model -->
            <TextBlock Text="{Binding StatusLabel}" />
        </DataTemplate>
    </tv:TableViewTemplateColumn.CellTemplate>
</tv:TableViewTemplateColumn>
```

### Template columns with `{x:Bind}` (attribute NOT required)

When a `TableViewTemplateColumn` uses `{x:Bind}` exclusively in its templates, the binding is compiled at build time and does **not** require the attribute on the model:

```xml
<tv:TableViewTemplateColumn Header="Status">
    <tv:TableViewTemplateColumn.CellTemplate>
        <DataTemplate x:DataType="local:Product">
            <!-- x:Bind generates compile-time code — no attribute needed -->
            <TextBlock Text="{x:Bind StatusLabel}" />
        </DataTemplate>
    </tv:TableViewTemplateColumn.CellTemplate>
</tv:TableViewTemplateColumn>
```

This covers only what the cell shows. If the column also sets `SortMemberPath`, `OperationContentBinding` or `ClipboardContentBinding`, `TableView` reads those properties by name, so they must be [kept from trimming](#how-to-keep-the-properties).

### TableView's own types (attribute not used)

The library's own types (`TableViewRow`, `TableViewCell`, `TableViewRowHeader`, `TableViewGroupInfo` and the column types) do not carry the attribute, and the library does not need it on them. In your own styles and templates, reach them with `{x:Bind}` or `TemplateBinding`, or bind to a dependency property of the `TableView`; a `{Binding}` path through one of their plain properties (`TableView`, `Column`, `Cells`, `IsCurrent`) does not resolve under Native AOT. `{Binding Key}` and `{Binding Count}` in a group header template do, because both are dependency properties.

## How to apply the attribute

Add `[WinRT.GeneratedBindableCustomProperty]` to your model class and mark it as `partial`:

```csharp
using WinRT;

[GeneratedBindableCustomProperty]
public partial class Product
{
    public string? Name { get; set; }
    public double Price { get; set; }
    public bool InStock { get; set; }
}
```

> **Important:** The class **must** be `partial`. Without `partial`, the source generator cannot emit the required binding implementation and the build will fail.

## How to keep the properties

Add [`[DynamicDependency]`](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.codeanalysis.dynamicdependencyattribute) to a method that always runs, such as the `App` constructor, with one line for each model class:

```csharp
using System.Diagnostics.CodeAnalysis;

public partial class App : Application
{
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(Product))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(Order))]
    public App()
    {
        InitializeComponent();
    }
}
```

> **Important:** Putting `[DynamicallyAccessedMembers]` on the model class does not have the same effect. The properties are still removed.

## Using CommunityToolkit.Mvvm

If your models use [`ObservableObject`](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/observableobject) from [CommunityToolkit.Mvvm](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/), combine both attributes. Use `partial` properties with [`[ObservableProperty]`](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/generators/observableproperty) as normal:

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using WinRT;

[GeneratedBindableCustomProperty]
public partial class Product : ObservableObject
{
    [ObservableProperty]
    public partial string? Name { get; set; }

    [ObservableProperty]
    public partial double Price { get; set; }

    [ObservableProperty]
    public partial bool InStock { get; set; }
}
```

The properties must be [kept from trimming](#how-to-keep-the-properties) here too.

## Nested models

If a column binds to a nested property (e.g. `Binding="{Binding ShippingAddress.City}"`), both parts of the rule apply to the **nested type** as well. It needs the attribute:

```csharp
[GeneratedBindableCustomProperty]
public partial class Order : ObservableObject
{
    [ObservableProperty]
    public partial string? OrderNumber { get; set; }

    [ObservableProperty]
    public partial Address? ShippingAddress { get; set; }
}

[GeneratedBindableCustomProperty]  // Required because columns bind into Address properties
public partial class Address : ObservableObject
{
    [ObservableProperty]
    public partial string? City { get; set; }

    [ObservableProperty]
    public partial string? Country { get; set; }
}
```

And its properties must be kept. Keeping those of `Order` does not keep those of `Address`, so `Address` needs its own line next to the one for `Order`:

```csharp
[DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(Address))]
```

## Trimming without Native AOT

In an app that is trimmed but not published with Native AOT (`PublishTrimmed` without `PublishAot`), either part of the rule is enough. With neither, the trimmer removes the properties your own code does not read, and `TableView` cannot show, sort, filter or copy them.

A model can work without either because something else in the app keeps its properties. For example, the XAML compiler generates code that reads them when a page has a public `IList<Product>` property that it binds with `{x:Bind}`. Do not rely on this, as a change elsewhere in the app can undo it.

## Project configuration

Enable AOT and turn on all of the CsWinRT AOT warnings:

```xml
<PropertyGroup>
  <PublishAot>true</PublishAot>
  <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
  <CsWinRTAotWarningLevel>2</CsWinRTAotWarningLevel>
</PropertyGroup>

<!-- Trim only for Release builds -->
<PropertyGroup>
  <PublishTrimmed Condition="'$(Configuration)' != 'Debug'">true</PublishTrimmed>
</PropertyGroup>
```

These warnings do not tell you when a model class is missing the attribute or its properties are not kept. Publish the app and test sorting, filtering and copying in the published version.

## Notes and limitations

- Only WinUI (Windows App SDK) targets support Native AOT publishing. Uno Platform targets have their own AOT characteristics — consult the [Uno Platform documentation](https://platform.uno/docs/articles/uno-development/aot-compilation.html) for those targets.
- `AutoGenerateColumns="True"` uses reflection to discover properties, so no columns are created unless the properties are [kept from trimming](#how-to-keep-the-properties). Explicit columns (`AutoGenerateColumns="False"`) show their values without that, but still need it for the other features in the [table above](#the-rule).
- `SortMemberPath`, and a `SortDescription` or `GroupDescription` with a property name, also read the property through reflection. The attribute does not help there; the property must be kept.
- [`ChildrenPath`](xref:WinUI.TableView.TableView.ChildrenPath), [`HasChildrenPath`](xref:WinUI.TableView.TableView.HasChildrenPath) and [`IsExpandedPath`](xref:WinUI.TableView.TableView.IsExpandedPath) of a [tree](hierarchy.md) read their properties through reflection too. Keep the properties, or describe the tree with [`ChildrenSelector`](xref:WinUI.TableView.TableView.ChildrenSelector) and [`HasChildrenSelector`](xref:WinUI.TableView.TableView.HasChildrenSelector), which use none.
- [`TableViewComboBoxColumn.ItemsSource`](xref:WinUI.TableView.TableViewComboBoxColumn.ItemsSource) takes any collection. When WinUI cannot use a collection as it is, because CsWinRT generated no marshaling code for its type, one that is not a list (such as a `HashSet<T>` or `SortedSet<T>`) is copied each time a cell enters edit mode. Prefer `List<T>` or `ObservableCollection<T>`; see [Performance guidance](performance.md#collection-type).

## Related articles

- [Binding data](binding-data.md)
- [Defining columns](defining-columns.md)
- [Column types](column-types.md)
- [Grouping](grouping.md)
- [Performance guidance](performance.md)
- [.NET Native AOT deployment overview](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/)
- [C#/WinRT overview](https://learn.microsoft.com/en-us/windows/apps/develop/platform/csharp-winrt/)
- [CommunityToolkit.Mvvm](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/)
- [CsWinRT on GitHub](https://github.com/microsoft/CsWinRT)
