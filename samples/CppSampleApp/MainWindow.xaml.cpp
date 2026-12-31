#include "pch.h"
#include "MainWindow.xaml.h"
#if __has_include("MainWindow.g.cpp")
#include "MainWindow.g.cpp"
#endif
#include "Person.h"
#include <shellapi.h>
#include <cmath>

using namespace winrt;
using namespace Microsoft::UI::Xaml;
using namespace Microsoft::UI::Xaml::Controls;
using Windows::Foundation::IInspectable;
namespace tv = winrt::WinUI::TableView::Native;

namespace
{
    winrt::CppSampleApp::Person AsPerson(IInspectable const& item)
    {
        return item ? item.try_as<winrt::CppSampleApp::Person>() : nullptr;
    }

    std::wstring NameOf(IInspectable const& item)
    {
        auto person = AsPerson(item);
        return person ? std::wstring{ person.Name() } : L"(group)";
    }

    std::wstring HeaderOf(tv::ITableViewColumn const& column)
    {
        return column ? std::wstring{ unbox_value_or<hstring>(column.Header(), L"") } : L"(none)";
    }

    std::wstring ToText(IInspectable const& value)
    {
        using Windows::Foundation::PropertyType;

        if (auto property = value.try_as<Windows::Foundation::IPropertyValue>())
        {
            switch (property.Type())
            {
            case PropertyType::String: return std::wstring{ property.GetString() };
            case PropertyType::Int32: return std::to_wstring(property.GetInt32());
            case PropertyType::Double: return std::to_wstring(property.GetDouble());
            case PropertyType::Boolean: return property.GetBoolean() ? L"true" : L"false";
            default: break;
            }
        }

        if (auto text = value.try_as<Windows::Foundation::IStringable>())
        {
            return std::wstring{ text.ToString() };
        }

        return value ? L"(object)" : L"(null)";
    }

    std::wstring Lower(std::wstring_view text)
    {
        std::wstring result{ text };

        for (auto& character : result)
        {
            character = static_cast<wchar_t>(towlower(character));
        }

        return result;
    }

    template <typename F>
    std::wstring Timed(F&& action)
    {
        auto start = std::chrono::steady_clock::now();
        action();
        auto elapsed = std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - start).count();
        return std::to_wstring(static_cast<int64_t>(elapsed)) + L" ms";
    }
}

namespace winrt::CppSampleApp::implementation
{
    CppSampleApp::Person MakePerson(int index)
    {
        static constexpr std::wstring_view departments[]{ L"Design", L"Engineering", L"Finance", L"Sales" };

        wchar_t name[16];
        swprintf_s(name, L"P%07d", index);

        auto person = make<Person>(name, (index * 37) % 90, hstring{ departments[index % 4] }, index % 3 != 0);
        person.IsRemote(index % 4 == 1);
        person.Salary(30000.0 + (index * 7919) % 90000);
        person.Joined(winrt::clock::now() - std::chrono::hours{ 24 * ((index * 131) % 3650) });
        person.ShiftStart(std::chrono::hours{ 6 + (index % 4) * 2 });

        if (index % 5 == 0)
        {
            person.Notes(L"Prefers morning meetings. Double-tap this cell to edit the note.");
        }

        return person;
    }

    bool HasArgument(std::wstring_view name)
    {
        return ArgumentValue(name, -1) != -1;
    }

    // "--name" gives 0, "--name 12" gives 12, and a missing argument gives the fallback.
    int ArgumentValue(std::wstring_view name, int fallback)
    {
        int count = 0;
        auto arguments = CommandLineToArgvW(GetCommandLineW(), &count);
        int value = fallback;

        for (int index = 1; arguments && index < count; index++)
        {
            if (name == arguments[index])
            {
                value = index + 1 < count ? _wtoi(arguments[index + 1]) : 0;
            }
        }

        LocalFree(arguments);
        return value;
    }

    MainWindow::MainWindow()
    {
        m_people = single_threaded_observable_vector<IInspectable>();
        m_events = single_threaded_observable_vector<IInspectable>();
        m_rows = ArgumentValue(L"--rows", 1000);
        m_interactive = !HasArgument(L"--bench") && !HasArgument(L"--self-test");

        for (int index = 0; index < m_rows; index++)
        {
            m_people.Append(MakePerson(index));
        }
    }

