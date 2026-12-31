#include "pch.h"
#include "MainWindow.xaml.h"
#include "Person.h"
#include <algorithm>
#include <chrono>
#include <fstream>
#include <psapi.h>

using namespace winrt;
using namespace Microsoft::UI::Xaml;
using namespace Microsoft::UI::Xaml::Controls;
using namespace std::chrono_literals;
using Windows::Foundation::IInspectable;
namespace tv = winrt::WinUI::TableView::Native;

namespace
{
    struct Report
    {
        std::wstring text;
        int passed{ 0 };
        int failed{ 0 };

        void Check(bool ok, std::wstring_view name, std::wstring const& detail = {})
        {
            (ok ? passed : failed)++;
            text += (ok ? L"PASS " : L"FAIL ") + std::wstring{ name } + (detail.empty() ? L"" : L" [" + detail + L"]") + L"\n";
            Save();
        }

        void Note(std::wstring const& line)
        {
            text += line + L"\n";
            Save();
        }

        void Save() const
        {
            wchar_t path[MAX_PATH];
            GetModuleFileNameW(nullptr, path, MAX_PATH);
            std::wstring file{ path };
            std::wofstream out{ file.substr(0, file.find_last_of(L'\\')) + L"\\self-test.txt", std::ios::trunc };
            out << text;
        }
    };

    CppSampleApp::Person AsPerson(IInspectable const& item)
    {
        return item ? item.try_as<CppSampleApp::Person>() : nullptr;
    }

    std::wstring NameOf(IInspectable const& item)
    {
        auto person = AsPerson(item);
        return person ? std::wstring{ person.Name() } : L"<not a person>";
    }

    template <typename T>
    T FindDescendant(DependencyObject const& root)
    {
        for (int32_t index = 0, count = Media::VisualTreeHelper::GetChildrenCount(root); index < count; index++)
        {
            auto child = Media::VisualTreeHelper::GetChild(root, index);

            if (auto match = child.try_as<T>()) return match;
            if (auto match = FindDescendant<T>(child)) return match;
        }

        return nullptr;
    }

    // Scrolls by a fixed step on every rendered frame and summarizes the frame intervals.
    Windows::Foundation::IAsyncOperation<hstring> ScrollFrames(ScrollViewer viewer, double step, int frames, Microsoft::UI::Dispatching::DispatcherQueue queue)
    {
        auto intervals = std::make_shared<std::vector<double>>();
        auto last = std::make_shared<std::chrono::steady_clock::time_point>(std::chrono::steady_clock::now());
        auto token = Media::CompositionTarget::Rendering([=](IInspectable const&, IInspectable const&)
        {
            auto now = std::chrono::steady_clock::now();
            intervals->push_back(std::chrono::duration<double, std::milli>(now - *last).count());
            *last = now;

            if (static_cast<int>(intervals->size()) <= frames)
            {
                viewer.ChangeView(nullptr, viewer.VerticalOffset() + step, nullptr, true);
            }
        });

        while (static_cast<int>(intervals->size()) <= frames)
        {
            co_await winrt::resume_after(100ms);
            co_await wil::resume_foreground(queue);
        }

        Media::CompositionTarget::Rendering(token);

        // The first interval is the wait before the first frame.
        std::vector<double> sorted(intervals->begin() + 1, intervals->begin() + 1 + frames);
        double total = 0;
        int slow = 0;

        for (auto value : sorted)
        {
            total += value;
            slow += value > 33.4 ? 1 : 0;
        }

        std::sort(sorted.begin(), sorted.end());
        auto at = [&](double share) { return std::to_wstring(sorted[static_cast<size_t>(share * (sorted.size() - 1))]); };

        co_return hstring{ L"mean " + std::to_wstring(total / frames) + L" ms, median " + at(0.5) + L", p95 " + at(0.95) +
            L", max " + std::to_wstring(sorted.back()) + L", over 33 ms " + std::to_wstring(slow) + L" of " + std::to_wstring(frames) };
    }

    bool FindText(DependencyObject const& root, std::wstring_view text)
    {
        if (auto block = root.try_as<TextBlock>(); block && block.Text() == text)
        {
            return true;
        }

        auto count = Media::VisualTreeHelper::GetChildrenCount(root);

        for (int32_t index = 0; index < count; index++)
        {
            if (FindText(Media::VisualTreeHelper::GetChild(root, index), text))
            {
                return true;
            }
        }

        return false;
    }

    template <typename F>
    double Milliseconds(F&& action)
    {
        auto start = std::chrono::steady_clock::now();
        action();
        return std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - start).count();
    }
}

