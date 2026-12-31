using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using VirtualKey = Windows.System.VirtualKey;
using WinUI.TableView.Controls;
using WinUI.TableView.Extensions;

namespace WinUI.TableView;

/// <summary>
/// Partial class for TableView that contains find and replace.
/// </summary>
public partial class TableView
{
    private static readonly TimeSpan _findItemChangeDelay = TimeSpan.FromMilliseconds(500);

    private TableViewFindReplacePanel? _findReplacePanel;
    private TableViewFindEngine? _findEngine;
    private TableViewCellSlot? _currentFindMatch;
    private DispatcherQueueTimer? _findItemChangeTimer;
    private int _findNavigationId;
    private int _findMatchCount;
    private int _currentFindMatchIndex;
    private bool _isFindOpen;

    // What the find properties say, kept in fields: they are read on every change of the rows and on every key.
    private string? _findText;
    private bool _findMatchCase;
    private bool _findMatchWholeWord;
    private TableViewFindScope _findScope;
    private bool _canFindReplace = true;
    private bool _isFindFilterEnabled;
    private bool _isFindTextFromPanel;
    private TableViewColumn? _findColumn;
    private object? _findRowItem;
    private bool _isFindRowStale;
    private FilterDescription? _findFilter;
    private FindFilterState? _findFilterState;
    private bool _isFindRefreshQueued;
    private bool _isShowingFindMatch;
    private bool _keepFocusOnCurrentCellChange;

    /// <summary>
    /// Opens the find panel and moves focus to its find box.
    /// </summary>
    public void ShowFind()
    {
        OpenFindReplace(showReplace: false);
    }

    /// <summary>
    /// Opens the find panel with its replace row shown and moves focus to its find box.
    /// </summary>
    /// <remarks>The replace row is not shown while the table is read-only.</remarks>
    public void ShowReplace()
    {
        OpenFindReplace(showReplace: true);
    }

    /// <summary>
    /// Closes the find panel and clears the highlighted matches.
    /// </summary>
    public void CloseFindReplace()
    {
        IsFindReplaceOpen = false;
    }

    /// <summary>
    /// Moves to the next cell matching <see cref="FindText"/>, wrapping around to the first one after the last.
    /// </summary>
    /// <returns><see langword="true"/> if a match was found; otherwise, <see langword="false"/>.</returns>
    public Task<bool> FindNext()
    {
        return GoToFindMatchAsync(forward: true, includeStart: false);
    }

    /// <summary>
    /// Moves to the previous cell matching <see cref="FindText"/>, wrapping around to the last one before the first.
    /// </summary>
    /// <returns><see langword="true"/> if a match was found; otherwise, <see langword="false"/>.</returns>
    public Task<bool> FindPrevious()
    {
        return GoToFindMatchAsync(forward: false, includeStart: false);
    }

    /// <summary>
    /// Replaces the matches in the current match's cell with <see cref="ReplaceText"/> and moves to the next match.
    /// When there is no current match yet, only moves to the first one.
    /// </summary>
    /// <returns><see langword="true"/> if a cell was changed; otherwise, <see langword="false"/>.</returns>
    public async Task<bool> Replace()
    {
        if (!CanReplaceNow() || IsReplacingAll)
        {
            return false;
        }

        var engine = SyncFindEngine();
        var replaced = false;

        if (_currentFindMatch is { } match && match.IsValid(this))
        {
            replaced = ReplaceInCell(_collectionView[match.Row], Columns.VisibleColumns[match.Column], engine, ReplaceText);

            if (replaced)
            {
                // The cell may still match, or have moved; either way the count is no longer right.
                InvalidateFind(keepCurrentMatch: true);
            }

            await GoToFindMatchAsync(forward: true, includeStart: false);
        }
        else
        {
            await GoToFindMatchAsync(forward: true, includeStart: true);
        }

        return replaced;
    }