    void MainWindow::InitializeComponent()
    {
        MainWindowT::InitializeComponent();

        auto table = Table();

        DepartmentColumn().ItemsSource(single_threaded_vector<IInspectable>(
            { box_value(L"Design"), box_value(L"Engineering"), box_value(L"Finance"), box_value(L"Sales") }));

        // The self-test and the bench start from the table as the XAML declares it.
        if (!m_interactive) return;

        EventLog().ItemsSource(m_events);

        // A conditional style is read when a cell is created, so it is added before the rows are shown.
        Style minorStyle{ xaml_typename<ContentControl>() };
        minorStyle.Setters().Append(Setter{ Control::BackgroundProperty(), Media::SolidColorBrush{ Microsoft::UI::ColorHelper::FromArgb(70, 255, 140, 0) } });

        tv::TableViewConditionalCellStyle minors;
        minors.Style(minorStyle);
        minors.Predicate([this](tv::ITableViewColumn const& column, IInspectable const& item)
        {
            auto person = AsPerson(item);
            return m_highlightMinors && person && person.Age() < 18 && HeaderOf(column) == L"Age";
        });
        table.ConditionalCellStyles().Append(minors);

        m_rowMenu = MenuFlyout{};
        m_cellMenu = MenuFlyout{};

        MenuFlyoutItem removeRow;
        removeRow.Text(L"Remove this row");
        removeRow.Click([this](IInspectable const&, RoutedEventArgs const&)
        {
            uint32_t index = 0;

            if (m_contextItem && m_people.IndexOf(m_contextItem, index))
            {
                m_people.RemoveAt(index);
                UpdateStatus();
            }
        });

        MenuFlyoutItem logRow;
        logRow.Text(L"Log this row");
        logRow.Click([this](IInspectable const&, RoutedEventArgs const&) { Log(L"Context row: " + NameOf(m_contextItem)); });

        m_rowMenu.Items().Append(removeRow);
        m_rowMenu.Items().Append(logRow);

        MenuFlyoutItem logCell;
        logCell.Text(L"Log this cell's value");
        logCell.Click([this](IInspectable const&, RoutedEventArgs const&)
        {
            auto columns = Table().Columns();

            if (m_contextItem && m_contextColumn >= 0 && static_cast<uint32_t>(m_contextColumn) < columns.Size())
            {
                auto column = columns.GetAt(m_contextColumn);
                Log(L"Context cell: " + HeaderOf(column) + L" = " + ToText(column.GetCellContent(m_contextItem)));
            }
        });

        m_cellMenu.Items().Append(logCell);

        BuildOptions();
        HookEvents();
        UpdateStatus();
    }

    void MainWindow::OnLoaded(IInspectable const&, RoutedEventArgs const&)
    {
        if (HasArgument(L"--bench"))
        {
            RunBench();
        }
        else if (HasArgument(L"--self-test"))
        {
            RunSelfTest();
        }
        else
        {
            UpdateStatus();
        }
    }

    void MainWindow::OnCommand(IInspectable const& sender, RoutedEventArgs const&)
    {
        auto command = unbox_value_or<hstring>(sender.as<FrameworkElement>().Tag(), L"");

        try
        {
            RunCommand(command);
        }
        catch (hresult_error const& error)
        {
            Log(std::wstring{ command } + L" failed: " + std::wstring{ error.message() });
        }

        UpdateStatus();
    }

