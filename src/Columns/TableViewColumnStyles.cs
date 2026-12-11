using Microsoft.UI.Xaml;
using System;

namespace WinUI.TableView;

/// <summary>
/// The default element and editing element styles of the built-in columns, from <c>Themes/TableViewColumnStyles.xaml</c>.
/// </summary>
/// <remarks>
/// Loaded once per UI thread, since a style belongs to the thread that loaded it. Only the check box column applies
/// its style to cells; the other columns set the same values on their elements, and the styles are there to base on.
/// </remarks>
internal static class TableViewColumnStyles
{
    [ThreadStatic]
    private static ResourceDictionary? t_resources;

    [field: ThreadStatic]
    internal static Style? CheckBox => field ??= Load("DefaultTableViewCheckBoxElementStyle");

    internal static Style? Load(string key)
    {
        t_resources ??= new ResourceDictionary { Source = new Uri("ms-appx:///WinUI.TableView/Themes/TableViewColumnStyles.xaml") };

        return t_resources[key] as Style;
    }
}
