using Microsoft.Windows.ApplicationModel.Resources;
using System;
using System.Globalization;

namespace WinUI.TableView;

/// <summary>
/// Provides localized string resources for the TableView.
/// </summary>
internal partial class TableViewLocalizedStrings
{
    private const string WinUI_TableView = "WinUI.TableView";
#if WINDOWS
    private static readonly ResourceManager _resourceManager = new(); 
#else
    private static readonly ResourceLoader _appResourceLoader = new(WinUI_TableView);
    private static readonly ResourceLoader _defaultResourceLoader = new($"{WinUI_TableView}/{WinUI_TableView}");
#endif

    static TableViewLocalizedStrings()
    {
        BlankFilterValue = GetValue(nameof(BlankFilterValue));
        Cancel = GetValue(nameof(Cancel));
        ClearFilter = GetValue(nameof(ClearFilter));
        ClearSorting = GetValue(nameof(ClearSorting));
        Copy = GetValue(nameof(Copy));
        CopyCommandDescription = GetValue(nameof(CopyCommandDescription));
        Paste = GetValue(nameof(Paste));
        PasteCommandDescription = GetValue(nameof(PasteCommandDescription));
        CopyWithHeaders = GetValue(nameof(CopyWithHeaders));
        CopyWithHeadersCommandDescription = GetValue(nameof(CopyWithHeadersCommandDescription));
        DatePickerPlaceholder = GetValue(nameof(DatePickerPlaceholder));
        DeselectAll = GetValue(nameof(DeselectAll));
        DeselectAllCommandDescription = GetValue(nameof(DeselectAllCommandDescription));
        ExportAll = GetValue(nameof(ExportAll));
        ExportSelected = GetValue(nameof(ExportSelected));
        Ok = GetValue(nameof(Ok));
        SearchBoxPlaceholder = GetValue(nameof(SearchBoxPlaceholder));
        SelectAll = GetValue(nameof(SelectAll));
        SelectAllCommandDescription = GetValue(nameof(SelectAllCommandDescription));
        SelectAllParenthesized = GetValue(nameof(SelectAllParenthesized));
        SortAscending = GetValue(nameof(SortAscending));
        SortDescending = GetValue(nameof(SortDescending));
        TimePickerPlaceholder = GetValue(nameof(TimePickerPlaceholder));
        Filtered = GetValue(nameof(Filtered));
        Group = GetValue(nameof(Group));
        Ungroup = GetValue(nameof(Ungroup));
        UngroupAll = GetValue(nameof(UngroupAll));
        SortGroupsByCount = GetValue(nameof(SortGroupsByCount));
        SortGroupsByValue = GetValue(nameof(SortGroupsByValue));
        TableViewControlType = GetValue(nameof(TableViewControlType));
        ColumnHeaderControlType = GetValue(nameof(ColumnHeaderControlType));
        RowHeaderControlType = GetValue(nameof(RowHeaderControlType));
        CellControlType = GetValue(nameof(CellControlType));
        RowNumber = GetValue(nameof(RowNumber));
        Row = GetValue(nameof(Row));
        FindReplace = GetValue(nameof(FindReplace));
        FindPlaceholder = GetValue(nameof(FindPlaceholder));
        FindReplacePlaceholder = GetValue(nameof(FindReplacePlaceholder));
        FindMatchCase = GetValue(nameof(FindMatchCase));
        FindMatchWholeWord = GetValue(nameof(FindMatchWholeWord));
        FindNext = GetValue(nameof(FindNext));
        FindPrevious = GetValue(nameof(FindPrevious));
        FindReplaceOne = GetValue(nameof(FindReplaceOne));
        FindReplaceAll = GetValue(nameof(FindReplaceAll));
        FindNoResults = GetValue(nameof(FindNoResults));
        FindSearching = GetValue(nameof(FindSearching));
        FindMatchIndexFormat = GetValue(nameof(FindMatchIndexFormat));
        FindMatchCountFormat = GetValue(nameof(FindMatchCountFormat));
        FindReplacedFormat = GetValue(nameof(FindReplacedFormat));
        FindClose = GetValue(nameof(FindClose));
        FindMoreOptions = GetValue(nameof(FindMoreOptions));
        FindScope = GetValue(nameof(FindScope));
        FindScopeAllCells = GetValue(nameof(FindScopeAllCells));
        FindScopeCurrentColumn = GetValue(nameof(FindScopeCurrentColumn));
        FindScopeSelection = GetValue(nameof(FindScopeSelection));
        FindScopeCurrentRow = GetValue(nameof(FindScopeCurrentRow));
        FindFilterRows = GetValue(nameof(FindFilterRows));
    }

