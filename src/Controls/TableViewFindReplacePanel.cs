using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using System;
using System.Globalization;
using Windows.Foundation;
using WinUI.TableView.AutomationPeers;
using WinUI.TableView.Helpers;
using VirtualKey = Windows.System.VirtualKey;

namespace WinUI.TableView.Controls;

/// <summary>
/// Represents the panel a TableView shows over its rows to find and replace text in its cells.
/// </summary>
/// <remarks>
/// It opens as a find box with its buttons to move between matches. The search options are in its menu, and the
/// ones that are on show as buttons next to the box. Which ones are on is the TableView's state, not the panel's,
/// so every table keeps its own.
/// </remarks>
[TemplatePart(Name = FindBoxName, Type = typeof(TextBox))]
[TemplatePart(Name = ReplaceBoxName, Type = typeof(TextBox))]
[TemplatePart(Name = StatusTextName, Type = typeof(TextBlock))]
[TemplateVisualState(Name = StateHasResults, GroupName = GroupResults)]
[TemplateVisualState(Name = StateNoResults, GroupName = GroupResults)]
public partial class TableViewFindReplacePanel : Control
{
    private const string FindBoxName = "FindBox";
    private const string ReplaceBoxName = "ReplaceBox";
    private const string StatusTextName = "StatusText";
    private const string GroupResults = "ResultStates";
    private const string StateHasResults = "HasResults";
    private const string StateNoResults = "NoResults";
    private const int ScopeCount = 4;
    private static readonly TimeSpan _searchDelay = TimeSpan.FromMilliseconds(150);
    private static readonly string[] _scopeNames = ["AllCells", "CurrentColumn", "CurrentRow", "Selection"];

    private TextBox? _findBox;
    private TextBox? _replaceBox;
    private TextBlock? _statusText;
    private ToggleButton? _matchCaseButton;
    private ToggleButton? _matchWholeWordButton;
    private ToggleButton? _filterButton;
    private ButtonBase? _scopeButton;
    private ButtonBase? _previousButton;
    private ButtonBase? _nextButton;
    private ButtonBase? _closeButton;
    private ButtonBase? _replaceButton;
    private ButtonBase? _replaceAllButton;

    // Typed by what is used of them: Native AOT can hand back a base class for an element only XAML created.
    private FrameworkElement? _replaceRow;
    private FrameworkElement? _matchCaseMenuItem;
    private FrameworkElement? _matchWholeWordMenuItem;
    private FrameworkElement? _filterMenuItem;
    private FrameworkElement? _replaceMenuItem;
    private FrameworkElement? _replaceMenuSeparator;
    private readonly FrameworkElement?[] _scopeItems = new FrameworkElement?[ScopeCount * 2];
    private DispatcherQueueTimer? _searchTimer;
    private string? _message;

    // The table's texts as the panel last knew them. A box is only written when the table's text is not that:
    // while someone types, the box is ahead of the table, and writing the table's text back would undo the typing.
    private string _knownFindText = string.Empty;
    private string _knownReplaceText = string.Empty;
    private bool _focusFindBoxWhenLoaded;

    /// <summary>
    /// Initializes a new instance of the <see cref="TableViewFindReplacePanel"/> class.
    /// </summary>
    public TableViewFindReplacePanel()
    {
        DefaultStyleKey = typeof(TableViewFindReplacePanel);
        Unloaded += OnUnloaded;
    }