    void MainWindow::RunCommand(std::wstring_view command)
    {
        auto table = Table();
        auto sorts = table.SortDescriptions();
        auto filters = table.FilterDescriptions();
        auto groups = table.GroupDescriptions();

        // Rows. The table follows the observable vector; nothing else has to be told.
        if (command == L"add-row")
        {
            m_people.InsertAt(0, MakePerson(m_rows + m_added++));
        }
        else if (command == L"remove-selected")
        {
            std::vector<IInspectable> selected;

            for (auto const& item : table.SelectedItems())
            {
                selected.push_back(item);
            }

            for (auto const& item : selected)
            {
                uint32_t index = 0;

                if (m_people.IndexOf(item, index))
                {
                    m_people.RemoveAt(index);
                }
            }
        }
        else if (command == L"change-selected")
        {
            // The rows raise PropertyChanged, which is what updates the cells.
            for (auto const& item : table.SelectedItems())
            {
                if (auto person = AsPerson(item))
                {
                    person.Age((person.Age() + 1) % 90);
                    person.IsActive(!person.IsActive());
                    person.Notes(L"Changed from code.");
                }
            }
        }
        else if (command.substr(0, 5) == L"load-")
        {
            LoadRows(_wtoi(command.substr(5).data()));
        }
        else if (command == L"scroll-last")
        {
            ScrollTo(static_cast<int32_t>(table.Items().Size()) - 1, -1);
        }
        else if (command == L"scroll-first")
        {
            ScrollTo(0, -1);
        }
        else if (command == L"scroll-cell")
        {
            ScrollTo(49, static_cast<int32_t>(table.Columns().Size()) - 1);
        }

        // Sorting.
        else if (command == L"sort-age")
        {
            sorts.Clear();
            sorts.Append(tv::SortDescription{ L"Age", tv::SortDirection::Descending });
        }
        else if (command == L"sort-department-age")
        {
            sorts.Clear();
            sorts.Append(tv::SortDescription{ L"Department", tv::SortDirection::Ascending });
            sorts.Append(tv::SortDescription{ L"Age", tv::SortDirection::Descending });
        }
        else if (command == L"sort-age-index")
        {
            // Reads the value by the row's index in the vector, without wrapping the row: the fastest way.
            tv::SortDescription byAge;
            byAge.Direction(tv::SortDirection::Descending);
            byAge.IndexValueProvider([this](int32_t index) { return box_value(m_people.GetAt(index).as<CppSampleApp::Person>().Age()); });
            sorts.Clear();
            Log(L"Sort with an index value provider: " + Timed([&] { sorts.Append(byAge); }));
        }
        else if (command == L"sort-name-comparer")
        {
            tv::SortDescription byName{ L"Name", tv::SortDirection::Ascending };
            byName.Comparer([](IInspectable const& first, IInspectable const& second)
            {
                auto left = unbox_value_or<hstring>(first, L"");
                auto right = unbox_value_or<hstring>(second, L"");
                return left < right ? 1 : left > right ? -1 : 0;
            });
            sorts.Clear();
            sorts.Append(byName);
        }
        else if (command == L"refresh-sorting")
        {
            table.RefreshSorting();
        }
        else if (command == L"clear-sorting")
        {
            table.ClearAllSorting();
        }

        // Filtering.
        else if (command == L"filter-adults")
        {
            tv::FilterDescription adults;
            adults.Predicate([](IInspectable const& item) { return item.as<CppSampleApp::Person>().Age() >= 18; });
            Log(L"Filter with a row predicate: " + Timed([&] { filters.Append(adults); }));
        }
        else if (command == L"filter-active")
        {
            tv::FilterDescription active;
            active.IndexPredicate([this](int32_t index) { return m_people.GetAt(index).as<CppSampleApp::Person>().IsActive(); });
            Log(L"Filter with an index predicate: " + Timed([&] { filters.Append(active); }));
        }
        else if (command == L"refresh-filter")
        {
            table.RefreshFilter();
        }
        else if (command == L"clear-filters")
        {
            table.ClearAllFilters();
            filters.Clear();
            SearchBox().Text(L"");
        }

        // Grouping.
        else if (command == L"group-department")
        {
            groups.Clear();
            groups.Append(tv::GroupDescription{ L"Department", tv::SortDirection::Ascending });
        }
        else if (command == L"group-department-active")
        {
            groups.Clear();
            groups.Append(tv::GroupDescription{ L"Department", tv::SortDirection::Ascending });
            groups.Append(tv::GroupDescription{ L"IsActive", tv::SortDirection::Descending });
        }
        else if (command == L"group-decade")
        {
            tv::GroupDescription byDecade;
            byDecade.ValueProvider([](IInspectable const& item)
            {
                auto decade = item.as<CppSampleApp::Person>().Age() / 10 * 10;
                return box_value(hstring{ std::to_wstring(decade) + L" to " + std::to_wstring(decade + 9) });
            });
            groups.Clear();
            groups.Append(byDecade);
        }
        else if (command == L"ungroup")
        {
            table.UngroupAll();
        }

        // A tree. The table asks for the children of a row with a function, and follows their vector while the row is expanded.
        else if (command == L"tree-on")
        {
            // The first rows get a team, two levels deep.
            for (uint32_t index = 0; index < m_people.Size() && index < 20; index++)
            {
                auto reports = m_people.GetAt(index).as<CppSampleApp::Person>().Reports();

                for (int report = 0; reports.Size() < 3; report++)
                {
                    auto person = MakePerson(m_rows + m_added++);
                    person.Reports().Append(MakePerson(m_rows + m_added++));
                    person.Reports().Append(MakePerson(m_rows + m_added++));
                    reports.Append(person);
                }
            }

            table.ChildrenSelector([](IInspectable const& item) { return item.as<CppSampleApp::Person>().Reports(); });
        }
        else if (command == L"tree-add-report")
        {
            for (auto const& item : table.SelectedItems())
            {
                item.as<CppSampleApp::Person>().Reports().Append(MakePerson(m_rows + m_added++));
            }
        }
        else if (command == L"tree-expand-selected")
        {
            std::vector<IInspectable> selected;

            for (auto const& item : table.SelectedItems())
            {
                selected.push_back(item);
            }

            for (auto const& item : selected)
            {
                table.ExpandItem(item);
            }
        }
        else if (command == L"tree-expand-level")
        {
            table.ExpandToLevel(1);
        }
        else if (command == L"tree-collapse-all")
        {
            table.CollapseAll();
        }
        else if (command == L"tree-off")
        {
            table.ChildrenSelector(nullptr);
        }

        // Selection and content.
        else if (command == L"select-all")
        {
            table.SelectAll();
        }
        else if (command == L"deselect-all")
        {
            table.DeselectAll();
        }
        else if (command == L"select-rows")
        {
            table.SelectRange(Data::ItemIndexRange{ 2, 4 });
        }
        else if (command == L"select-cells")
        {
            table.SelectCellRange(tv::TableViewCellSlotRange{ 1, 1, 3, 3 });
        }
        else if (command == L"current-cell")
        {
            table.CurrentCellSlot(tv::TableViewCellSlot{ 1, 1 });
        }
        else if (command == L"log-selected")
        {
            std::wstring content{ table.GetSelectedContent(true, L'\t') };
            Log(L"Selected content, " + std::to_wstring(content.size()) + L" characters: " + content.substr(0, 300));
        }
        else if (command == L"time-copy-all")
        {
            size_t size = 0;
            auto time = Timed([&] { size = table.GetAllContent(true, L'\t').size(); });
            Log(L"All content: " + std::to_wstring(size) + L" characters in " + time);
        }

        // Columns.
        else if (command == L"add-column")
        {
            Data::Binding binding;
            binding.Path(PropertyPath{ L"Department" });

            tv::TableViewTextColumn column;
            column.Header(box_value(hstring{ L"Extra " + std::to_wstring(m_addedColumns.size() + 1) }));
            column.Binding(binding);
            column.Width(GridLengthHelper::FromPixels(120));
            column.IsReadOnly(true);

            table.Columns().Append(column);
            m_addedColumns.push_back(column);
        }
        else if (command == L"remove-column")
        {
            uint32_t index = 0;

            if (!m_addedColumns.empty() && table.Columns().IndexOf(m_addedColumns.back(), index))
            {
                table.Columns().RemoveAt(index);
                m_addedColumns.pop_back();
            }
        }
        else if (command == L"toggle-email")
        {
            auto column = EmailColumn();
            column.Visibility(column.Visibility() == Visibility::Visible ? Visibility::Collapsed : Visibility::Visible);
        }
        else if (command == L"toggle-name-readonly")
        {
            auto column = NameColumn();
            column.IsReadOnly(!column.IsReadOnly());
            Log(column.IsReadOnly() ? L"Name is read-only" : L"Name is editable");
        }
        else if (command == L"move-salary")
        {
            // Columns without an order count as 0, so anything lower comes first.
            SalaryColumn().Order(Windows::Foundation::IReference<int32_t>{ -1 });
        }
        else if (command == L"refresh-view")
        {
            table.RefreshView();
        }
    }

