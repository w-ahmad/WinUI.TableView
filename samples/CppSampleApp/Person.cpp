#include "pch.h"
#include "Person.h"
#if __has_include("Person.g.cpp")
#include "Person.g.cpp"
#endif

namespace winrt::CppSampleApp::implementation
{
    hstring Person::Email() const
    {
        std::wstring email{ m_name };

        for (auto& character : email)
        {
            character = static_cast<wchar_t>(towlower(character));
        }

        return hstring{ email + L"@example.com" };
    }

    // Made when first asked for: most rows are never part of a tree.
    Windows::Foundation::Collections::IObservableVector<Windows::Foundation::IInspectable> Person::Reports()
    {
        if (!m_reports)
        {
            m_reports = single_threaded_observable_vector<Windows::Foundation::IInspectable>();
        }

        return m_reports;
    }

    Windows::Foundation::Uri Person::Website() const
    {
        return Windows::Foundation::Uri{ L"https://example.com/people/" + m_name };
    }
}
