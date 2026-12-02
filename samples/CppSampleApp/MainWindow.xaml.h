#pragma once

#include "MainWindow.g.h"

namespace winrt::CppSampleApp::implementation
{
    struct MainWindow : MainWindowT<MainWindow>
    {
        MainWindow();

        void InitializeComponent();

        Windows::Foundation::Collections::IObservableVector<Windows::Foundation::IInspectable> People() const { return m_people; }

        void OnLoaded(Windows::Foundation::IInspectable const&, Microsoft::UI::Xaml::RoutedEventArgs const&);
        void OnCommand(Windows::Foundation::IInspectable const&, Microsoft::UI::Xaml::RoutedEventArgs const&);
        void OnSearchChanged(Windows::Foundation::IInspectable const&, Microsoft::UI::Xaml::Controls::TextChangedEventArgs const&);
        void OnSelectionChanged(Windows::Foundation::IInspectable const&, Microsoft::UI::Xaml::Controls::SelectionChangedEventArgs const&);

    private:
        // SelfTest.cpp: exercises the table from C++ and writes self-test.txt beside the exe.
        winrt::fire_and_forget RunSelfTest();
        winrt::fire_and_forget RunBench();

        void BuildOptions();
        void HookEvents();
        void LoadRows(int count);
        void RunCommand(std::wstring_view command);
        winrt::fire_and_forget ScrollTo(int32_t row, int32_t column);
        void Log(std::wstring const& line);
        void UpdateStatus();

        template <typename Get, typename Set>
        void AddToggle(std::wstring_view label, Get get, Set set);
        template <typename Get, typename Set>
        void AddChoice(std::wstring_view label, std::initializer_list<std::wstring_view> names, Get get, Set set);
        template <typename Get, typename Set>
        void AddNumber(std::wstring_view label, double minimum, double maximum, Get get, Set set);
        void AddHeading(std::wstring_view text);

        Windows::Foundation::Collections::IObservableVector<Windows::Foundation::IInspectable> m_people{ nullptr };
        Windows::Foundation::Collections::IObservableVector<Windows::Foundation::IInspectable> m_events{ nullptr };
        Windows::Foundation::IInspectable m_contextItem{ nullptr };
        int32_t m_contextColumn{ -1 };
        Microsoft::UI::Xaml::Controls::MenuFlyout m_rowMenu{ nullptr };
        Microsoft::UI::Xaml::Controls::MenuFlyout m_cellMenu{ nullptr };
        WinUI::TableView::Native::FilterDescription m_searchFilter{ nullptr };
        std::shared_ptr<std::wstring> m_searchText{ std::make_shared<std::wstring>() };
        std::vector<WinUI::TableView::Native::ITableViewColumn> m_addedColumns;
        int m_rows{ 0 };
        int m_added{ 0 };
        bool m_interactive{ true };
        bool m_logEvents{ true };
        bool m_highlightMinors{ true };
        bool m_cancelAgeEdits{ false };
    };

    CppSampleApp::Person MakePerson(int index);
    bool HasArgument(std::wstring_view name);
    int ArgumentValue(std::wstring_view name, int fallback);
}

namespace winrt::CppSampleApp::factory_implementation
{
    struct MainWindow : MainWindowT<MainWindow, implementation::MainWindow>
    {
    };
}