    /// <summary>
    /// Replaces the matches in every cell in scope with <see cref="ReplaceText"/>.
    /// </summary>
    /// <returns>The number of cells that were changed.</returns>
    /// <remarks>
    /// Cells in read-only columns, and cells whose column cannot turn the new text into a value, are left as they are.
    /// </remarks>
    public async Task<int> ReplaceAll()
    {
        if (!CanReplaceNow() || IsReplacingAll)
        {
            return 0;
        }

        var engine = SyncFindEngine();
        var version = engine.Version;
        var columns = Columns.VisibleColumns;
        var selectionOnly = _findScope is TableViewFindScope.Selection;
        var scopeRow = engine.ScopeRow;
        var isViewOnly = selectionOnly || scopeRow >= 0;

        // Rows inside collapsed groups are replaced too; they are not in the view, so a selection has none of them.
        var itemCount = isViewOnly ? _collectionView.Count : _collectionView.ShapedCount;
        var canSkipBlocks = isViewOnly || !IsGrouped;

        if (scopeRow >= 0)
        {
            itemCount = Math.Min(itemCount, scopeRow + 1);
        }
        var allowLiveShaping = _collectionView.AllowLiveShaping;
        var count = 0;

        IsReplacingAll = true;
        UpdateFindReplacePanel();

        // As with a paste, rows stay where they are while their values change, and the view is refreshed once at the end.
        _collectionView.AllowLiveShaping = false;

        try
        {
            for (var index = Math.Max(0, scopeRow); index < itemCount;)
            {
                var deadline = Stopwatch.GetTimestamp() + (Stopwatch.Frequency / 100);

                // Read once per slice, not per cell: reading a dependency property costs more than replacing a cell.
                var replaceText = ReplaceText;

                do
                {
                    if (canSkipBlocks && scopeRow < 0 && engine.IsBlockWithoutMatches(index))
                    {
                        index += TableViewFindEngine.BlockSize;
                        continue;
                    }

                    var item = isViewOnly ? _collectionView[index] : _collectionView.GetShapedItem(index);

                    for (var column = engine.FirstColumn; column <= engine.LastColumn; column++)
                    {
                        if ((!selectionOnly || IsInFindSelection(index, column)) && ReplaceInCell(item, columns[column], engine, replaceText))
                        {
                            count++;
                        }
                    }

                    index++;
                }
                while (index < itemCount && ((index & 15) is not 0 || Stopwatch.GetTimestamp() < deadline));

                if (index < itemCount)
                {
                    await engine.YieldAsync();

                    // The rows or the criteria changed under the replace; what is done stays done.
                    if (engine.Version != version)
                    {
                        break;
                    }
                }
            }
        }
        finally
        {
            _collectionView.AllowLiveShaping = allowLiveShaping;
            IsReplacingAll = false;
        }

        if (count > 0 && (SortDescriptions.Count > 0 || FilterDescriptions.Count > 0 || IsGrouped))
        {
            RefreshView();
        }

        InvalidateFind();
        UpdateFindReplacePanel();

        return count;
    }

    /// <summary>
    /// Gets the find panel while it is open.
    /// </summary>
    internal TableViewFindReplacePanel? OpenFindReplacePanel => _isFindOpen ? _findReplacePanel : null;

    /// <summary>
    /// Gets a value indicating whether a <see cref="ReplaceAll"/> is under way.
    /// </summary>
    internal bool IsReplacingAll { get; private set; }

    /// <summary>
    /// Gets a value indicating whether every match has been counted, so <see cref="FindMatchCount"/> is final.
    /// </summary>
    internal bool IsFindCountComplete => _findEngine?.IsCountComplete is not false;

    /// <summary>
    /// Counts the matches of the current criteria, if that is not done or under way already.
    /// </summary>
    /// <returns>A task that completes when the count does.</returns>
    internal async Task CountFindMatchesAsync()
    {
        UpdateFindFilter();
        await SyncFindEngine().EnsureCountAsync();
        UpdateFindMatchNumbers();
    }

