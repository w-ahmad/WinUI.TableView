# Localization

`TableView` ships its user-facing strings (context menu items, filter flyout text, date and time placeholders, and the UI Automation control types and row names that screen readers announce) in `WinUI.TableView.resw` for these languages: de-DE, en-US, es-ES, fa-IR, ja-JP, ko-KR, pl-PL, pt-BR, ru-RU, sk-SK, zh-CN and zh-TW. The language follows the app's resource language, with en-US as the fallback.

## Supplying your own strings

Set `TableViewLocalization.StringResolver` when your app needs a language the library does not ship, or its own wording for a string:

```csharp
using WinUI.TableView;

TableViewLocalization.StringResolver = key => key switch
{
    "SortAscending" => "Sort A to Z",
    "SortDescending" => "Sort Z to A",
    _ => MyAppResources.GetString("TableView_" + key), // null or "" keeps the library's value
};
```

Set it once at startup, before the first `TableView` is created.

- **Keys.** The resolver is asked by resource key: the `name` of each entry in `WinUI.TableView.resw`. `TableViewLocalization.Keys` lists every key the `TableView` asks for.
- **Null or empty.** Returning `null` or an empty string keeps the library's own value for that key.
- **Exceptions.** A resolver that throws is treated as returning `null`. These strings are read inside UI Automation calls, which must not fail.
- **`RowNumber`.** This key is a composite format with one placeholder, `{0}`, for the one-based row number, e.g. `"Row {0}"` (`"Zeile {0}"`). A value that is not a valid format (such as `"Row {1}"` or a stray `{`) falls back to the library's built-in value, so a bad translation never breaks a screen reader.

## Changing language while the app runs

The resolver is asked each time the `TableView` reads a string. Most strings are read once, when the UI that shows them is created: header and flyout menu labels, the filter flyout's search placeholder and `(Select All)`. After a language change, UI created from then on uses the new strings, while a table that is already built keeps the text it read. UI Automation names and control types are read on each request, so a screen reader picks up the new language straight away.

To show the new language in an existing table, create the table again (for example by navigating to its page again).
