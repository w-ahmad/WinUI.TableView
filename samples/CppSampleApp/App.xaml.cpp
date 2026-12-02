#include "pch.h"
#include "App.xaml.h"
#include "MainWindow.xaml.h"
#include <fstream>

using namespace winrt;
using namespace Microsoft::UI::Xaml;

namespace winrt::CppSampleApp::implementation
{
    App::App()
    {
        // Xaml objects should not call InitializeComponent during construction.
        // See https://github.com/microsoft/cppwinrt/tree/master/nuget#initializecomponent

        // An unhandled error ends the app; its message goes to crash.txt beside the exe.
        UnhandledException([](IInspectable const&, UnhandledExceptionEventArgs const& e)
        {
            wchar_t path[MAX_PATH];
            GetModuleFileNameW(nullptr, path, MAX_PATH);
            std::wstring file{ path };
            std::wofstream out{ file.substr(0, file.find_last_of(L'\\')) + L"\\crash.txt", std::ios::trunc };
            out << L"unhandled: 0x" << std::hex << static_cast<uint32_t>(e.Exception().value) << L" " << e.Message().c_str() << L"\n";
        });
    }

    void App::OnLaunched([[maybe_unused]] LaunchActivatedEventArgs const& e)
    {
        window = make<MainWindow>();
        window.Activate();
    }
}
