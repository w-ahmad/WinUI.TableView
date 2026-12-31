using Microsoft.UI.Dispatching;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace WinUI.TableView;

internal enum TableViewFindHitKind
{
    None,
    Cell,
    CollapsedGroup,
    Canceled
}

/// <summary>
/// Where a search stopped: on a matching cell, on the header of a collapsed group with matches inside, or nowhere.
/// </summary>
internal readonly record struct TableViewFindHit(TableViewFindHitKind Kind, int Row = -1, int Column = -1, int VisualIndex = -1);

/// <summary>
/// Searches the cells of a TableView for text.
/// </summary>
/// <remarks>
/// Everything runs on the UI thread, since items and columns belong to it, in slices of a few milliseconds so a
/// table with a million rows stays responsive while it is searched. Matches are not stored: the engine keeps one
/// count per block of rows, which is enough to tell how many matches there are, which one is current, and which
/// stretches of rows a search or a scrolling cell can pass over without reading them.
/// </remarks>
internal sealed class TableViewFindEngine
{
    internal const int BlockShift = 8;
    internal const int BlockSize = 1 << BlockShift;
    private const int BlockMask = BlockSize - 1;
    private static readonly long SliceTicks = Stopwatch.Frequency / 100; // 10 ms

    private readonly TableView _tableView;
    private readonly CollectionView _view;
    private int[] _blockCounts = [];
    private int _countedRows;
    private Dictionary<TableViewGroupInfo, int>? _collapsedCounts;
    private Task _countTask = Task.CompletedTask;
    private int _countVersion = -1;
    private string _text = string.Empty;
    private StringComparison _comparison = StringComparison.OrdinalIgnoreCase;
    private bool _wholeWord;
    private bool _selectionOnly;
    private int _scopeRow = -1;

    public TableViewFindEngine(TableView tableView, CollectionView view)
    {
        _tableView = tableView;
        _view = view;
    }

    /// <summary>
    /// Gets a number that changes whenever what is searched for or what is searched changes. Work begun under
    /// another version is out of date.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>
    /// Gets a value indicating whether there is text to look for and a column to look in.
    /// </summary>
    public bool HasCriteria => _text.Length > 0 && LastColumn >= FirstColumn;

    /// <summary>
    /// Gets the first visible column index searched.
    /// </summary>
    public int FirstColumn { get; private set; }

    /// <summary>
    /// Gets the last visible column index searched.
    /// </summary>
    public int LastColumn { get; private set; } = -1;

    /// <summary>
    /// Gets the only row searched, or -1 when the search is not kept to one row.
    /// </summary>
    public int ScopeRow => _scopeRow;

    /// <summary>
    /// Gets the number of matching cells counted so far, in the view and inside collapsed groups.
    /// </summary>
    public int MatchCount => VisibleMatchCount + CollapsedMatchCount;

    /// <summary>
    /// Gets the number of matching cells counted so far among the rows of the view.
    /// </summary>
    public int VisibleMatchCount { get; private set; }

    /// <summary>
    /// Gets the number of matching cells inside collapsed groups.
    /// </summary>
    public int CollapsedMatchCount { get; private set; }

    /// <summary>
    /// Gets a value indicating whether every cell has been counted.
    /// </summary>
    public bool IsCountComplete { get; private set; } = true;

    /// <summary>
    /// Gets or sets the callback invoked as the count grows and when it completes.
    /// </summary>
    public Action? CountChanged { get; set; }

    /// <summary>
    /// Takes new criteria, or the same criteria over changed rows or columns, and forgets everything counted.
    /// </summary>
    /// <remarks>
    /// <paramref name="currentColumn"/> is the visible column index searched under
    /// <see cref="TableViewFindScope.CurrentColumn"/>, and <paramref name="currentRow"/> the row searched under
    /// <see cref="TableViewFindScope.CurrentRow"/>. With neither known, the whole table is searched.
    /// </remarks>
    public void Reset(string? text, bool matchCase, bool wholeWord, TableViewFindScope scope, int currentColumn, int currentRow = -1)
    {
        var columnCount = _tableView.Columns.VisibleColumns.Count;

        Version++;
        _text = text ?? string.Empty;
        _comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        _wholeWord = wholeWord;
        _selectionOnly = scope is TableViewFindScope.Selection;
        _scopeRow = scope is TableViewFindScope.CurrentRow ? currentRow : -1;

        // With no current cell there is no column to keep to, so every column is searched.
        (FirstColumn, LastColumn) = scope is TableViewFindScope.CurrentColumn && currentColumn >= 0 && currentColumn < columnCount
            ? (currentColumn, currentColumn)
            : (0, columnCount - 1);

        _countedRows = 0;
        _collapsedCounts = null;
        VisibleMatchCount = 0;
        CollapsedMatchCount = 0;
        IsCountComplete = !HasCriteria;
    }