    void MainWindow::LoadRows(int count)
    {
        auto people = single_threaded_observable_vector<IInspectable>();
        auto created = Timed([&]
        {
            for (int index = 0; index < count; index++)
            {
                people.Append(MakePerson(index));
            }
        });

        m_people = people;
        m_rows = count;
        m_added = 0;

        Log(std::to_wstring(count) + L" rows: created in " + created + L", loaded in " + Timed([&] { Table().ItemsSource(people); }));
    }

    winrt::fire_and_forget MainWindow::ScrollTo(int32_t row, int32_t column)
    {
        auto lifetime = get_strong();
        auto table = Table();

        if (row < 0) co_return;

        if (column < 0)
        {
            co_await table.ScrollRowIntoView(row);
        }
        else
        {
            co_await table.ScrollCellIntoView(tv::TableViewCellSlot{ row, column });
        }
    }

    void MainWindow::OnSearchChanged(IInspectable const&, TextChangedEventArgs const&)
    {
        auto filters = Table().FilterDescriptions();
        uint32_t index = 0;
        bool present = m_searchFilter && filters.IndexOf(m_searchFilter, index);

        *m_searchText = Lower(SearchBox().Text());

        if (m_searchText->empty())
        {
            if (present) filters.RemoveAt(index);
        }
        else if (present)
        {
            Table().RefreshFilter();
        }
        else
        {
            if (!m_searchFilter)
            {
                m_searchFilter = tv::FilterDescription{};
                m_searchFilter.Predicate([text = m_searchText](IInspectable const& item)
                {
                    return Lower(item.as<CppSampleApp::Person>().Name()).find(*text) != std::wstring::npos;
                });
            }

            filters.Append(m_searchFilter);
        }

        UpdateStatus();
    }

