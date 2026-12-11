using Microsoft.UI.Xaml;
using System;

namespace WinUI.TableView;

/// <summary>
/// The default element and editing element styles of the built-in columns, from <c>Themes/TableViewColumnStyles.xaml</c>.
/// </summary>
/// <remarks>
/// Loaded once per UI thread, since a style belongs to the thread that loaded it.
/// </remarks>
internal static class TableViewColumnStyles
{
    [ThreadStatic]
    private static ResourceDictionary? t_resources;

    [field: ThreadStatic]
    internal static Style? TextBlock => field ??= Load("DefaultTableViewTextBlockElementStyle");

    [field: ThreadStatic]
    internal static Style? NumberTextBlock => field ??= Load("DefaultTableViewNumberTextBlockElementStyle");

    [field: ThreadStatic]
    internal static Style? CheckBox => field ??= Load("DefaultTableViewCheckBoxElementStyle");

    [field: ThreadStatic]
    internal static Style? ToggleSwitch => field ??= Load("DefaultTableViewToggleSwitchElementStyle");

    [field: ThreadStatic]
    internal static Style? HyperlinkButton => field ??= Load("DefaultTableViewHyperlinkButtonElementStyle");

    [field: ThreadStatic]
    internal static Style? TextBox => field ??= Load("DefaultTableViewTextBoxEditingElementStyle");

    [field: ThreadStatic]
    internal static Style? NumberBox => field ??= Load("DefaultTableViewNumberBoxEditingElementStyle");

    [field: ThreadStatic]
    internal static Style? ComboBox => field ??= Load("DefaultTableViewComboBoxEditingElementStyle");

    [field: ThreadStatic]
    internal static Style? DatePicker => field ??= Load("DefaultTableViewDatePickerEditingElementStyle");

    [field: ThreadStatic]
    internal static Style? TimePicker => field ??= Load("DefaultTableViewTimePickerEditingElementStyle");

    private static Style? Load(string key)
    {
        t_resources ??= new ResourceDictionary { Source = new Uri("ms-appx:///WinUI.TableView/Themes/TableViewColumnStyles.xaml") };

        return t_resources[key] as Style;
    }
}