    /// <summary>
    /// Gets the TableView the panel searches.
    /// </summary>
    public TableView? TableView
    {
        get;
        internal set
        {
            field = value;
            UpdateState();
        }
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        DetachTemplateParts();

        _findBox = GetTemplateChild(FindBoxName) as TextBox;
        _replaceBox = GetTemplateChild(ReplaceBoxName) as TextBox;
        _statusText = GetTemplateChild(StatusTextName) as TextBlock;
        _knownFindText = string.Empty;
        _knownReplaceText = string.Empty;
        _replaceRow = GetTemplateChild("ReplaceRow") as FrameworkElement;
        _matchCaseButton = GetTemplateChild("MatchCaseButton") as ToggleButton;
        _matchWholeWordButton = GetTemplateChild("MatchWholeWordButton") as ToggleButton;
        _filterButton = GetTemplateChild("FilterButton") as ToggleButton;
        _scopeButton = GetTemplateChild("ScopeButton") as ButtonBase;
        _previousButton = GetTemplateChild("PreviousButton") as ButtonBase;
        _nextButton = GetTemplateChild("NextButton") as ButtonBase;
        _closeButton = GetTemplateChild("CloseButton") as ButtonBase;
        _replaceButton = GetTemplateChild("ReplaceButton") as ButtonBase;
        _replaceAllButton = GetTemplateChild("ReplaceAllButton") as ButtonBase;
        _matchCaseMenuItem = GetTemplateChild("MatchCaseMenuItem") as FrameworkElement;
        _matchWholeWordMenuItem = GetTemplateChild("MatchWholeWordMenuItem") as FrameworkElement;
        _filterMenuItem = GetTemplateChild("FilterMenuItem") as FrameworkElement;
        _replaceMenuItem = GetTemplateChild("ReplaceMenuItem") as FrameworkElement;
        _replaceMenuSeparator = GetTemplateChild("ReplaceMenuSeparator") as FrameworkElement;

        // The scope choices are offered twice: in the menu, and by the scope button on the bar.
        for (var index = 0; index < ScopeCount; index++)
        {
            _scopeItems[index] = GetTemplateChild($"Scope{_scopeNames[index]}Item") as FrameworkElement;
            _scopeItems[index + ScopeCount] = GetTemplateChild($"Scope{_scopeNames[index]}MenuItem") as FrameworkElement;
        }

        if (_findBox is not null)
        {
            _findBox.PlaceholderText = TableViewLocalizedStrings.FindPlaceholder;
            AutomationProperties.SetName(_findBox, TableViewLocalizedStrings.FindPlaceholder);
            _findBox.TextChanged += OnFindBoxTextChanged;
            _findBox.KeyDown += OnFindBoxKeyDown;
            _findBox.Loaded += OnFindBoxLoaded;
        }

        if (_replaceBox is not null)
        {
            _replaceBox.PlaceholderText = TableViewLocalizedStrings.FindReplacePlaceholder;
            AutomationProperties.SetName(_replaceBox, TableViewLocalizedStrings.FindReplacePlaceholder);
            _replaceBox.TextChanged += OnReplaceBoxTextChanged;
            _replaceBox.KeyDown += OnReplaceBoxKeyDown;
        }

        SetUpButton(_matchCaseButton, TableViewLocalizedStrings.FindMatchCase, OnMatchCaseClick);
        SetUpButton(_matchWholeWordButton, TableViewLocalizedStrings.FindMatchWholeWord, OnMatchWholeWordClick);
        SetUpButton(_filterButton, TableViewLocalizedStrings.FindFilterRows, OnFilterClick);
        SetUpButton(_scopeButton, TableViewLocalizedStrings.FindScope, null);
        SetUpButton(_previousButton, TableViewLocalizedStrings.FindPrevious, OnPreviousButtonClick);
        SetUpButton(_nextButton, TableViewLocalizedStrings.FindNext, OnNextButtonClick);
        SetUpButton(GetTemplateChild("MoreButton") as ButtonBase, TableViewLocalizedStrings.FindMoreOptions, null);
        SetUpButton(_closeButton, TableViewLocalizedStrings.FindClose, OnCloseButtonClick);
        SetUpButton(_replaceButton, null, OnReplaceButtonClick);
        SetUpButton(_replaceAllButton, null, OnReplaceAllButtonClick);

        SetUpMenuItem(_matchCaseMenuItem, TableViewLocalizedStrings.FindMatchCase, OnMatchCaseClick);
        SetUpMenuItem(_matchWholeWordMenuItem, TableViewLocalizedStrings.FindMatchWholeWord, OnMatchWholeWordClick);
        SetUpMenuItem(_filterMenuItem, TableViewLocalizedStrings.FindFilterRows, OnFilterClick);
        SetUpMenuItem(_replaceMenuItem, TableViewLocalizedStrings.FindReplaceOne, OnReplaceMenuItemClick);
        (GetTemplateChild("ScopeMenuItem") as FrameworkElement)?.SetValue(MenuFlyoutSubItem.TextProperty, TableViewLocalizedStrings.FindScope);

        for (var index = 0; index < _scopeItems.Length; index++)
        {
            SetUpMenuItem(_scopeItems[index], (TableViewFindScope)(index % ScopeCount) switch
            {
                TableViewFindScope.AllCells => TableViewLocalizedStrings.FindScopeAllCells,
                TableViewFindScope.CurrentColumn => TableViewLocalizedStrings.FindScopeCurrentColumn,
                TableViewFindScope.CurrentRow => TableViewLocalizedStrings.FindScopeCurrentRow,
                _ => TableViewLocalizedStrings.FindScopeSelection
            }, OnScopeItemClick);
        }

        _replaceButton?.Content = TableViewLocalizedStrings.FindReplaceOne;
        _replaceAllButton?.Content = TableViewLocalizedStrings.FindReplaceAll;

        AutomationProperties.SetName(this, TableViewLocalizedStrings.FindReplace);
        UpdateState();
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TableViewFindReplacePanelAutomationPeer(this);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        // The panel keeps one width whichever option buttons show, so the find box gives way to them, and it is
        // no wider than the table.
        var width = Math.Min(availableSize.Width, MaxWidth);

        if (double.IsInfinity(width))
        {
            return base.MeasureOverride(availableSize);
        }

        var desiredSize = base.MeasureOverride(new Size(width, availableSize.Height));

        return new Size(width, desiredSize.Height);
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!e.Handled && e.Key is VirtualKey.Escape)
        {
            TableView?.CloseFindReplace();
            e.Handled = true;
        }
    }

    /// <summary>
    /// Moves focus to the find box and selects its text, now or as soon as the box is there to take it.
    /// </summary>
    internal void FocusFindBox()
    {
        if (_findBox is { IsLoaded: true } && _findBox.Focus(FocusState.Programmatic))
        {
            _findBox.SelectAll();
            return;
        }

        // The panel has only just been shown: its template is applied, or its box made visible, by the next layout.
        _focusFindBoxWhenLoaded = true;
        DispatcherQueue?.TryEnqueue(DispatcherQueuePriority.Low, FocusFindBoxWhenReady);
    }

    /// <summary>
    /// Shows what the TableView's find and replace properties say.
    /// </summary>
    internal void UpdateState()
    {
        if (TableView is not { } tableView || _findBox is null)
        {
            return;
        }

        var findText = tableView.FindText ?? string.Empty;
        var replaceText = tableView.ReplaceText ?? string.Empty;
        var scope = tableView.FindScope;
        var canReplace = !tableView.IsReadOnly;
        var isReplaceShown = canReplace && tableView.IsReplaceExpanded;
        var canFilter = scope is TableViewFindScope.AllCells or TableViewFindScope.CurrentColumn;
        var isFiltering = canFilter && tableView.IsFindFilterEnabled;

        if (!string.Equals(_knownFindText, findText, StringComparison.Ordinal))
        {
            _knownFindText = findText;

            if (!string.Equals(_findBox.Text, findText, StringComparison.Ordinal))
            {
                _findBox.Text = findText;
            }
        }

        if (_replaceBox is not null && !string.Equals(_knownReplaceText, replaceText, StringComparison.Ordinal))
        {
            _knownReplaceText = replaceText;

            if (!string.Equals(_replaceBox.Text, replaceText, StringComparison.Ordinal))
            {
                _replaceBox.Text = replaceText;
            }
        }

        // An option that is on has its button on the bar; pressing the button turns it off again.
        ShowOptionButton(_matchCaseButton, tableView.FindMatchCase);
        ShowOptionButton(_matchWholeWordButton, tableView.FindMatchWholeWord);
        ShowOptionButton(_filterButton, isFiltering);
        _scopeButton?.Visibility = scope is TableViewFindScope.AllCells ? Visibility.Collapsed : Visibility.Visible;

        _matchCaseMenuItem?.SetValue(ToggleMenuFlyoutItem.IsCheckedProperty, tableView.FindMatchCase);
        _matchWholeWordMenuItem?.SetValue(ToggleMenuFlyoutItem.IsCheckedProperty, tableView.FindMatchWholeWord);
        _filterMenuItem?.SetValue(ToggleMenuFlyoutItem.IsCheckedProperty, isFiltering);
        _filterMenuItem?.SetValue(IsEnabledProperty, canFilter);
        _replaceMenuItem?.SetValue(ToggleMenuFlyoutItem.IsCheckedProperty, isReplaceShown);
        _replaceMenuItem?.Visibility = canReplace ? Visibility.Visible : Visibility.Collapsed;
        _replaceMenuSeparator?.Visibility = canReplace ? Visibility.Visible : Visibility.Collapsed;

        for (var index = 0; index < _scopeItems.Length; index++)
        {
            _scopeItems[index]?.SetValue(RadioMenuFlyoutItem.IsCheckedProperty, (int)scope == index % ScopeCount);
        }

        _replaceRow?.Visibility = isReplaceShown ? Visibility.Visible : Visibility.Collapsed;
        _replaceBox?.Visibility = isReplaceShown ? Visibility.Visible : Visibility.Collapsed;

        var canFind = tableView.CanFindNow();
        var canReplaceNow = !tableView.IsReplacingAll && tableView.CanReplaceNow();

        _previousButton?.IsEnabled = canFind;
        _nextButton?.IsEnabled = canFind;
        _replaceButton?.IsEnabled = canReplaceNow;
        _replaceAllButton?.IsEnabled = canReplaceNow;

        UpdateStatus(tableView, findText);
    }

    private static void ShowOptionButton(ToggleButton? button, bool isOn)
    {
        if (button is not null)
        {
            button.IsChecked = isOn;
            button.Visibility = isOn ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void UpdateStatus(TableView tableView, string findText)
    {
        if (_statusText is null)
        {
            return;
        }

        var count = tableView.FindMatchCount;
        var isComplete = tableView.IsFindCountComplete;
        var hasNoResults = false;
        string status;

        if (_message is not null)
        {
            status = _message;
        }
        else if (findText.Length is 0)
        {
            status = string.Empty;
        }
        else if (count is 0)
        {
            hasNoResults = isComplete;
            status = isComplete ? TableViewLocalizedStrings.FindNoResults : TableViewLocalizedStrings.FindSearching;
        }
        else
        {
            // A count still growing says so, since the final number is not known yet.
            var total = count.ToString("N0", CultureInfo.CurrentCulture) + (isComplete ? string.Empty : "+");

            status = tableView.CurrentFindMatchIndex is > 0 and var index
                ? string.Format(CultureInfo.CurrentCulture, TableViewLocalizedStrings.FindMatchIndexFormat, index.ToString("N0", CultureInfo.CurrentCulture), total)
                : string.Format(CultureInfo.CurrentCulture, TableViewLocalizedStrings.FindMatchCountFormat, total);
        }

        VisualStateManager.GoToState(this, hasNoResults ? StateNoResults : StateHasResults, false);

        if (!string.Equals(_statusText.Text, status, StringComparison.Ordinal))
        {
            _statusText.Text = status;

            // Announced once it is settled, rather than with every step of a count.
            if (isComplete && status.Length > 0)
            {
                FrameworkElementAutomationPeer.FromElement(_statusText)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            }
        }
    }

    private void FocusFindBoxWhenReady()
    {
        if (_focusFindBoxWhenLoaded && _findBox is { IsLoaded: true } && Visibility is Visibility.Visible)
        {
            _focusFindBoxWhenLoaded = false;

            if (_findBox.Focus(FocusState.Programmatic))
            {
                _findBox.SelectAll();
            }
        }
    }

    private void OnFindBoxLoaded(object sender, RoutedEventArgs e)
    {
        FocusFindBoxWhenReady();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _searchTimer?.Stop();
        _focusFindBoxWhenLoaded = false;
    }

    private void OnFindBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (TableView is not { } tableView || _findBox is null || string.Equals(tableView.FindText ?? string.Empty, _findBox.Text, StringComparison.Ordinal))
        {
            return;
        }

        _message = null;
        _focusFindBoxWhenLoaded = false; // typing has begun; selecting the text now would have the next key replace it
        _knownFindText = _findBox.Text;
        tableView.SetFindTextFromPanel(_knownFindText);

        // The match follows what is typed, a moment later so that fast typing searches once.
        if (_searchTimer is null)
        {
            _searchTimer = DispatcherQueue.CreateTimer();
            _searchTimer.Interval = _searchDelay;
            _searchTimer.IsRepeating = false;
            _searchTimer.Tick += OnSearchTimerTick;
        }

        _searchTimer.Stop();
        _searchTimer.Start();
    }

    private void OnSearchTimerTick(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();

        if (TableView is { IsFindReplaceOpen: true } tableView)
        {
            _ = tableView.FindAsTyped();
        }
    }

    private void OnFindBoxKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key is VirtualKey.Enter && TableView is { } tableView)
        {
            _searchTimer?.Stop();
            _message = null;
            _ = KeyboardHelper.IsShiftKeyDown() ? tableView.FindPrevious() : tableView.FindNext();
            e.Handled = true;
        }
    }

    private void OnReplaceBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (TableView is { } tableView && _replaceBox is not null && !string.Equals(tableView.ReplaceText ?? string.Empty, _replaceBox.Text, StringComparison.Ordinal))
        {
            _knownReplaceText = _replaceBox.Text;
            tableView.ReplaceText = _knownReplaceText;
        }
    }

    private void OnReplaceBoxKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key is VirtualKey.Enter)
        {
            if (KeyboardHelper.IsCtrlKeyDown())
            {
                ReplaceAll();
            }
            else
            {
                ReplaceOne();
            }

            e.Handled = true;
        }
    }

    // The option handlers serve both the menu item and the bar button of an option: either one flips it.

    private void OnMatchCaseClick(object sender, RoutedEventArgs e)
    {
        _message = null;
        TableView?.FindMatchCase = TableView.FindMatchCase is false;
    }

    private void OnMatchWholeWordClick(object sender, RoutedEventArgs e)
    {
        _message = null;
        TableView?.FindMatchWholeWord = TableView.FindMatchWholeWord is false;
    }

    private void OnFilterClick(object sender, RoutedEventArgs e)
    {
        _message = null;
        TableView?.IsFindFilterEnabled = TableView.IsFindFilterEnabled is false;
    }

    private void OnReplaceMenuItemClick(object sender, RoutedEventArgs e)
    {
        TableView?.IsReplaceExpanded = TableView.IsReplaceExpanded is false;
    }

    private void OnScopeItemClick(object sender, RoutedEventArgs e)
    {
        var index = Array.IndexOf(_scopeItems, sender as FrameworkElement);

        if (index >= 0)
        {
            _message = null;
            TableView?.FindScope = (TableViewFindScope)(index % ScopeCount);
        }
    }

    private void OnPreviousButtonClick(object sender, RoutedEventArgs e)
    {
        _searchTimer?.Stop();
        _message = null;
        _ = TableView?.FindPrevious();
    }

    private void OnNextButtonClick(object sender, RoutedEventArgs e)
    {
        _searchTimer?.Stop();
        _message = null;
        _ = TableView?.FindNext();
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        TableView?.CloseFindReplace();
    }

    private void OnReplaceButtonClick(object sender, RoutedEventArgs e)
    {
        ReplaceOne();
    }

    private void OnReplaceAllButtonClick(object sender, RoutedEventArgs e)
    {
        ReplaceAll();
    }

    private void ReplaceOne()
    {
        _searchTimer?.Stop();
        _message = null;
        _ = TableView?.Replace();
    }

    private async void ReplaceAll()
    {
        if (TableView is not { } tableView)
        {
            return;
        }

        _searchTimer?.Stop();

        try
        {
            var count = await tableView.ReplaceAll();

            _message = string.Format(CultureInfo.CurrentCulture, TableViewLocalizedStrings.FindReplacedFormat, count.ToString("N0", CultureInfo.CurrentCulture));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"TableView: replace all failed: {ex.Message}");
        }

        UpdateState();
    }

    private static void SetUpButton(ButtonBase? button, string? name, RoutedEventHandler? onClick)
    {
        if (button is null)
        {
            return;
        }

        if (name is not null)
        {
            AutomationProperties.SetName(button, name);
            ToolTipService.SetToolTip(button, name);
        }

        if (onClick is not null)
        {
            button.Click += onClick;
        }
    }

    private static void SetUpMenuItem(FrameworkElement? item, string text, RoutedEventHandler onClick)
    {
        item?.SetValue(MenuFlyoutItem.TextProperty, text);

        if (item is MenuFlyoutItem menuItem)
        {
            menuItem.Click += onClick;
        }
    }

    /// <summary>
    /// Lets go of the parts of a template that is being replaced.
    /// </summary>
    private void DetachTemplateParts()
    {
        if (_findBox is not null)
        {
            _findBox.TextChanged -= OnFindBoxTextChanged;
            _findBox.KeyDown -= OnFindBoxKeyDown;
            _findBox.Loaded -= OnFindBoxLoaded;
        }

        if (_replaceBox is not null)
        {
            _replaceBox.TextChanged -= OnReplaceBoxTextChanged;
            _replaceBox.KeyDown -= OnReplaceBoxKeyDown;
        }

        _matchCaseButton?.Click -= OnMatchCaseClick;
        _matchWholeWordButton?.Click -= OnMatchWholeWordClick;
        _filterButton?.Click -= OnFilterClick;
        _previousButton?.Click -= OnPreviousButtonClick;
        _nextButton?.Click -= OnNextButtonClick;
        _closeButton?.Click -= OnCloseButtonClick;
        _replaceButton?.Click -= OnReplaceButtonClick;
        _replaceAllButton?.Click -= OnReplaceAllButtonClick;
        (_matchCaseMenuItem as MenuFlyoutItem)?.Click -= OnMatchCaseClick;
        (_matchWholeWordMenuItem as MenuFlyoutItem)?.Click -= OnMatchWholeWordClick;
        (_filterMenuItem as MenuFlyoutItem)?.Click -= OnFilterClick;
        (_replaceMenuItem as MenuFlyoutItem)?.Click -= OnReplaceMenuItemClick;

        foreach (var item in _scopeItems)
        {
            (item as MenuFlyoutItem)?.Click -= OnScopeItemClick;
        }
    }
}