    void MainWindow::OnSelectionChanged(IInspectable const&, SelectionChangedEventArgs const& e)
    {
        if (!m_interactive) return;

        Log(L"SelectionChanged: +" + std::to_wstring(e.AddedItems().Size()) + L" -" + std::to_wstring(e.RemovedItems().Size()));
        UpdateStatus();
    }

    void MainWindow::HookEvents()
    {
        auto table = Table();

        table.CellSelectionChanged([this](IInspectable const&, tv::TableViewCellSelectionChangedEventArgs const& e)
        {
            Log(L"CellSelectionChanged: +" + std::to_wstring(e.AddedCells().Size()) + L" -" + std::to_wstring(e.RemovedCells().Size()));
            UpdateStatus();
        });
        table.CurrentCellChanged([this](tv::TableView const&, IInspectable const&) { UpdateStatus(); });
        table.IsReadOnlyChanged([this](tv::TableView const& sender, IInspectable const&)
        {
            Log(sender.IsReadOnly() ? L"IsReadOnlyChanged: read-only" : L"IsReadOnlyChanged: editable");
        });

        table.BeginningEdit([this](IInspectable const&, tv::TableViewBeginningEditEventArgs const& e)
        {
            bool cancel = m_cancelAgeEdits && HeaderOf(e.Column()) == L"Age";
            e.Cancel(cancel);
            Log(L"BeginningEdit: " + HeaderOf(e.Column()) + L" of " + NameOf(e.DataItem()) + (cancel ? L", cancelled" : L""));
        });
        table.PreparingCellForEdit([this](IInspectable const&, tv::TableViewPreparingCellForEditEventArgs const& e)
        {
            Log(L"PreparingCellForEdit: " + HeaderOf(e.Column()) + L", element " + std::wstring{ get_class_name(e.EditingElement()) });
        });
        table.CellEditEnding([this](IInspectable const&, tv::TableViewCellEditEndingEventArgs const& e)
        {
            Log(L"CellEditEnding: " + HeaderOf(e.Column()) + (e.EditAction() == tv::TableViewEditAction::Commit ? L", commit" : L", cancel"));
        });
        table.CellEditEnded([this](IInspectable const&, tv::TableViewCellEditEndedEventArgs const& e)
        {
            Log(L"CellEditEnded: " + HeaderOf(e.Column()) + L" of " + NameOf(e.DataItem()) + (e.EditAction() == tv::TableViewEditAction::Commit ? L", commit" : L", cancel"));
        });

        table.Sorting([this](IInspectable const&, tv::TableViewSortingEventArgs const& e) { Log(L"Sorting: " + HeaderOf(e.Column())); });
        table.ClearSorting([this](IInspectable const&, tv::TableViewClearSortingEventArgs const& e) { Log(L"ClearSorting: " + HeaderOf(e.Column())); });
        table.Grouping([this](IInspectable const&, tv::TableViewGroupingEventArgs const& e) { Log(L"Grouping: " + HeaderOf(e.Column())); });
        table.ColumnReordering([this](IInspectable const&, tv::TableViewColumnReorderingEventArgs const& e)
        {
            Log(L"ColumnReordering: " + HeaderOf(e.Column()) + L" to " + std::to_wstring(e.DropIndex()));
        });
        table.ColumnReordered([this](IInspectable const&, tv::TableViewColumnReorderedEventArgs const& e)
        {
            Log(L"ColumnReordered: " + HeaderOf(e.Column()) + L" at " + std::to_wstring(e.Index()));
        });

        table.CopyToClipboard([this](IInspectable const&, tv::TableViewCopyToClipboardEventArgs const& e)
        {
            Log(e.IncludeHeaders() ? L"CopyToClipboard, with headers" : L"CopyToClipboard");
        });
        table.PasteFromClipboard([this](IInspectable const&, tv::TableViewPasteFromClipboardEventArgs const&) { Log(L"PasteFromClipboard"); });
        table.ExportAllContent([this](IInspectable const&, tv::TableViewExportContentEventArgs const&) { Log(L"ExportAllContent"); });
        table.ExportSelectedContent([this](IInspectable const&, tv::TableViewExportContentEventArgs const&) { Log(L"ExportSelectedContent"); });

        table.RowExpanded([this](IInspectable const&, tv::TableViewRowExpansionChangedEventArgs const& e)
        {
            Log(L"RowExpanded: " + NameOf(e.Item()) + L", level " + std::to_wstring(e.Level()));
            UpdateStatus();
        });
        table.RowCollapsed([this](IInspectable const&, tv::TableViewRowExpansionChangedEventArgs const& e)
        {
            Log(L"RowCollapsed: " + NameOf(e.Item()) + L", level " + std::to_wstring(e.Level()));
            UpdateStatus();
        });

        table.RowDoubleTapped([this](IInspectable const&, tv::TableViewRowDoubleTappedEventArgs const& e)
        {
            Log(L"RowDoubleTapped: " + std::to_wstring(e.Index()) + L", " + NameOf(e.Item()));
        });
        table.CellDoubleTapped([this](IInspectable const&, tv::TableViewCellDoubleTappedEventArgs const& e)
        {
            Log(L"CellDoubleTapped: row " + std::to_wstring(e.Slot().Row) + L", column " + std::to_wstring(e.Slot().Column));
        });
        table.RowContextFlyoutOpening([this](IInspectable const&, tv::TableViewRowContextFlyoutEventArgs const& e)
        {
            m_contextItem = e.Item();
            Log(L"RowContextFlyoutOpening: " + NameOf(e.Item()));
        });
        table.CellContextFlyoutOpening([this](IInspectable const&, tv::TableViewCellContextFlyoutEventArgs const& e)
        {
            m_contextItem = e.Item();
            m_contextColumn = e.Slot().Column;
            Log(L"CellContextFlyoutOpening: row " + std::to_wstring(e.Slot().Row) + L", column " + std::to_wstring(e.Slot().Column));
        });
    }

