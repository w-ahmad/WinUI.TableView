#pragma once

#include "Person.g.h"

namespace winrt::CppSampleApp::implementation
{
    struct Person : PersonT<Person>
    {
        Person(hstring const& name, int32_t age, hstring const& department, bool isActive)
            : m_name(name), m_age(age), m_department(department), m_isActive(isActive)
        {
        }

        hstring Name() const { return m_name; }
        void Name(hstring const& value) { Set(m_name, value, L"Name"); }

        int32_t Age() const { return m_age; }
        void Age(int32_t value) { Set(m_age, value, L"Age"); }

        hstring Department() const { return m_department; }
        void Department(hstring const& value) { Set(m_department, value, L"Department"); }

        bool IsActive() const { return m_isActive; }
        void IsActive(bool value) { Set(m_isActive, value, L"IsActive"); }

        Windows::Foundation::DateTime Joined() const { return m_joined; }
        void Joined(Windows::Foundation::DateTime const& value) { Set(m_joined, value, L"Joined"); }

        Windows::Foundation::TimeSpan ShiftStart() const { return m_shiftStart; }
        void ShiftStart(Windows::Foundation::TimeSpan const& value) { Set(m_shiftStart, value, L"ShiftStart"); }

        bool IsRemote() const { return m_isRemote; }
        void IsRemote(bool value) { Set(m_isRemote, value, L"IsRemote"); }

        double Salary() const { return m_salary; }
        void Salary(double value) { Set(m_salary, value, L"Salary"); }

        hstring Notes() const { return m_notes; }
        void Notes(hstring const& value) { Set(m_notes, value, L"Notes"); }

        hstring Email() const;
        Windows::Foundation::Collections::IObservableVector<Windows::Foundation::IInspectable> Reports();
        Windows::Foundation::Uri Website() const;

        event_token PropertyChanged(Microsoft::UI::Xaml::Data::PropertyChangedEventHandler const& handler) { return m_changed.add(handler); }
        void PropertyChanged(event_token const& token) noexcept { m_changed.remove(token); }

    private:
        template <typename T>
        void Set(T& field, T const& value, std::wstring_view name)
        {
            if (field != value)
            {
                field = value;
                m_changed(*this, Microsoft::UI::Xaml::Data::PropertyChangedEventArgs{ name });
            }
        }

        hstring m_name;
        int32_t m_age;
        hstring m_department;
        bool m_isActive;
        Windows::Foundation::DateTime m_joined{ winrt::clock::now() };
        Windows::Foundation::TimeSpan m_shiftStart{ std::chrono::hours{ 9 } };
        bool m_isRemote{ false };
        double m_salary{ 0 };
        hstring m_notes;
        Windows::Foundation::Collections::IObservableVector<Windows::Foundation::IInspectable> m_reports{ nullptr };
        event<Microsoft::UI::Xaml::Data::PropertyChangedEventHandler> m_changed;
    };
}

namespace winrt::CppSampleApp::factory_implementation
{
    struct Person : PersonT<Person, implementation::Person>
    {
    };
}