    /// <summary>
    /// Gets the number of rows and group headers find and replace walks through.
    /// </summary>
    internal int FindVisualRowCount => _visualRows?.Count ?? _collectionView.Count;

    /// <summary>
    /// Gets the group whose header is at a visual index, or <see langword="null"/> for a data row.
    /// </summary>
    internal TableViewGroupInfo? GetGroupHeaderAt(int visualIndex) => _visualRows?.GetGroupHeader(visualIndex);

    /// <summary>
    /// Determines whether a cell is selected, by itself or with its row.
    /// </summary>
    internal bool IsInFindSelection(int row, int column)
    {
        if (_rowSelection.Contains(row))
        {
            return true;
        }

        foreach (var range in SelectedCellRanges)
        {
            if (range.Contains(row, column))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Determines whether find can run: it is allowed, and there is something to search.
    /// </summary>
    internal bool CanFindNow()
    {
        return _canFindReplace && !string.IsNullOrEmpty(_findText) && Columns.VisibleColumns.Count > 0 && _collectionView.ShapedCount > 0;
    }

    /// <summary>
    /// Determines whether replace can run.
    /// </summary>
    internal bool CanReplaceNow()
    {
        return !IsReadOnly && !IsEditing && CanFindNow();
    }

    /// <summary>
    /// Gets how a cell shows in the current search.
    /// </summary>
    internal TableViewFindCellState GetFindCellState(TableViewCell cell)
    {
        if (!_isFindOpen || _findEngine is not { HasCriteria: true } engine || cell.Column is not { } column || cell.Row is not { } row)
        {
            return TableViewFindCellState.None;
        }

        var slot = cell.Slot;

        if (!engine.IsMatchAt(slot.Row, slot.Column, row.Content, column))
        {
            return TableViewFindCellState.None;
        }

        return slot == _currentFindMatch ? TableViewFindCellState.CurrentMatch : TableViewFindCellState.Match;
    }

    /// <summary>
    /// Handles the shortcut keys of find and replace.
    /// </summary>
    internal bool HandleFindShortcutKeys(bool shiftKey, bool ctrlKey, VirtualKey key)
    {
        if (!_canFindReplace)
        {
            return false;
        }

        switch (key)
        {
            case VirtualKey.F when ctrlKey && !shiftKey:
                ShowFind();
                return true;

            case VirtualKey.H when ctrlKey && !shiftKey:
                ShowReplace();
                return true;

            case VirtualKey.F3 when !ctrlKey:
                _ = shiftKey ? FindPrevious() : FindNext();
                return true;

            case VirtualKey.Escape when _isFindOpen && !IsEditing:
                CloseFindReplace();
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Sets <see cref="FindText"/> to what is being typed in the find panel. The rows are filtered by it when the
    /// typing pauses (see <see cref="FindAsTyped"/>) rather than with every key.
    /// </summary>
    internal void SetFindTextFromPanel(string text)
    {
        _isFindTextFromPanel = true;

        try
        {
            FindText = text;
        }
        finally
        {
            _isFindTextFromPanel = false;
        }
    }

    /// <summary>
    /// Follows what was typed in the find panel: filters the rows by it if that is on, and moves to the first match
    /// at or after the current cell.
    /// </summary>
    internal Task<bool> FindAsTyped()
    {
        UpdateFindFilter();

        return GoToFindMatchAsync(forward: true, includeStart: true);
    }

    /// <summary>
    /// Brings the filter that shows only the rows with a match up to date with the find properties.
    /// </summary>
    internal void UpdateFindFilter()
    {
        // A selection does not outlive a change of the rows, so there is nothing of it left to filter by, and one
        // row is not something to filter the rows down to.
        var isWanted = _isFindOpen && _canFindReplace && _isFindFilterEnabled && !string.IsNullOrEmpty(_findText)
            && _findScope is TableViewFindScope.AllCells or TableViewFindScope.CurrentColumn;

        if (_findScope is TableViewFindScope.CurrentColumn)
        {
            SyncFindEngine(force: true); // takes note of the current cell's column
        }

        var state = isWanted
            ? new FindFilterState(_findText!, _findMatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase, _findMatchWholeWord, _findColumn)
            : null;
        var isApplied = _findFilter is not null && FilterDescriptions.Contains(_findFilter);

        if (state == _findFilterState && isApplied == isWanted)
        {
            return;
        }

        // One rebuild of the view for the change, rather than a row added or removed at a time.
        using (_collectionView.DeferRefresh())
        {
            _findFilterState = state;

            if (isWanted && !isApplied)
            {
                FilterDescriptions.Add(_findFilter ??= new FilterDescription(null, IsShownByFindFilter));
            }
            else if (!isWanted && isApplied)
            {
                FilterDescriptions.Remove(_findFilter!);
            }
        }
    }

    private bool IsShownByFindFilter(object? item)
    {
        if (_findFilterState is not { } state || item is null)
        {
            return true;
        }

        if (state.Column is { } column)
        {
            return state.IsMatch(item, column);
        }

        var columns = Columns.VisibleColumns;

        for (var index = 0; index < columns.Count; index++)
        {
            if (state.IsMatch(item, columns[index]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// What the rows are filtered by: a copy of the find properties, so the filter changes only when it is told to.
    /// </summary>
    private sealed record FindFilterState(string Text, StringComparison Comparison, bool WholeWord, TableViewColumn? Column)
    {
        public bool IsMatch(object item, TableViewColumn column)
        {
            return TableViewFindEngine.GetText(item, column) is { } text && TableViewFindText.IndexOf(text, Text, 0, Comparison, WholeWord) >= 0;
        }
    }

    /// <summary>
    /// Brings the engine up to date with a change to what is searched for or what is searched, and schedules the
    /// count and the highlighted cells to follow.
    /// </summary>
    internal void InvalidateFind(bool keepCurrentMatch = false)
    {
        // A table that has not searched yet has nothing to bring up to date.
        if (_findEngine is null && !_isFindOpen)
        {
            return;
        }

        SyncFindEngine(force: true);

        if (!keepCurrentMatch)
        {
            _currentFindMatch = null;
        }

        SetFindMatchNumbers(0, 0);
        QueueFindRefresh();
    }

    /// <summary>
    /// Brings find up to date some time after an item's property changed, since a source that updates
    /// continuously would otherwise restart the count with every change.
    /// </summary>
    private void InvalidateFindAfterItemChange()
    {
        if (!_isFindOpen || _findEngine is not { HasCriteria: true } || IsReplacingAll)
        {
            return;
        }

        if (_findItemChangeTimer is null)
        {
            _findItemChangeTimer = DispatcherQueue.CreateTimer();
            _findItemChangeTimer.Interval = _findItemChangeDelay;
            _findItemChangeTimer.IsRepeating = false;
            _findItemChangeTimer.Tick += OnFindItemChangeTimerTick;
        }

        if (!_findItemChangeTimer.IsRunning)
        {
            _findItemChangeTimer.Start();
        }
    }

    private void OnFindItemChangeTimerTick(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();
        InvalidateFind(keepCurrentMatch: true);
    }

    /// <summary>
    /// Stops what find has under way and lets go of its timer, for a table that is being unloaded.
    /// </summary>
    private void SuspendFind()
    {
        _findNavigationId++;

        if (_findItemChangeTimer is not null)
        {
            _findItemChangeTimer.Stop();
            _findItemChangeTimer.Tick -= OnFindItemChangeTimerTick;
            _findItemChangeTimer = null;
        }

        _findEngine?.Reset(null, false, false, TableViewFindScope.AllCells, -1);
        _currentFindMatch = null;
        SetFindMatchNumbers(0, 0);
    }

    /// <summary>
    /// Follows the current cell: a search of its column moves to the column it is in now, and a match the user
    /// has moved away from is no longer the current match.
    /// </summary>
    private void OnCurrentCellChangedForFind(TableViewCellSlot? oldSlot, TableViewCellSlot? newSlot)
    {
        // While a match is being shown the current cell is on its way to it, possibly by way of none at all.
        if (_findEngine is null || _isShowingFindMatch)
        {
            return;
        }

        var isCurrentMatch = newSlot is not null && newSlot == _currentFindMatch;

        if ((oldSlot?.Column != newSlot?.Column && _findScope is TableViewFindScope.CurrentColumn)
            || (oldSlot?.Row != newSlot?.Row && _findScope is TableViewFindScope.CurrentRow && newSlot is not null))
        {
            InvalidateFind(keepCurrentMatch: isCurrentMatch);
        }
        else if (_currentFindMatch is not null && !isCurrentMatch)
        {
            _currentFindMatch = null;
            QueueFindRefresh();
        }
    }

    private void OnSelectionChangedForFind()
    {
        if (_findEngine is not null && _findScope is TableViewFindScope.Selection)
        {
            InvalidateFind(keepCurrentMatch: true);
        }
    }

    private void QueueFindRefresh()
    {
        if (!_isFindRefreshQueued)
        {
            _isFindRefreshQueued = DispatcherQueue?.TryEnqueue(RefreshFind) is true;
        }
    }

    private void OpenFindReplace(bool showReplace)
    {
        if (!_canFindReplace)
        {
            return;
        }

        if (showReplace)
        {
            IsReplaceExpanded = !IsReadOnly;
        }
        else if (!IsFindReplaceOpen)
        {
            IsReplaceExpanded = false;
        }

        IsFindReplaceOpen = true;
        _findReplacePanel?.FocusFindBox();
    }

    /// <summary>
    /// Handles changes to the IsFindReplaceOpen property.
    /// </summary>
    private void OnIsFindReplaceOpenChanged(bool isOpen)
    {
        if (isOpen && !_canFindReplace)
        {
            IsFindReplaceOpen = false;
            return;
        }

        _isFindOpen = isOpen;

        var hadFocus = !isOpen && IsFocusInFindReplacePanel();

        _findReplacePanel?.Visibility = isOpen ? Visibility.Visible : Visibility.Collapsed;
        UpdateFindFilter();

        // The panel comes and goes among the table's automation children.
        FrameworkElementAutomationPeer.FromElement(this)?.RaiseAutomationEvent(AutomationEvents.StructureChanged);
        _findNavigationId++;
        InvalidateFind();

        if (hadFocus)
        {
            // Focus goes back to where the search left off rather than to whatever comes after the panel.
            if (CurrentCellSlot is { } slot && GetCellFromSlot(slot) is { } cell)
            {
                cell.Focus(FocusState.Programmatic);
            }
            else
            {
                Focus(FocusState.Programmatic);
            }
        }
    }

    /// <summary>
    /// Determines whether an element is inside the find panel.
    /// </summary>
    internal bool IsInFindReplacePanel(DependencyObject? element)
    {
        if (_findReplacePanel is null)
        {
            return false;
        }

        while (element is not null && !ReferenceEquals(element, this))
        {
            if (ReferenceEquals(element, _findReplacePanel))
            {
                return true;
            }

            element = VisualTreeHelper.GetParent(element);
        }

        return false;
    }

    /// <summary>
    /// Gets a value indicating whether keyboard focus is in the open find panel, where it stays: a cell that
    /// becomes the current cell while someone types there does not take it.
    /// </summary>
    internal bool KeepsFocusInFindPanel => _isFindOpen && IsFocusInFindReplacePanel();

    private bool IsFocusInFindReplacePanel()
    {
        return _findReplacePanel is { Visibility: Visibility.Visible }
            && XamlRoot is { } xamlRoot
            && IsInFindReplacePanel(FocusManager.GetFocusedElement(xamlRoot) as DependencyObject);
    }

    private TableViewFindEngine SyncFindEngine(bool force = false, int knownRow = -1)
    {
        if (_findEngine is null)
        {
            _findEngine = new TableViewFindEngine(this, _collectionView) { CountChanged = OnFindCountChanged };
            force = true;
        }

        if (force)
        {
            var currentColumn = -1;

            if (_findScope is TableViewFindScope.CurrentColumn)
            {
                var visibleColumns = Columns.VisibleColumns;

                // The column is remembered, so the search keeps to it when a change of the rows clears the current cell.
                if (CurrentCellSlot is { } current && current.Column >= 0 && current.Column < visibleColumns.Count)
                {
                    _findColumn = visibleColumns[current.Column];
                }

                currentColumn = _findColumn is null ? -1 : visibleColumns.IndexOf(_findColumn);
            }
            else
            {
                _findColumn = null;
            }

            var currentRow = -1;

            if (_findScope is TableViewFindScope.CurrentRow)
            {
                // The row's item is remembered like the column. Where it went after a change of the rows is looked
                // up once the changes are over (see RefreshFind), not with each of them.
                if (CurrentCellSlot is { } current && current.IsValidRow(this))
                {
                    currentRow = current.Row;
                    _findRowItem = _collectionView[currentRow];
                    _isFindRowStale = false;
                }
                else if (knownRow >= 0)
                {
                    currentRow = knownRow;
                }
                else
                {
                    _isFindRowStale = _findRowItem is not null;
                }
            }
            else
            {
                _findRowItem = null;
                _isFindRowStale = false;
            }

            _findEngine.Reset(_canFindReplace ? _findText : null, _findMatchCase, _findMatchWholeWord, _findScope, currentColumn, currentRow);
        }

        return _findEngine;
    }

    private void RefreshFind()
    {
        _isFindRefreshQueued = false;

        if (_isFindRowStale)
        {
            _isFindRowStale = false;

            if (_collectionView.IndexOf(_findRowItem) is >= 0 and var row)
            {
                SyncFindEngine(force: true, knownRow: row);
            }
            else
            {
                _findRowItem = null; // the row is gone, and with it the scope
            }
        }

        if (_isFindOpen && IsLoaded)
        {
            _ = _findEngine?.EnsureCountAsync();
        }

        RefreshFindVisuals();
        UpdateFindMatchNumbers();
    }

    private void OnFindCountChanged()
    {
        UpdateFindMatchNumbers();
    }

    private void UpdateFindMatchNumbers()
    {
        if (_isFindOpen && _findEngine is { } engine)
        {
            SetFindMatchNumbers(engine.MatchCount, _currentFindMatch is { } match ? engine.CountMatchesBefore(match.Row, match.Column) + 1 : 0);
        }
        else
        {
            SetFindMatchNumbers(0, 0);
        }

        UpdateFindReplacePanel();
    }

    private void SetFindMatchNumbers(int count, int index)
    {
        // The fields spare a property read per change of the view while nothing is being searched for.
        if (_findMatchCount != count)
        {
            _findMatchCount = count;
            FindMatchCount = count;
        }

        if (_currentFindMatchIndex != index)
        {
            _currentFindMatchIndex = index;
            CurrentFindMatchIndex = index;
        }
    }

    private void UpdateFindReplacePanel()
    {
        _findReplacePanel?.UpdateState();
    }

    /// <summary>
    /// Brings the highlight of every realized cell up to date.
    /// </summary>
    private void RefreshFindVisuals()
    {
        foreach (var row in _rows)
        {
            row.ApplyFindStates();
        }
    }

    private async Task<bool> GoToFindMatchAsync(bool forward, bool includeStart)
    {
        var navigation = ++_findNavigationId;

        if (!CanFindNow())
        {
            return false;
        }

        var engine = SyncFindEngine();
        var visualIndex = -1;
        var column = -1;

        if ((_currentFindMatch ?? CurrentCellSlot) is { } origin && origin.IsValid(this))
        {
            visualIndex = GetVisualIndexFromItemIndex(origin.Row);
            column = includeStart ? origin.Column : origin.Column + (forward ? 1 : -1);
        }

        // Each pass either ends the search or expands one collapsed group, so there are no more passes than groups.
        for (var pass = 0; pass <= _collectionView.ShapedCount; pass++)
        {
            var hit = await engine.SearchAsync(visualIndex, column, forward, () => navigation != _findNavigationId);

            switch (hit.Kind)
            {
                case TableViewFindHitKind.Cell:
                    ShowFindMatch(new TableViewCellSlot(hit.Row, hit.Column));
                    return true;

                case TableViewFindHitKind.CollapsedGroup when GetGroupHeaderAt(hit.VisualIndex) is { } group:
                    // Expanding rebuilds the view. The header stays where it is, and the search goes on from it
                    // into the rows it has now, or from behind those rows when searching backwards.
                    var visualCount = FindVisualRowCount;
                    group.IsExpanded = true;
                    SyncFindEngine(force: true);
                    (visualIndex, column) = forward
                        ? (hit.VisualIndex + 1, engine.FirstColumn)
                        : (hit.VisualIndex + (FindVisualRowCount - visualCount), engine.LastColumn);
                    continue;

                case TableViewFindHitKind.None:
                    if (_currentFindMatch is not null)
                    {
                        _currentFindMatch = null;
                        RefreshFindVisuals();
                    }

                    UpdateFindMatchNumbers();
                    return false;

                default:
                    return false;
            }
        }

        return false;
    }

    /// <summary>
    /// Makes a match the current match: the current cell, scrolled into view and highlighted.
    /// </summary>
    private void ShowFindMatch(TableViewCellSlot slot)
    {
        var previousCurrentCell = CurrentCellSlot;

        _currentFindMatch = slot;

        // Typing in the find box moves the current cell with every match; focus stays in the box.
        _keepFocusOnCurrentCellChange = IsFocusInFindReplacePanel();
        _isShowingFindMatch = true;

        try
        {
            // Only the current cell moves. The selection stays as it is: it can be what is being searched.
            CurrentCellSlot = slot;
        }
        finally
        {
            _keepFocusOnCurrentCellChange = false;
            _isShowingFindMatch = false;
        }

        if (_findScope is TableViewFindScope.CurrentColumn && previousCurrentCell?.Column != slot.Column)
        {
            InvalidateFind(keepCurrentMatch: true); // the column searched is the one the match is in
        }

        if (previousCurrentCell == slot)
        {
            _ = ScrollCellIntoView(slot);
        }

        RefreshFindVisuals();
        UpdateFindMatchNumbers();
    }

    /// <summary>
    /// Replaces the matches in the text of one cell and writes the result back to its item.
    /// </summary>
    private bool ReplaceInCell(object? item, TableViewColumn column, TableViewFindEngine engine, string? replaceText)
    {
        if (item is null || column.IsReadOnly || column is TableViewTemplateColumn { EditingTemplate: null, EditingTemplateSelector: null })
        {
            return false;
        }

        if (TableViewFindEngine.GetText(item, column) is not { } oldText)
        {
            return false;
        }

        var newText = engine.ReplaceIn(oldText, replaceText);

        if (ReferenceEquals(newText, oldText))
        {
            return false;
        }

        var args = new TableViewCellReplacingEventArgs(item, column, oldText, newText);
        OnCellReplacing(args);

        if (args.Cancel)
        {
            return false;
        }

        try
        {
            // A column that cannot turn the text into a value leaves the item as it is, which shows in its text.
            return column.SetFindText(item, args.NewText ?? string.Empty)
                && !string.Equals(TableViewFindEngine.GetText(item, column), oldText, StringComparison.Ordinal);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"TableView: replacing a cell's text failed: {ex.Message}");
            return false;
        }
    }
}