    void MainWindow::AddHeading(std::wstring_view text)
    {
        TextBlock heading;
        heading.Text(text);
        heading.FontWeight(Microsoft::UI::Text::FontWeights::SemiBold());
        heading.Margin(ThicknessHelper::FromLengths(0, 12, 0, 0));
        OptionsPanel().Children().Append(heading);
    }

    template <typename Get, typename Set>
    void MainWindow::AddToggle(std::wstring_view label, Get get, Set set)
    {
        CheckBox box;
        box.Content(box_value(hstring{ label }));
        box.IsChecked(get());
        box.MinHeight(28);

        auto apply = [this, set](IInspectable const& sender, RoutedEventArgs const&)
        {
            set(sender.as<CheckBox>().IsChecked().Value());
            UpdateStatus();
        };

        box.Checked(apply);
        box.Unchecked(apply);
        OptionsPanel().Children().Append(box);
    }

    template <typename Get, typename Set>
    void MainWindow::AddChoice(std::wstring_view label, std::initializer_list<std::wstring_view> names, Get get, Set set)
    {
        ComboBox combo;
        combo.Header(box_value(hstring{ label }));
        combo.HorizontalAlignment(HorizontalAlignment::Stretch);

        for (auto name : names)
        {
            combo.Items().Append(box_value(hstring{ name }));
        }

        combo.SelectedIndex(get());
        combo.SelectionChanged([this, set](IInspectable const& sender, SelectionChangedEventArgs const&)
        {
            set(sender.as<ComboBox>().SelectedIndex());
            UpdateStatus();
        });
        OptionsPanel().Children().Append(combo);
    }

