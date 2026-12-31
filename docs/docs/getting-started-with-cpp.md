# Getting Started with C++

> [!IMPORTANT]
> C++ support is experimental in v2.0: its API can change in a minor release, and it has had less testing than the .NET control. The .NET control is stable and not affected.

`WinUI.TableView` is written in C#, and the same NuGet package also carries a native build of it for C++/WinRT apps. A C++ app gets the control as a WinRT component, `WinUI.TableView.Native`, in one native library per platform (x64, x86 and ARM64). The library is compiled ahead of time, so the app does not need the .NET runtime.

The classes have the names this documentation uses (`TableView`, `TableViewTextColumn`, `TableViewCellSlot`, ...) in the namespace `WinUI.TableView.Native`. Most of the other pages apply as they are once the XAML namespace is changed; [what is different](#what-is-different-from-c) is listed below.

A complete app is in [`samples/CppSampleApp`](https://github.com/w-ahmad/WinUI.TableView/tree/main/samples/CppSampleApp).

### 1. Install the NuGet package

Add [WinUI.TableView](https://www.nuget.org/packages/WinUI.TableView) to a C++/WinRT WinUI project:

```xml
<ItemGroup>
  <PackageReference Include="WinUI.TableView" Version="..." />
</ItemGroup>
```

The package gives the project the component's metadata, copies `WinUI.TableView.Native.dll` for the platform being built beside the app, and merges the control's styles and strings into the app's resources. For an unpackaged app (`WindowsPackageType` set to `None`) it also adds the entries to the app manifest that let the app create the component's classes.

Include the component's header where the other WinUI headers are included, usually `pch.h`:

```cpp
#include <winrt/WinUI.TableView.Native.h>
```

The native part is built and tested with Windows App SDK 1.8.

### 2. Define a row class

A row is a WinRT class of your own. Mark it `[bindable]`, which lets `{Binding}` read its properties; that is how the table reads a row.

```idl
namespace MyApp
{
    [bindable]
    [default_interface]
    runtimeclass Person : Microsoft.UI.Xaml.Data.INotifyPropertyChanged
    {
        Person(String name, Int32 age);
        String Name;
        Int32 Age;
    }
}
```

### 3. Add `TableView` to your XAML

```xml
<Window
    x:Class="MyApp.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:local="using:MyApp"
    xmlns:tv="using:WinUI.TableView.Native">

    <tv:TableView ItemsSource="{x:Bind People}" SelectionMode="Extended">
        <tv:TableView.Columns>
            <tv:TableViewTextColumn Header="Name" Width="200" Binding="{Binding Name, Mode=TwoWay}" />
            <tv:TableViewNumberColumn Header="Age" Binding="{Binding Age, Mode=TwoWay}" />
            <tv:TableViewTemplateColumn Header="Badge">
                <tv:TableViewTemplateColumn.CellTemplate>
                    <DataTemplate x:DataType="local:Person">
                        <TextBlock Text="{x:Bind Name}" VerticalAlignment="Center" Margin="12,0" />
                    </DataTemplate>
                </tv:TableViewTemplateColumn.CellTemplate>
            </tv:TableViewTemplateColumn>
        </tv:TableView.Columns>
    </tv:TableView>
</Window>
```

Columns are always declared; they are not generated from the rows.

### 4. Give it rows

`ItemsSource` takes an `IObservableVector<IInspectable>`.

```idl
runtimeclass MainWindow : Microsoft.UI.Xaml.Window
{
    MainWindow();
    Windows.Foundation.Collections.IObservableVector<IInspectable> People{ get; };
}
```

```cpp
MainWindow::MainWindow()
{
    m_people = winrt::single_threaded_observable_vector<winrt::Windows::Foundation::IInspectable>();
    m_people.Append(winrt::make<Person>(L"Ada", 36));
}
```

The table follows the vector: appending, inserting, removing and replacing rows updates it.

## Sorting, filtering and grouping

Descriptions are added to the table's lists, as in C#. A description names a property path, or carries a function.

```cpp
namespace tv = winrt::WinUI::TableView::Native;

// By property path, read the way a cell reads it.
table.SortDescriptions().Append(tv::SortDescription{ L"Age", tv::SortDirection::Descending });
table.GroupDescriptions().Append(tv::GroupDescription{ L"Department", tv::SortDirection::Ascending });

// By a function of the row.
tv::FilterDescription adults;
adults.Predicate([](IInspectable const& item) { return item.as<MyApp::Person>().Age() >= 18; });
table.FilterDescriptions().Append(adults);
```

Everything the table hands back is a row of yours: `SelectedItem`, `SelectedItems`, `Items`, and the items in event arguments are the objects in your vector.

### A tree

A function that returns the children of a row turns the table into a [tree](hierarchy.md). The children are an `IObservableVector<IInspectable>`, like the rows themselves, and the table follows the vector of an expanded row as it changes.

```cpp
table.ChildrenSelector([](IInspectable const& item) { return item.as<MyApp::Person>().Reports(); });

// Optional: says whether a row has children without reading them, for children that are loaded in RowExpanding.
table.HasChildrenSelector([](IInspectable const& item) { return item.as<MyApp::Person>().HasReports(); });

table.RowExpanded([](IInspectable const&, tv::TableViewRowExpansionChangedEventArgs const& e)
{
    auto person = e.Item().as<MyApp::Person>();
});

table.ExpandItem(table.SelectedItem());
```

`ExpandItem`, `CollapseItem`, `ExpandAll`, `CollapseAll`, `ExpandToLevel`, `ExpandToItem`, `DefaultExpandedLevels`, `HierarchyColumn`, `HierarchyIndent` and `HierarchyExpanderStyle` are the same as in C#. Setting `ChildrenSelector` to `nullptr` shows a flat list again.

Below the first level the rows are not part of the items source, so an `IndexPredicate`, an `IndexValueProvider` and a value provider set with `SetValueProvider` do not apply to them: a child row fails an `IndexPredicate`, and its values are read through the binding. Use `Predicate` and `ValueProvider` to filter and sort a tree.

### Many rows

Reading a property path through a binding costs tens of microseconds per row and creates a wrapper for the row. With hundreds of thousands of rows, give the table a faster way to the values. Functions that take the row's **index in your vector** are the fastest, because nothing is wrapped:

```cpp
tv::SortDescription byAge;
byAge.Direction(tv::SortDirection::Descending);
byAge.IndexValueProvider([people](int32_t index) { return winrt::box_value(people.GetAt(index).as<MyApp::Person>().Age()); });

tv::FilterDescription minors;
minors.IndexPredicate([people](int32_t index) { return people.GetAt(index).as<MyApp::Person>().Age() < 18; });
```

`SetValueProvider` does the same for a property path everywhere it is read: sorting and grouping by that path, the filter flyout's list of values, and copying.

```cpp
table.SetValueProvider(L"Age", [people](int32_t index) { return winrt::box_value(people.GetAt(index).as<MyApp::Person>().Age()); });
```

The index only says which row is meant: the function is called with the row's index as it is at that moment, and should answer for that row. The table keeps following the vector without sorting or filtering again, so an inserted or removed row costs the same as with any other description. An answer that depends on the position itself, such as "every other row", is not asked again for the rows an insertion or removal moved; call `RefreshFilter`, `RefreshSorting` or `RefreshView` after such a change. A function is never called for a row that has left the vector.

Measured with the sample app in a Windows Sandbox virtual machine:

| Rows | Sort by `Age` through the binding | Sort by `Age` with an index value provider |
| --- | --- | --- |
| 100,000 | 1.6 to 2.0 s | 0.3 to 0.6 s |
| 1,000,000 | 33 s | 5.3 s |

The table keeps one small stand-in object per row and wraps a row itself only while it is shown or read, so loading a vector does not create a .NET object per row: one million rows loaded with about 510 MB of working set, rows included. Reading every row through a binding wraps every row once, which is where the time and the memory of the slower column go.

## What is different from C#

| In C# | In C++ |
| --- | --- |
| `ItemsSource` takes any collection | An `IObservableVector<IInspectable>` |
| `AutoGenerateColumns`, `AutoGeneratingColumn` | Not available: columns are generated from .NET properties, which C++ rows do not have |
| `ChildrenPath`, `HasChildrenPath`, `IsExpandedPath` | Not available: they are read from .NET properties, which C++ rows do not have. Use `ChildrenSelector` and `HasChildrenSelector`, and `ExpandItem`, `CollapseItem` and the `RowExpanded` and `RowCollapsed` events for the expanded state |
| `ChildrenSelector` returns any collection | It returns an `IObservableVector<IInspectable>` |
| `AllowLiveShaping` | Not available: it follows `INotifyPropertyChanged` on .NET rows. Call `RefreshSorting`, `RefreshFilter` or `RefreshView` after changing rows |
| `FilterHandler`, `IColumnFilterHandler` | Not available: an interface written in C# cannot be implemented in C++. Use `FilterDescriptions` |
| `CollectionView` | Not available: it lists the component's stand-ins for the rows, not the app's rows. Use `Items` |
| Deriving from a column class, `GenerateElement` and the other overridable members | Not available: WinRT classes written in C# are sealed. Use `TableViewTemplateColumn` for custom cells |
| `TableViewColumn` as the type of a column | The interface `ITableViewColumn`, which every column class implements |
| `TableViewCell`, `TableViewRow`, `TableViewColumnHeader` in event arguments and return values | The WinUI class they derive from, `ContentControl` |
| `VerticalOffset`, `HorizontalOffset`, `CellsHorizontalOffset`, `RowHeaderActualWidth`, `RowNumberColumnWidth` are dependency properties | Plain read-only properties; they cannot be the source of a binding |
| `SortDescription`, `GroupDescription` and `FilterDescription` take their functions in the constructor | `ValueProvider`, `IndexValueProvider`, `Comparer`, `Predicate` and `IndexPredicate` are properties. A function set after the description was added is used the next time the table sorts, filters or groups, so call `RefreshSorting`, `RefreshFilter` or `RefreshView` after changing one. `PropertyName` and `Comparer` cannot change once the description has been added to a table; setting them then fails. A description can be moved to another table or used in several. A description the table added itself, for a column the user sorted or filtered, cannot be given a function |
| `TableViewConditionalCellStyle.Predicate` takes a `TableViewConditionalCellStyleContext` | It takes the column and the row |
| `SelectionChanged` lists a selected row that left the source in `RemovedItems` | The same while at most 1,024 rows are selected: the table holds those rows to name them. With a larger selection a row that leaves the vector is not listed |
| `IsReadOnlyChanged`, `CurrentCellChanged` carry the old and new value | They carry no arguments; read the property |
| `ScrollRowIntoView` and `ScrollCellIntoView` return a `Task` | They return an `IAsyncOperation`; `co_await` it |
| Default arguments, as in `GetAllContent(true)` | Every argument is passed: `GetAllContent(true, L'\t')` |

A conditional style is read when a cell is created, in C++ as in C#, so add it before the rows are shown or before the column is added.

## Building it yourself

The native part is the project in `native/`, a C# WinRT component around the control, published with Native AOT. From a clone of the repository:

```powershell
.\tools\run-cpp-sample.ps1
```

builds it for x64, builds the C++ sample against it and opens the sample. With `-SelfTest` the sample drives the table from C++ instead and reports each check. See `tools/README.md` for the other scripts.