namespace winrt::CppSampleApp::implementation
{
    winrt::fire_and_forget MainWindow::RunSelfTest()
    {
        auto lifetime = get_strong();
        auto queue = DispatcherQueue();
        auto table = Table();
        auto people = m_people;
        auto rows = static_cast<uint32_t>(m_rows);
        Report report;

        // Lets layout and rendering catch up.
        auto settle = [queue]() -> Windows::Foundation::IAsyncAction
        {
            co_await winrt::resume_after(700ms);
            co_await wil::resume_foreground(queue);
        };

        auto ageAt = [people](int32_t index) { return people.GetAt(index).as<CppSampleApp::Person>().Age(); };

        try
        {
            co_await settle();

            // What the XAML declared.
            report.Check(table.Items().Size() == rows, L"rows from an observable vector", std::to_wstring(table.Items().Size()));
            report.Check(table.Columns().Size() == 11, L"columns declared in XAML", std::to_wstring(table.Columns().Size()));
            report.Check(table.CornerButtonMode() == tv::TableViewCornerButtonMode::Options, L"enum property set in XAML");
            report.Check(table.MinColumnWidth() == 60, L"number property set in XAML");
            report.Check(table.ShowExportOptions(), L"boolean property set in XAML");
            report.Check(table.RowDetailsTemplate() != nullptr, L"template property set in XAML");
            report.Check(unbox_value_or<hstring>(table.Columns().GetAt(0).Header(), L"") == L"Name", L"column header set in XAML");
            report.Check(FindText(table, L"P0000000"), L"a bound cell shows the C++ value");
            report.Check(FindText(table, L"p0000000@example.com"), L"an x:Bind template cell shows the C++ value");

            // The checks below were written for the first five columns and row selection.
            while (table.Columns().Size() > 5)
            {
                table.Columns().RemoveAtEnd();
            }

            table.SelectionMode(ListViewSelectionMode::Extended);
            table.SelectionUnit(tv::TableViewSelectionUnit::Row);
            table.ShowRowNumbers(true);
            co_await settle();

            // Properties from code, directly and through the dependency property.
            table.RowHeight(40);
            report.Check(table.RowHeight() == 40, L"number property round trip");
            table.GridLinesVisibility(tv::TableViewGridLinesVisibility::Horizontal);
            report.Check(table.GridLinesVisibility() == tv::TableViewGridLinesVisibility::Horizontal, L"enum property round trip");
            table.AlternateRowBackground(Media::SolidColorBrush{ Microsoft::UI::Colors::LightGray() });
            report.Check(table.AlternateRowBackground() != nullptr, L"brush property round trip");
            table.AlternateRowBackground(nullptr);
            table.SetValue(tv::TableView::RowHeightProperty(), box_value(44.0));
            report.Check(table.RowHeight() == 44, L"number dependency property reaches the table");
            table.SetValue(tv::TableView::CornerButtonModeProperty(), box_value(tv::TableViewCornerButtonMode::SelectAll));
            report.Check(table.CornerButtonMode() == tv::TableViewCornerButtonMode::SelectAll, L"enum dependency property reaches the table");
            report.Check(unbox_value_or<bool>(table.GetValue(tv::TableView::CanFilterColumnsProperty()), false), L"boolean dependency property starts at the table's default");
            report.Check(unbox_value_or<double>(table.GetValue(tv::TableView::MinColumnWidthProperty()), 0) == 60, L"dependency property reads a value set in XAML");
            report.Check(table.GetValue(tv::TableView::ColumnResizeModeProperty()).try_as<tv::TableViewColumnResizeMode>() == table.ColumnResizeMode(), L"enum dependency property starts at the table's default");
            table.ClearValue(tv::TableView::CornerButtonModeProperty());
            report.Check(table.CornerButtonMode() == tv::TableViewCornerButtonMode::Options, L"clearing a dependency property restores the table's default");
            table.SetValue(tv::TableView::SelectedIndexProperty(), box_value(1));
            report.Check(NameOf(table.GetValue(tv::TableView::SelectedItemProperty())) == NameOf(people.GetAt(1)), L"a dependency property change updates the ones that follow it");
            table.SetValue(tv::TableView::SelectedIndexProperty(), box_value(static_cast<int32_t>(rows + 5)));
            report.Check(unbox_value_or<int32_t>(table.GetValue(tv::TableView::SelectedIndexProperty()), 0) == table.SelectedIndex(), L"a rejected dependency property value does not stay");
            table.SelectedIndex(-1);
            table.RowHeight(36);

            // Sorting.
            tv::SortDescription byAge{ L"Age", tv::SortDirection::Descending };
            auto sortMs = Milliseconds([&] { table.SortDescriptions().Append(byAge); });
            report.Check(rows < 90 || AsPerson(table.Items().GetAt(0)).Age() == 89, L"sort by property name", NameOf(table.Items().GetAt(0)));
            report.Check(table.IsSorted() && table.SortDescriptions().Size() == 1, L"sort state");
            report.Note(L"time sort by property name: " + std::to_wstring(sortMs) + L" ms");
            byAge.Direction(tv::SortDirection::Ascending);
            table.RefreshSorting();
            report.Check(AsPerson(table.Items().GetAt(0)).Age() == 0, L"sort direction changed after adding");
            table.SortDescriptions().Clear();
            report.Check(!table.IsSorted() && NameOf(table.Items().GetAt(0)) == L"P0000000", L"sort cleared");

            tv::SortDescription byIndex;
            byIndex.Direction(tv::SortDirection::Descending);
            byIndex.IndexValueProvider([ageAt](int32_t index) { return box_value(ageAt(index)); });
            sortMs = Milliseconds([&] { table.SortDescriptions().Append(byIndex); });
            report.Check(rows < 90 || AsPerson(table.Items().GetAt(0)).Age() == 89, L"sort by index value provider");
            report.Note(L"time sort by index value provider: " + std::to_wstring(sortMs) + L" ms");
            table.SortDescriptions().Clear();

            // Filtering.
            uint32_t minors = 0;
            for (uint32_t index = 0; index < rows; index++) minors += ageAt(index) < 18 ? 1 : 0;

            tv::FilterDescription filterByIndex;
            filterByIndex.IndexPredicate([ageAt](int32_t index) { return ageAt(index) < 18; });
            auto filterMs = Milliseconds([&] { table.FilterDescriptions().Append(filterByIndex); });
            report.Check(table.Items().Size() == minors && table.IsFiltered(), L"filter by index predicate", std::to_wstring(table.Items().Size()));
            report.Note(L"time filter by index predicate: " + std::to_wstring(filterMs) + L" ms");
            table.FilterDescriptions().Clear();
            report.Check(table.Items().Size() == rows, L"filter cleared");

            tv::FilterDescription filterByItem;
            filterByItem.Predicate([](IInspectable const& item) { return item.as<CppSampleApp::Person>().Age() < 18; });
            table.FilterDescriptions().Append(filterByItem);
            uint32_t filterIndex = 1;
            report.Check(table.FilterDescriptions().IndexOf(filterByItem, filterIndex) && filterIndex == 0, L"a description is found in its list");
            report.Check(table.Items().Size() == minors, L"filter by row predicate", std::to_wstring(table.Items().Size()));
            filterByItem.Predicate([](IInspectable const& item) { return item.as<CppSampleApp::Person>().Age() >= 18; });
            table.RefreshFilter();
            report.Check(table.Items().Size() == rows - minors, L"a predicate changed after adding is used by the next filter", std::to_wstring(table.Items().Size()));
            table.FilterDescriptions().Clear();

            // Grouping.
            table.GroupDescriptions().Append(tv::GroupDescription{ L"Department", tv::SortDirection::Ascending });
            co_await settle();
            report.Check(table.IsGrouped(), L"group by property name");
            report.Check(FindText(table, L"Design") || FindText(table, L"Engineering"), L"group headers show the key");
            table.GroupDescriptions().Clear();
            co_await settle();
            report.Check(!table.IsGrouped() && table.Items().Size() == rows, L"grouping cleared");

            // The table follows the vector.
            people.InsertAt(0, make<Person>(L"Inserted", 5, L"Design", true));
            report.Check(table.Items().Size() == rows + 1 && NameOf(table.Items().GetAt(0)) == L"Inserted", L"row inserted into the vector");
            co_await settle();
            report.Check(FindText(table, L"Inserted"), L"inserted row is shown");
            report.Check(NameOf(table.Items().GetAt(1)) == L"P0000000", L"rows after the inserted one keep their identity");
            people.RemoveAt(0);
            report.Check(table.Items().Size() == rows && NameOf(table.Items().GetAt(0)) == L"P0000000", L"row removed from the vector");

            // Rows come and go while a filter and a sort by index are active.
            table.FilterDescriptions().Append(filterByIndex);
            table.SortDescriptions().Append(byIndex);
            people.InsertAt(0, make<Person>(L"Minor", 5, L"Design", true));
            people.InsertAt(0, make<Person>(L"Adult", 50, L"Design", true));
            report.Check(table.Items().Size() == minors + 1, L"rows inserted under an index filter and sort", std::to_wstring(table.Items().Size()));
            people.RemoveAt(1);
            people.RemoveAt(0);
            report.Check(table.Items().Size() == minors, L"rows removed under an index filter and sort", std::to_wstring(table.Items().Size()));
            table.SortDescriptions().Clear();
            table.FilterDescriptions().Clear();
            report.Check(table.Items().Size() == rows && NameOf(table.Items().GetAt(0)) == L"P0000000", L"view restored after the index filter and sort");

            // Selection.
            int selectionEvents = 0;
            std::wstring added;
            auto selectionToken = table.SelectionChanged([&](IInspectable const&, SelectionChangedEventArgs const& e)
            {
                selectionEvents++;
                if (e.AddedItems().Size() > 0) added = NameOf(e.AddedItems().GetAt(0));
            });
            table.SelectedIndex(2);
            report.Check(NameOf(table.SelectedItem()) == L"P0000002", L"selected item is the C++ row", NameOf(table.SelectedItem()));
            report.Check(selectionEvents > 0 && added == L"P0000002", L"selection changed event carries the C++ row", added);
            table.SelectedItem(people.GetAt(5));
            report.Check(table.SelectedIndex() == 5, L"select by C++ row", std::to_wstring(table.SelectedIndex()));
            report.Check(table.SelectedItems().Size() == 1 && NameOf(table.SelectedItems().GetAt(0)) == L"P0000005", L"selected items");
            report.Check(table.IsRowSelected(5) && !table.IsRowSelected(4), L"row selection state");
            table.DeselectAll();
            report.Check(table.SelectedItems().Size() == 0, L"deselect all");
            table.SelectionChanged(selectionToken);

            // A selected row that leaves the vector is still named, and a large change reports every row.
            std::wstring removedName;
            std::wstring lastAdded;
            uint32_t addedCount = 0;
            auto changeToken = table.SelectionChanged([&](IInspectable const&, SelectionChangedEventArgs const& e)
            {
                if (e.RemovedItems().Size() > 0) removedName = NameOf(e.RemovedItems().GetAt(0));
                addedCount = e.AddedItems().Size();
                if (addedCount > 0) lastAdded = NameOf(e.AddedItems().GetAt(addedCount - 1));
            });
            people.InsertAt(0, make<Person>(L"Leaving", 5, L"Design", true));
            table.SelectedIndex(0);
            people.RemoveAt(0);
            report.Check(removedName == L"Leaving" && table.SelectedItems().Size() == 0, L"a selected row that leaves the vector is reported as removed", removedName);
            table.SelectAll();
            report.Check(addedCount == rows && lastAdded == NameOf(people.GetAt(rows - 1)), L"select all reports every row", std::to_wstring(addedCount));
            table.DeselectAll();
            table.SelectionChanged(changeToken);

            // Copy, with values read through a binding and then through C++ providers.
            auto copyMs = Milliseconds([&] { table.GetAllContent(true, L'\t'); });
            auto content = table.GetAllContent(true, L'\t');
            report.Check(std::wstring_view{ content }.substr(0, 9) == L"Name\tAge\t", L"copy includes headers", std::wstring{ content }.substr(0, 40));
            report.Check(std::wstring_view{ content }.find(L"P0000001\t37\tEngineering\t") != std::wstring_view::npos, L"copy reads C++ values");
            report.Note(L"time copy all through bindings: " + std::to_wstring(copyMs) + L" ms");
            table.SetValueProvider(L"Name", [people](int32_t index) { return box_value(people.GetAt(index).as<CppSampleApp::Person>().Name()); });
            table.SetValueProvider(L"Age", [ageAt](int32_t index) { return box_value(ageAt(index)); });
            copyMs = Milliseconds([&] { table.GetAllContent(true, L'\t'); });
            report.Check(table.GetAllContent(true, L'\t') == content, L"value providers give the same content");
            report.Note(L"time copy all with two value providers: " + std::to_wstring(copyMs) + L" ms");
            table.SetValueProvider(L"Name", nullptr);
            table.SetValueProvider(L"Age", nullptr);

            // Paste writes into the C++ row.
            auto ageColumn = table.Columns().GetAt(1);
            auto pasted = ageColumn.SetClipboardContent(people.GetAt(3), box_value(L"55"));
            report.Check(pasted && ageAt(3) == 55, L"pasted value reaches the C++ row", std::to_wstring(ageAt(3)));
            report.Check(unbox_value_or<int32_t>(ageColumn.GetCellContent(people.GetAt(3)), -1) == 55, L"cell content of a C++ row");
            pasted = ageColumn.SetClipboardContent(people.GetAt(3), box_value(L"old"));
            report.Check(!pasted && ageAt(3) == 55, L"a pasted value that does not fit is refused and reported", std::to_wstring(ageAt(3)));
            auto fourth = people.GetAt(3).as<CppSampleApp::Person>();
            auto wasActive = fourth.IsActive();
            pasted = table.Columns().GetAt(3).SetClipboardContent(fourth, box_value(wasActive ? L"False" : L"True"));
            report.Check(pasted && fourth.IsActive() != wasActive, L"a pasted flag reaches the C++ row");
            fourth.IsActive(wasActive);

            // A path that leads nowhere takes nothing, not even empty text.
            tv::TableViewTextColumn nowhere;
            Data::Binding nowhereBinding;
            nowhereBinding.Path(PropertyPath{ L"NoSuchProperty" });
            nowhere.Binding(nowhereBinding);
            table.Columns().Append(nowhere);
            report.Check(!nowhere.SetClipboardContent(fourth, box_value(L"")) && !nowhere.SetClipboardContent(fourth, box_value(L"1")), L"a paste into a path that does not exist is refused");
            table.Columns().RemoveAtEnd();
            people.GetAt(3).as<CppSampleApp::Person>().Age(21);

            // Columns from code.
            tv::TableViewTextColumn extra;
            Data::Binding binding;
            binding.Path(PropertyPath{ L"Department" });
            extra.Header(box_value(L"Extra"));
            extra.Binding(binding);
            extra.Width(GridLengthHelper::FromPixels(120));

            // A conditional style is read when a cell is created, so it is set before the column is added.
            int predicateCalls = 0;
            bool sawPerson = false;
            tv::TableViewConditionalCellStyle style;
            style.Predicate([&](tv::ITableViewColumn const& column, IInspectable const& item)
            {
                predicateCalls++;
                sawPerson = sawPerson || (column == extra && AsPerson(item) != nullptr);
                return false;
            });
            extra.ConditionalCellStyles().Append(style);
            table.Columns().Append(extra);
            co_await settle();
            report.Check(table.Columns().Size() == 6 && FindText(table, L"Extra"), L"column added from code");
            report.Check(predicateCalls > 0 && sawPerson, L"conditional style predicate gets the column and the C++ row", std::to_wstring(predicateCalls));
            report.Check(extra.ActualWidth() == 120, L"column width", std::to_wstring(extra.ActualWidth()));
            extra.Visibility(Visibility::Collapsed);
            co_await settle();
            report.Check(!FindText(table, L"Extra"), L"column hidden");
            table.Columns().RemoveAtEnd();
            report.Check(table.Columns().Size() == 5, L"column removed");

            // The column types the XAML does not use.
            auto bindingTo = [](hstring const& path)
            {
                Data::Binding result;
                result.Path(PropertyPath{ path });
                result.Mode(Data::BindingMode::TwoWay);
                return result;
            };

            tv::TableViewDateColumn dateColumn;
            dateColumn.Header(box_value(L"Joined"));
            dateColumn.Binding(bindingTo(L"Joined"));
            tv::TableViewTimeColumn timeColumn;
            timeColumn.Header(box_value(L"Shift"));
            timeColumn.Binding(bindingTo(L"ShiftStart"));
            tv::TableViewToggleSwitchColumn toggleColumn;
            toggleColumn.Header(box_value(L"Switch"));
            toggleColumn.Binding(bindingTo(L"IsActive"));
            tv::TableViewComboBoxColumn comboColumn;
            comboColumn.Header(box_value(L"Combo"));
            comboColumn.Binding(bindingTo(L"Department"));
            comboColumn.ItemsSource(single_threaded_vector<IInspectable>({ box_value(L"Design"), box_value(L"Engineering"), box_value(L"Finance"), box_value(L"Sales") }));
            tv::TableViewHyperlinkColumn linkColumn;
            linkColumn.Header(box_value(L"Link"));
            linkColumn.Binding(bindingTo(L"Email"));

            for (tv::ITableViewColumn const& column : { tv::ITableViewColumn{ dateColumn }, tv::ITableViewColumn{ timeColumn }, tv::ITableViewColumn{ toggleColumn }, tv::ITableViewColumn{ comboColumn }, tv::ITableViewColumn{ linkColumn } })
            {
                table.Columns().Append(column);
            }

            co_await settle();

            // Columns out of view have no header or cells, so the last one is scrolled to first.
            auto lastCell = co_await table.ScrollCellIntoView(tv::TableViewCellSlot{ 0, 9 });
            co_await settle();
            report.Check(table.Columns().Size() == 10 && lastCell != nullptr && FindText(table, L"Link"), L"date, time, toggle switch, combo box and hyperlink columns are shown", std::to_wstring(table.Columns().Size()));
            co_await table.ScrollCellIntoView(tv::TableViewCellSlot{ 0, 0 });
            table.CurrentCellSlot(nullptr);
            co_await settle();
            report.Check(dateColumn.GetCellContent(people.GetAt(0)) != nullptr, L"date column reads the C++ value");
            report.Check(timeColumn.GetCellContent(people.GetAt(0)) != nullptr, L"time column reads the C++ value");
            report.Check(unbox_value_or<bool>(toggleColumn.GetCellContent(people.GetAt(1)), false), L"toggle switch column reads the C++ value");
            report.Check(unbox_value_or<hstring>(comboColumn.GetCellContent(people.GetAt(1)), L"") == L"Engineering", L"combo box column reads the C++ value");
            report.Check(unbox_value_or<hstring>(linkColumn.GetCellContent(people.GetAt(0)), L"") == L"p0000000@example.com", L"hyperlink column reads the C++ value");

            while (table.Columns().Size() > 5)
            {
                table.Columns().RemoveAtEnd();
            }

            co_await settle();

            // A tree: a function returns the children of a row, and the table follows their vector while the row is expanded.
            {
                auto lead = people.GetAt(0).as<CppSampleApp::Person>();
                auto first = make<Person>(L"Report1", 31, L"Design", true);
                auto second = make<Person>(L"Report2", 32, L"Design", true);
                auto nested = make<Person>(L"Nested", 21, L"Design", true);
                lead.Reports().Append(first);
                lead.Reports().Append(second);
                first.Reports().Append(nested);

                int expanding = 0;
                int expanded = 0;
                int collapsed = 0;
                bool cancelExpanding = false;
                std::wstring expandedName;
                auto expandingToken = table.RowExpanding([&](IInspectable const&, tv::TableViewRowExpansionChangingEventArgs const& e)
                {
                    expanding++;
                    e.Cancel(cancelExpanding);
                });
                auto expandedToken = table.RowExpanded([&](IInspectable const&, tv::TableViewRowExpansionChangedEventArgs const& e)
                {
                    expanded++;
                    expandedName = NameOf(e.Item());
                });
                auto collapsedToken = table.RowCollapsed([&](IInspectable const&, tv::TableViewRowExpansionChangedEventArgs const&) { collapsed++; });
                auto size = [&] { return std::to_wstring(table.Items().Size()); };

                table.ChildrenSelector([](IInspectable const& item) { return item.as<CppSampleApp::Person>().Reports(); });
                co_await settle();
                report.Check(table.IsHierarchical() && table.Items().Size() == rows, L"a children selector makes the table a tree", size());
                report.Check(table.HasChildItems(lead) && !table.HasChildItems(people.GetAt(1)), L"a row with children is told from one without");
                report.Check(table.GetItemLevel(lead) == 0 && !table.IsItemExpanded(lead), L"a root row starts collapsed at level 0");

                report.Check(table.ExpandItem(lead) && table.Items().Size() == rows + 2, L"expanding a row shows its children", size());
                report.Check(NameOf(table.Items().GetAt(1)) == L"Report1" && NameOf(table.Items().GetAt(2)) == L"Report2" && NameOf(table.Items().GetAt(3)) == L"P0000001",
                    L"children follow their parent", NameOf(table.Items().GetAt(1)));
                report.Check(expanding == 1 && expanded == 1 && expandedName == L"P0000000", L"expansion events carry the C++ row", expandedName);
                co_await settle();
                report.Check(FindText(table, L"Report1"), L"a child row is shown");
                report.Check(table.GetItemLevel(first) == 1 && NameOf(table.GetParentItem(first)) == L"P0000000", L"level and parent of a child row", NameOf(table.GetParentItem(first)));

                report.Check(table.ExpandItem(first) && table.Items().Size() == rows + 3 && table.GetItemLevel(nested) == 2, L"a child row expands into its own children", size());

                auto third = make<Person>(L"Report3", 33, L"Sales", true);
                lead.Reports().Append(third);
                report.Check(table.Items().Size() == rows + 4 && NameOf(table.Items().GetAt(4)) == L"Report3", L"a row added to the children of an expanded row is shown", NameOf(table.Items().GetAt(4)));
                lead.Reports().RemoveAtEnd();
                report.Check(table.Items().Size() == rows + 3 && NameOf(table.Items().GetAt(4)) == L"P0000001", L"a row removed from the children of an expanded row leaves", size());

                table.SelectedItem(second);
                report.Check(NameOf(table.SelectedItem()) == L"Report2" && table.SelectedIndex() == 3, L"a child row is selected by the C++ row", std::to_wstring(table.SelectedIndex()));
                table.DeselectAll();

                // Sorting orders the children of every row among themselves.
                table.SortDescriptions().Append(tv::SortDescription{ L"Age", tv::SortDirection::Descending });
                uint32_t firstIndex = 0;
                uint32_t secondIndex = 0;
                report.Check(table.Items().IndexOf(first, firstIndex) && table.Items().IndexOf(second, secondIndex) && secondIndex + 1 == firstIndex
                    && NameOf(table.GetParentItem(second)) == L"P0000000", L"sorting orders the children below their parent", std::to_wstring(firstIndex));
                table.SortDescriptions().Clear();

                report.Check(table.CollapseItem(lead) && collapsed == 1 && table.Items().Size() == rows, L"collapsing a row hides everything below it", size());
                cancelExpanding = true;
                report.Check(!table.ExpandItem(lead) && table.Items().Size() == rows, L"a cancelled expansion leaves the row collapsed", size());
                cancelExpanding = false;

                report.Check(table.ExpandToItem(nested) && table.Items().Size() == rows + 3 && table.IsItemExpanded(first), L"expanding to a row expands the rows above it", size());
                table.CollapseAll();
                report.Check(table.Items().Size() == rows && !table.IsItemExpanded(lead), L"collapse all", size());

                table.RowExpanding(expandingToken);
                table.RowExpanded(expandedToken);
                table.RowCollapsed(collapsedToken);
                table.ChildrenSelector(nullptr);
                co_await settle();
                report.Check(!table.IsHierarchical() && table.Items().Size() == rows, L"without a children selector the table is flat again", size());
                first.Reports().Clear();
                lead.Reports().Clear();
            }

            // Cells.
            table.SelectionUnit(tv::TableViewSelectionUnit::Cell);
            uint32_t cellsAdded = 0;
            auto cellToken = table.CellSelectionChanged([&](IInspectable const&, tv::TableViewCellSelectionChangedEventArgs const& e)
            {
                cellsAdded += e.AddedCells().Size();
            });
            table.SelectCellRange(tv::TableViewCellSlotRange{ 0, 0, 2, 2 });
            report.Check(cellsAdded == 4, L"cell selection changed event", std::to_wstring(cellsAdded));
            table.CellSelectionChanged(cellToken);
            int currentCellEvents = 0;
            auto currentToken = table.CurrentCellChanged([&](tv::TableView const&, IInspectable const&) { currentCellEvents++; });
            table.CurrentCellSlot(tv::TableViewCellSlot{ 1, 1 });
            auto slot = table.CurrentCellSlot();
            report.Check(slot && slot.Value().Row == 1 && slot.Value().Column == 1, L"current cell round trip");
            report.Check(currentCellEvents > 0, L"current cell changed event");
            table.CurrentCellChanged(currentToken);
            report.Check(std::wstring_view{ table.GetSelectedContent(false, L'\t') }.substr(0, 10) == L"P0000000\t0", L"selected cells content", std::wstring{ table.GetSelectedContent(false, L'\t') }.substr(0, 30));
            table.DeselectAll();
            table.SelectionUnit(tv::TableViewSelectionUnit::Row);

            // The table brings a new current cell into view on its own, which would undo the scrolling below.
            table.CurrentCellSlot(nullptr);
            report.Check(table.CurrentCellSlot() == nullptr, L"current cell cleared");
            co_await settle();

            // Scrolling to a row that is not realized yet.
            auto last = co_await table.ScrollRowIntoView(static_cast<int32_t>(rows) - 1);
            report.Check(last != nullptr && NameOf(last.Content()) == NameOf(people.GetAt(rows - 1)), L"scroll a row into view", last ? NameOf(last.Content()) : L"null");
            co_await settle();
            auto container = table.ContainerFromIndex(static_cast<int32_t>(rows) - 1).try_as<ContentControl>();
            report.Check(container != nullptr && NameOf(container.Content()) == NameOf(people.GetAt(rows - 1)), L"the last row is realized after scrolling", container ? NameOf(container.Content()) : L"null");
            table.ScrollIntoView(people.GetAt(0));
            co_await settle();
            report.Check(table.ContainerFromItem(people.GetAt(0)) != nullptr, L"container of a C++ row");

            // The items source through its dependency property, which is how a {Binding} sets it.
            auto others = single_threaded_observable_vector<IInspectable>();
            others.Append(MakePerson(7));
            table.SetValue(tv::TableView::ItemsSourceProperty(), others);
            report.Check(table.Items().Size() == 1 && table.ItemsSource() == others, L"items source set through its dependency property", std::to_wstring(table.Items().Size()));
            table.ItemsSource(people);
            report.Check(table.Items().Size() == rows && table.ItemsSource() == people, L"items source replaced", std::to_wstring(table.Items().Size()));

            // Lists and members the library hands out as they are.
            report.Check(table.GroupStyle().Size() == 0, L"group style list");
            report.Check(table.SelectedRanges().Size() == 0, L"selected ranges list");
            report.Check(table.ConditionalCellStyles().Size() == 0, L"conditional styles list");
            table.SelectAll();
            report.Check(table.SelectedRanges().Size() == 1 && table.SelectedItems().Size() == rows, L"select all", std::to_wstring(table.SelectedItems().Size()));
            table.DeselectAll();
        }
        catch (hresult_error const& error)
        {
            report.Check(false, L"exception", std::wstring{ error.message() });
        }

        report.Note(L"self-test: " + std::to_wstring(report.passed) + L" passed, " + std::to_wstring(report.failed) + L" failed");
        Application::Current().Exit();
    }