    template <typename Get, typename Set>
    void MainWindow::AddNumber(std::wstring_view label, double minimum, double maximum, Get get, Set set)
    {
        NumberBox box;
        box.Header(box_value(hstring{ label }));
        box.Minimum(minimum);
        box.Maximum(maximum);
        box.Value(get());
        box.PlaceholderText(L"Auto");
        box.SpinButtonPlacementMode(NumberBoxSpinButtonPlacementMode::Inline);
        box.HorizontalAlignment(HorizontalAlignment::Stretch);
        box.ValueChanged([set](NumberBox const&, NumberBoxValueChangedEventArgs const& e)
        {
            if (!std::isnan(e.NewValue())) set(e.NewValue());
        });
        OptionsPanel().Children().Append(box);
    }

// One control per table property, labelled with the property's name.
#define TABLE_TOGGLE(name) AddToggle(L#name, [table] { return table.name(); }, [table](bool value) { table.name(value); })
#define TABLE_CHOICE(name, type, ...) AddChoice(L#name, { __VA_ARGS__ }, [table] { return static_cast<int32_t>(table.name()); }, [table](int32_t value) { table.name(static_cast<type>(value)); })
#define TABLE_NUMBER(name, type, minimum, maximum) AddNumber(L#name, minimum, maximum, [table] { return static_cast<double>(table.name()); }, [table](double value) { table.name(static_cast<type>(value)); })