    /// <summary>
    /// Returns the text of a cell, or <see langword="null"/> when it has none.
    /// </summary>
    public static string? GetText(object? item, TableViewColumn column)
    {
        try
        {
            return column.GetFindText(item);
        }
        catch (Exception ex)
        {
            // A converter or a property of the app's that throws leaves the cell out of the search.
            Debug.WriteLine($"TableView: reading a cell's text failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Determines whether the text of a cell contains a match.
    /// </summary>
    public bool IsMatch(object? item, TableViewColumn column)
    {
        return item is not null && GetText(item, column) is { } text && TableViewFindText.IndexOf(text, _text, 0, _comparison, _wholeWord) >= 0;
    }

    /// <summary>
    /// Determines whether the cell at a slot of the view is a match that is in scope.
    /// </summary>
    public bool IsMatchAt(int row, int column, object? item, TableViewColumn tableColumn)
    {
        if (!HasCriteria || row < 0 || column < FirstColumn || column > LastColumn)
        {
            return false;
        }

        // Most cells scrolling into view sit in a block without matches, and are told so without being read.
        if (row < _countedRows && _blockCounts[row >> BlockShift] is 0)
        {
            return false;
        }

        return IsInScope(row, column) && IsMatch(item, tableColumn);
    }

    /// <summary>
    /// Returns <paramref name="text"/> with every match replaced.
    /// </summary>
    public string ReplaceIn(string text, string? replacement)
    {
        return TableViewFindText.Replace(text, _text, replacement, _comparison, _wholeWord);
    }

    /// <summary>
    /// Determines whether a row starts a block of rows known to hold no match.
    /// </summary>
    public bool IsBlockWithoutMatches(int row)
    {
        return (row & BlockMask) is 0 && row + BlockSize <= _countedRows && _blockCounts[row >> BlockShift] is 0;
    }

    /// <summary>
    /// Counts the matches, if that has not been started for the current version.
    /// </summary>
    /// <returns>A task that completes when the count does, or when it is abandoned for a newer version.</returns>
    public Task EnsureCountAsync()
    {
        if (_countVersion != Version)
        {
            _countVersion = Version;
            _countTask = HasCriteria ? CountAsync(Version) : Task.CompletedTask;
        }

        return _countTask;
    }

    /// <summary>
    /// Returns the number of matches before a slot in search order, or -1 while that is not counted yet.
    /// </summary>
    public int CountMatchesBefore(int row, int column)
    {
        if (row < 0 || row >= _countedRows || row >= _view.Count || (_view.HasCollapsedItems && !IsCountComplete))
        {
            return -1;
        }

        var columns = _tableView.Columns.VisibleColumns;
        var blockStart = row & ~BlockMask;
        var count = 0;

        for (var block = 0; block < row >> BlockShift; block++)
        {
            count += _blockCounts[block];
        }

        if (_blockCounts[row >> BlockShift] > 0)
        {
            for (var index = blockStart; index < row; index++)
            {
                count += CountCells(_view[index], index, columns, FirstColumn, LastColumn);
            }

            count += CountCells(_view[row], row, columns, FirstColumn, Math.Min(column - 1, LastColumn));
        }

        if (_collapsedCounts is { Count: > 0 } collapsed)
        {
            var visualIndex = _tableView.GetVisualIndexFromItemIndex(row);

            for (var header = _tableView.FindGroupHeaderAfter(-1); header >= 0 && header < visualIndex; header = _tableView.FindGroupHeaderAfter(header))
            {
                if (_tableView.GetGroupHeaderAt(header) is { } group)
                {
                    count += collapsed.GetValueOrDefault(group);
                }
            }
        }

        return count;
    }

    /// <summary>
    /// Looks for the next match in visual order, starting at a cell and wrapping around to end just before it.
    /// </summary>
    /// <param name="startVisualIndex">The visual index of the row the search starts in.</param>
    /// <param name="startColumn">The visible column index of the first cell tested, which may lie outside the row.</param>
    /// <param name="forward">Whether to search towards the end.</param>
    /// <param name="isCanceled">Tells the search to stop, for one that takes several slices.</param>
    public async Task<TableViewFindHit> SearchAsync(int startVisualIndex, int startColumn, bool forward, Func<bool> isCanceled)
    {
        var version = Version;

        if (!HasCriteria)
        {
            return default;
        }

        // The matches inside collapsed groups are only known once counted.
        if (SearchesCollapsedGroups && _view.HasCollapsedItems)
        {
            await EnsureCountAsync();

            if (version != Version || isCanceled())
            {
                return new(TableViewFindHitKind.Canceled);
            }
        }

        var visualCount = _tableView.FindVisualRowCount;

        if (visualCount <= 0)
        {
            return default;
        }

        if (startVisualIndex < 0 || startVisualIndex >= visualCount)
        {
            (startVisualIndex, startColumn) = forward ? (0, FirstColumn) : (visualCount - 1, LastColumn);
        }

        var columns = _tableView.Columns.VisibleColumns;
        var step = forward ? 1 : -1;
        var visualIndex = startVisualIndex;

        // The start row is visited twice: from the start cell on, and last of all up to that cell.
        var remaining = visualCount + 1;
        var visited = 0;
        var deadline = Stopwatch.GetTimestamp() + SliceTicks;

        while (remaining > 0)
        {
            var isFirstVisit = remaining == visualCount + 1;
            var isLastVisit = remaining is 1;
            var row = _tableView.GetItemIndexFromVisualIndex(visualIndex);

            if (row < 0)
            {
                if (!isLastVisit
                    && _collapsedCounts is { Count: > 0 } collapsed
                    && _tableView.GetGroupHeaderAt(visualIndex) is { IsExpanded: false } group
                    && collapsed.GetValueOrDefault(group) > 0)
                {
                    return new(TableViewFindHitKind.CollapsedGroup, VisualIndex: visualIndex);
                }
            }
            else if (!isFirstVisit && !isLastVisit && remaining > BlockSize && CanSkipBlock(row, visualIndex, visualCount, forward))
            {
                remaining -= BlockSize;
                visualIndex = Wrap(visualIndex + (step * BlockSize), visualCount);
                continue;
            }
            else if (row < _view.Count && (_scopeRow < 0 || row == _scopeRow) && (row >= _countedRows || _blockCounts[row >> BlockShift] > 0))
            {
                var (first, last) = (FirstColumn, LastColumn);

                if (isFirstVisit)
                {
                    (first, last) = forward ? (Math.Max(first, startColumn), last) : (first, Math.Min(last, startColumn));
                }
                else if (isLastVisit)
                {
                    (first, last) = forward ? (first, Math.Min(last, startColumn - 1)) : (Math.Max(first, startColumn + 1), last);
                }

                var item = _view[row];

                for (var column = forward ? first : last; column >= first && column <= last; column += step)
                {
                    if (IsInScope(row, column) && IsMatch(item, columns[column]))
                    {
                        return new(TableViewFindHitKind.Cell, row, column, visualIndex);
                    }
                }
            }

            remaining--;
            visualIndex = Wrap(visualIndex + step, visualCount);

            if ((++visited & 31) is 0 && Stopwatch.GetTimestamp() > deadline)
            {
                await YieldAsync();

                // A view that changed without saying so is not searched on with indexes from before.
                if (version != Version || isCanceled() || visualCount != _tableView.FindVisualRowCount)
                {
                    return new(TableViewFindHitKind.Canceled);
                }

                deadline = Stopwatch.GetTimestamp() + SliceTicks;
            }
        }

        return default;
    }

    /// <summary>
    /// Waits for the UI thread to have nothing more urgent to do.
    /// </summary>
    public Task YieldAsync()
    {
        var completion = new TaskCompletionSource();

        if (_tableView.DispatcherQueue?.TryEnqueue(DispatcherQueuePriority.Low, completion.SetResult) is not true)
        {
            completion.SetResult();
        }

        return completion.Task;
    }

    /// <summary>
    /// Gets a value indicating whether rows inside collapsed groups are searched, which a scope made of rows the
    /// view shows leaves out.
    /// </summary>
    private bool SearchesCollapsedGroups => !_selectionOnly && _scopeRow < 0;

    private bool IsInScope(int row, int column)
    {
        return (_scopeRow < 0 || row == _scopeRow) && (!_selectionOnly || _tableView.IsInFindSelection(row, column));
    }

    private static int Wrap(int visualIndex, int visualCount)
    {
        return visualIndex < 0 ? visualIndex + visualCount : visualIndex >= visualCount ? visualIndex - visualCount : visualIndex;
    }

    /// <summary>
    /// Determines whether the rows from a visual index on are one whole block of rows without matches, with no
    /// group header among them.
    /// </summary>
    private bool CanSkipBlock(int row, int visualIndex, int visualCount, bool forward)
    {
        if (forward)
        {
            return IsBlockWithoutMatches(row)
                && visualIndex + BlockMask < visualCount
                && _tableView.GetItemIndexFromVisualIndex(visualIndex + BlockMask) == row + BlockMask;
        }

        return (row & BlockMask) == BlockMask
            && IsBlockWithoutMatches(row - BlockMask)
            && visualIndex - BlockMask >= 0
            && _tableView.GetItemIndexFromVisualIndex(visualIndex - BlockMask) == row - BlockMask;
    }

    private int CountCells(object? item, int row, IList<TableViewColumn> columns, int first, int last)
    {
        var count = 0;

        if (item is not null)
        {
            for (var column = first; column <= last; column++)
            {
                if (IsInScope(row, column) && IsMatch(item, columns[column]))
                {
                    count++;
                }
            }
        }

        return count;
    }

    private async Task CountAsync(int version)
    {
        var columns = _tableView.Columns.VisibleColumns;
        var rowCount = _view.Count;
        var blockCount = (rowCount + BlockMask) >> BlockShift;

        if (_blockCounts.Length != blockCount)
        {
            _blockCounts = new int[blockCount];
        }
        else
        {
            Array.Clear(_blockCounts);
        }

        if (_scopeRow >= 0)
        {
            // One row to read; every other row is known to hold nothing.
            if (_scopeRow < rowCount && CountCells(_view[_scopeRow], _scopeRow, columns, FirstColumn, LastColumn) is > 0 and var rowMatches)
            {
                _blockCounts[_scopeRow >> BlockShift] = rowMatches;
                VisibleMatchCount = rowMatches;
            }

            _countedRows = rowCount;
        }

        for (var row = _countedRows; row < rowCount;)
        {
            var deadline = Stopwatch.GetTimestamp() + SliceTicks;

            do
            {
                var matches = CountCells(_view[row], row, columns, FirstColumn, LastColumn);

                if (matches > 0)
                {
                    _blockCounts[row >> BlockShift] += matches;
                    VisibleMatchCount += matches;
                }

                _countedRows = ++row;
            }
            while (row < rowCount && ((row & 15) is not 0 || Stopwatch.GetTimestamp() < deadline));

            if (row < rowCount)
            {
                CountChanged?.Invoke();
                await YieldAsync();

                if (version != Version || rowCount != _view.Count)
                {
                    return;
                }
            }
        }

        // A selection, like the current row, holds no rows of a collapsed group, so there is nothing of it in one.
        if (SearchesCollapsedGroups && _view.CreateCollapsedGroupLookup() is { } lookup)
        {
            var collapsed = new Dictionary<TableViewGroupInfo, int>(ReferenceEqualityComparer.Instance);
            var itemCount = _view.ShapedCount;

            for (var index = 0; index < itemCount;)
            {
                var deadline = Stopwatch.GetTimestamp() + SliceTicks;

                do
                {
                    var item = _view.GetShapedItem(index++);

                    if (lookup.Find(item) is { } group && CountCells(item, -1, columns, FirstColumn, LastColumn) is > 0 and var matches)
                    {
                        collapsed[group] = collapsed.GetValueOrDefault(group) + matches;
                        CollapsedMatchCount += matches;
                    }
                }
                while (index < itemCount && ((index & 15) is not 0 || Stopwatch.GetTimestamp() < deadline));

                if (index < itemCount)
                {
                    await YieldAsync();

                    if (version != Version || itemCount != _view.ShapedCount)
                    {
                        return;
                    }
                }
            }

            _collapsedCounts = collapsed;
        }

        IsCountComplete = true;
        CountChanged?.Invoke();
    }
}