    // Times the operations that touch every row, each from a clean table, for --rows of any size.
    winrt::fire_and_forget MainWindow::RunBench()
    {
        auto lifetime = get_strong();
        auto queue = DispatcherQueue();
        auto table = Table();
        auto people = m_people;
        Report report;

        auto settle = [queue]() -> Windows::Foundation::IAsyncAction
        {
            co_await winrt::resume_after(1500ms);
            co_await wil::resume_foreground(queue);
        };

        auto workingSet = []
        {
            PROCESS_MEMORY_COUNTERS counters{};
            GetProcessMemoryInfo(GetCurrentProcess(), &counters, sizeof(counters));
            return std::to_wstring(counters.WorkingSetSize / (1024 * 1024)) + L" MB";
        };

        auto ageAt = [people](int32_t index) { return people.GetAt(index).as<CppSampleApp::Person>().Age(); };

        try
        {
            co_await settle();
            report.Note(L"bench rows: " + std::to_wstring(table.Items().Size()) + L", working set after load: " + workingSet());

            tv::SortDescription byIndex;
            byIndex.Direction(tv::SortDirection::Descending);
            byIndex.IndexValueProvider([ageAt](int32_t index) { return box_value(ageAt(index)); });
            report.Note(L"bench sort by index value provider: " + std::to_wstring(Milliseconds([&] { table.SortDescriptions().Append(byIndex); })) + L" ms");
            co_await settle();
            table.SortDescriptions().Clear();
            co_await settle();

            tv::FilterDescription filterByIndex;
            filterByIndex.IndexPredicate([ageAt](int32_t index) { return ageAt(index) < 18; });
            report.Note(L"bench filter by index predicate: " + std::to_wstring(Milliseconds([&] { table.FilterDescriptions().Append(filterByIndex); })) + L" ms");
            co_await settle();
            report.Note(L"bench rows after filter: " + std::to_wstring(table.Items().Size()) + L", working set: " + workingSet());
            table.FilterDescriptions().Clear();
            co_await settle();

            // Rows inserted and removed at the front while a sort by index is active, before and after Select All.
            auto timeChanges = [&](std::wstring const& when)
            {
                std::wstring times;

                for (int pass = 0; pass < 5; pass++)
                {
                    auto insertMs = Milliseconds([&] { for (int index = 0; index < 100; index++) people.InsertAt(0, make<Person>(L"Bench", 5, L"Design", true)); });
                    auto removeMs = Milliseconds([&] { for (int index = 0; index < 100; index++) people.RemoveAt(0); });
                    times += L" " + std::to_wstring(static_cast<int>(insertMs)) + L"+" + std::to_wstring(static_cast<int>(removeMs));
                }

                report.Note(L"bench 100 inserts + 100 removals under an index sort " + when + L", 5 passes, ms:" + times);
            };

            table.SortDescriptions().Append(byIndex);
            co_await settle();
            timeChanges(L"before select all");
            table.SortDescriptions().Clear();
            co_await settle();

            // Pasting a value into a row.
            auto ageColumn = table.Columns().GetAt(1);
            auto rowCount = people.Size();
            auto pasteMs = Milliseconds([&]
            {
                for (uint32_t index = 0; index < 1000; index++) ageColumn.SetClipboardContent(people.GetAt(index % rowCount), box_value(L"33"));
            });
            report.Note(L"bench 1000 pastes: " + std::to_wstring(pasteMs) + L" ms");

            report.Note(L"bench sort by property name: " + std::to_wstring(Milliseconds([&] { table.SortDescriptions().Append(tv::SortDescription{ L"Age", tv::SortDirection::Descending }); })) + L" ms");
            co_await settle();
            report.Note(L"bench working set: " + workingSet());

            if (auto viewer = FindDescendant<ScrollViewer>(table))
            {
                for (auto step : { 120.0, 1200.0 })
                {
                    viewer.ChangeView(nullptr, 0.0, nullptr, true);
                    co_await settle();
                    auto summary = co_await ScrollFrames(viewer, step, 600, queue);
                    report.Note(L"bench scroll " + std::to_wstring(static_cast<int>(step)) + L" px a frame: " + std::wstring{ summary });
                }
            }
            else
            {
                report.Note(L"bench scroll: no scroll viewer");
            }

            table.SortDescriptions().Clear();
            co_await settle();

            // Selecting every row, last: it wraps every row in a build that reads them all.
            table.SelectionMode(ListViewSelectionMode::Extended);
            table.SelectionUnit(tv::TableViewSelectionUnit::Row);
            uint32_t reported = 0;
            auto selectionToken = table.SelectionChanged([&](IInspectable const&, SelectionChangedEventArgs const& e) { reported = e.AddedItems().Size(); });
            auto selectMs = Milliseconds([&] { table.SelectAll(); });
            report.Note(L"bench select all: " + std::to_wstring(selectMs) + L" ms, " + std::to_wstring(reported) + L" rows reported, working set: " + workingSet());
            table.DeselectAll();
            table.SelectionChanged(selectionToken);
            co_await settle();

            table.SortDescriptions().Append(byIndex);
            co_await settle();
            timeChanges(L"after select all");
            table.SortDescriptions().Clear();
            co_await settle();

            report.Note(L"bench working set at the end: " + workingSet());
        }
        catch (hresult_error const& error)
        {
            report.Note(L"bench exception: " + std::wstring{ error.message() });
        }

        report.Note(L"self-test: 0 passed, 0 failed");
        Application::Current().Exit();
    }
}