    void MainWindow::BuildOptions()
    {
        auto table = Table();

        AddHeading(L"Selection");
        TABLE_CHOICE(SelectionMode, ListViewSelectionMode, L"None", L"Single", L"Multiple", L"Extended");
        TABLE_CHOICE(SelectionUnit, tv::TableViewSelectionUnit, L"CellOrRow", L"CellWithRow", L"Cell", L"Row");
        TABLE_TOGGLE(ShowDragRectangle);
        TABLE_TOGGLE(ForceRowOrCellSelectionOnContextRequested);

        AddHeading(L"Editing and clipboard");
        TABLE_TOGGLE(IsReadOnly);
        TABLE_TOGGLE(CanCopy);
        TABLE_TOGGLE(CanPaste);
        AddToggle(L"Cancel edits of Age (BeginningEdit)", [this] { return m_cancelAgeEdits; }, [this](bool value) { m_cancelAgeEdits = value; });

        AddHeading(L"Columns");
        TABLE_TOGGLE(CanResizeColumns);
        TABLE_TOGGLE(CanReorderColumns);
        TABLE_TOGGLE(CanSortColumns);
        TABLE_TOGGLE(CanFilterColumns);
        TABLE_TOGGLE(CanGroupColumns);
        TABLE_TOGGLE(ShowSortableColumnIcon);
        TABLE_TOGGLE(ShowFilterItemsCount);
        TABLE_TOGGLE(UseRightClickForColumnFilter);
        TABLE_CHOICE(ColumnResizeMode, tv::TableViewColumnResizeMode, L"Preview", L"Live");
        TABLE_CHOICE(ColumnAutoWidthMode, tv::TableViewColumnAutoWidthMode, L"Both", L"Cells", L"Header");
        TABLE_NUMBER(FrozenColumnCount, int32_t, 0, 6);

        AddHeading(L"Headers and rows");
        TABLE_CHOICE(HeadersVisibility, tv::TableViewHeadersVisibility, L"All", L"Columns", L"Rows", L"None");
        TABLE_CHOICE(CornerButtonMode, tv::TableViewCornerButtonMode, L"None", L"SelectAll", L"Options");
        TABLE_TOGGLE(ShowExportOptions);
        TABLE_TOGGLE(ShowRowNumbers);
        TABLE_NUMBER(RowHeight, double, 20, 120);
        TABLE_NUMBER(HeaderRowHeight, double, 20, 120);
        AddToggle(L"AlternateRowBackground",
            [table] { return table.AlternateRowBackground() != nullptr; },
            [table](bool value)
            {
                table.AlternateRowBackground(value ? Media::SolidColorBrush{ Microsoft::UI::ColorHelper::FromArgb(24, 128, 128, 128) } : nullptr);
            });

        AddHeading(L"Grid lines");
        TABLE_CHOICE(GridLinesVisibility, tv::TableViewGridLinesVisibility, L"All", L"Horizontal", L"None", L"Vertical");
        TABLE_CHOICE(HeaderGridLinesVisibility, tv::TableViewGridLinesVisibility, L"All", L"Horizontal", L"None", L"Vertical");

        AddHeading(L"Grouping");
        TABLE_CHOICE(DefaultGroupState, tv::TableViewGroupState, L"Expanded", L"Collapsed");
        TABLE_TOGGLE(AreStickyGroupHeadersEnabled);
        TABLE_TOGGLE(ShowGroupExpandCollapseButton);

        AddHeading(L"Row details");
        TABLE_CHOICE(RowDetailsVisibilityMode, tv::TableViewRowDetailsVisibilityMode, L"Collapsed", L"Visible", L"VisibleWhenSelected", L"VisibleWhenExpanded");
        TABLE_TOGGLE(AreRowDetailsFrozen);

        AddHeading(L"This sample");
        AddToggle(L"Row and cell context menus",
            [table] { return table.RowContextFlyout() != nullptr; },
            [this, table](bool value)
            {
                table.RowContextFlyout(value ? m_rowMenu : nullptr);
                table.CellContextFlyout(value ? m_cellMenu : nullptr);
            });
        AddToggle(L"Highlight ages under 18 in cells created from now on",
            [this] { return m_highlightMinors; },
            [this](bool value) { m_highlightMinors = value; });
        AddToggle(L"Log events", [this] { return m_logEvents; }, [this](bool value) { m_logEvents = value; });
    }

#undef TABLE_TOGGLE
#undef TABLE_CHOICE
#undef TABLE_NUMBER

    void MainWindow::Log(std::wstring const& line)
    {
        if (!m_interactive || !m_logEvents) return;

        m_events.InsertAt(0, box_value(hstring{ line }));

        while (m_events.Size() > 200)
        {
            m_events.RemoveAtEnd();
        }
    }

    void MainWindow::UpdateStatus()
    {
        if (!m_interactive) return;

        auto table = Table();
        auto text = std::to_wstring(table.Items().Size()) + L" of " + std::to_wstring(m_people.Size()) + L" rows shown"
            + L"   |   " + std::to_wstring(table.SelectedItems().Size()) + L" rows selected";

        if (auto slot = table.CurrentCellSlot())
        {
            text += L"   |   current cell: row " + std::to_wstring(slot.Value().Row) + L", column " + std::to_wstring(slot.Value().Column);
        }

        if (table.IsSorted()) text += L"   |   sorted";
        if (table.IsFiltered()) text += L"   |   filtered";
        if (table.IsGrouped()) text += L"   |   grouped";

        Status().Text(text);
    }
}