    private static string GetValue(string name)
    {
#if WINDOWS
        var value = _resourceManager.MainResourceMap.TryGetValue($"{WinUI_TableView}/{name}");
        value ??= _resourceManager.MainResourceMap.GetValue($"{WinUI_TableView}/{WinUI_TableView}/{name}");

        return value.ValueAsString; 
#else
        if (_appResourceLoader.GetString(name) is { Length: > 0 } appValue)
        {
            return appValue;
        }
        else if (_defaultResourceLoader.GetString(name) is { Length: > 0 } defaultValue)
        {
            return defaultValue;
        }
        else
        {
            throw new InvalidOperationException("Should not happen.");
        }
#endif
    }

    public static string BlankFilterValue { get; set; }
    public static string Cancel { get; set; }
    public static string ClearFilter { get; set; }
    public static string ClearSorting { get; set; }
    public static string Copy { get; set; }
    public static string CopyCommandDescription { get; set; }
    public static string Paste { get; set; }
    public static string PasteCommandDescription { get; set; }
    public static string CopyWithHeaders { get; set; }
    public static string CopyWithHeadersCommandDescription { get; set; }
    public static string DatePickerPlaceholder { get; set; }
    public static string DeselectAll { get; set; }
    public static string DeselectAllCommandDescription { get; set; }
    public static string ExportAll { get; set; }
    public static string ExportSelected { get; set; }
    public static string Ok { get; set; }
    public static string SearchBoxPlaceholder { get; set; }
    public static string SelectAll { get; set; }
    public static string SelectAllCommandDescription { get; set; }
    public static string SelectAllParenthesized { get; set; }
    public static string SortAscending { get; set; }
    public static string SortDescending { get; set; }
    public static string TimePickerPlaceholder { get; set; }
    public static string Filtered { get; set; }
    public static string Group { get; set; }
    public static string Ungroup { get; set; }
    public static string UngroupAll { get; set; }
    public static string SortGroupsByCount { get; set; }
    public static string SortGroupsByValue { get; set; }
    public static string TableViewControlType { get; set; }
    public static string ColumnHeaderControlType { get; set; }
    public static string RowHeaderControlType { get; set; }
    public static string CellControlType { get; set; }
    public static string RowNumber { get; set; }
    public static string Row { get; set; }
    public static string FindReplace { get; set; }
    public static string FindPlaceholder { get; set; }
    public static string FindReplacePlaceholder { get; set; }
    public static string FindMatchCase { get; set; }
    public static string FindMatchWholeWord { get; set; }
    public static string FindNext { get; set; }
    public static string FindPrevious { get; set; }
    public static string FindReplaceOne { get; set; }
    public static string FindReplaceAll { get; set; }
    public static string FindNoResults { get; set; }
    public static string FindSearching { get; set; }
    public static string FindMatchIndexFormat { get; set; }
    public static string FindMatchCountFormat { get; set; }
    public static string FindReplacedFormat { get; set; }
    public static string FindClose { get; set; }
    public static string FindMoreOptions { get; set; }
    public static string FindScope { get; set; }
    public static string FindScopeAllCells { get; set; }
    public static string FindScopeCurrentColumn { get; set; }
    public static string FindScopeSelection { get; set; }
    public static string FindScopeCurrentRow { get; set; }
    public static string FindFilterRows { get; set; }

    /// <summary>
    /// Formats the UI Automation name of a row from its one-based number, e.g. "Row 3".
    /// </summary>
    /// <remarks>
    /// An application can override <see cref="RowNumber"/> with its own resource, and a translation
    /// without a valid <c>{0}</c> (e.g. <c>"Row {1}"</c> or a stray <c>{</c>) must not make a UI
    /// Automation call throw. Such a format falls back to the library's built-in value.
    /// </remarks>
    public static string FormatRowNumber(int oneBasedRowNumber)
    {
        return TryFormat(RowNumber, oneBasedRowNumber)
            ?? TryFormat(GetBuiltInValue(nameof(RowNumber)), oneBasedRowNumber)
            ?? $"Row {oneBasedRowNumber.ToString(CultureInfo.CurrentCulture)}";
    }

    private static string? TryFormat(string? format, int oneBasedRowNumber)
    {
        if (string.IsNullOrEmpty(format))
        {
            return null;
        }

        try
        {
            return string.Format(CultureInfo.CurrentCulture, format, oneBasedRowNumber);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// The library's own value for <paramref name="name"/>, skipping any override in the application's resources.
    /// </summary>
    private static string? GetBuiltInValue(string name)
    {
        try
        {
#if WINDOWS
            return _resourceManager.MainResourceMap.TryGetValue($"{WinUI_TableView}/{WinUI_TableView}/{name}")?.ValueAsString;
#else
            return _defaultResourceLoader.GetString(name);
#endif
        }
        catch (Exception)
        {
            return null;
        }
    }
}
