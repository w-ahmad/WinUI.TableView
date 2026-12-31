using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Core = global::WinUI.TableView;

namespace WinUI.TableView.Native;

/// <inheritdoc cref="Core.TableViewCellSlot"/>
public struct TableViewCellSlot
{
    /// <inheritdoc cref="Core.TableViewCellSlot.Row"/>
    public int Row;

    /// <inheritdoc cref="Core.TableViewCellSlot.Column"/>
    public int Column;
}

/// <inheritdoc cref="Core.TableViewCellSlotRange"/>
public sealed partial class TableViewCellSlotRange
{
    /// <inheritdoc cref="Core.TableViewCellSlotRange(int, int, int, int)"/>
    public TableViewCellSlotRange(int firstRowIndex, int firstColumnIndex, int rowCount, int columnCount)
        : this(new Core.TableViewCellSlotRange(firstRowIndex, firstColumnIndex, rowCount, columnCount))
    {
    }

    private TableViewCellSlotRange(Core.TableViewCellSlotRange inner) => Inner = inner;

    internal Core.TableViewCellSlotRange Inner { get; }

    /// <inheritdoc cref="Core.TableViewCellSlotRange.FirstRow"/>
    public int FirstRow => Inner.FirstRow;

    /// <inheritdoc cref="Core.TableViewCellSlotRange.FirstColumn"/>
    public int FirstColumn => Inner.FirstColumn;

    /// <inheritdoc cref="Core.TableViewCellSlotRange.FirstSlot"/>
    public TableViewCellSlot FirstSlot => Converters.ToOuter(Inner.FirstSlot);

    /// <inheritdoc cref="Core.TableViewCellSlotRange.Rows"/>
    public int Rows => Inner.Rows;

    /// <inheritdoc cref="Core.TableViewCellSlotRange.Columns"/>
    public int Columns => Inner.Columns;

    /// <inheritdoc cref="Core.TableViewCellSlotRange.Length"/>
    public int Length => Inner.Length;

    /// <inheritdoc cref="Core.TableViewCellSlotRange.LastRow"/>
    public int LastRow => Inner.LastRow;

    /// <inheritdoc cref="Core.TableViewCellSlotRange.LastColumn"/>
    public int LastColumn => Inner.LastColumn;

    /// <inheritdoc cref="Core.TableViewCellSlotRange.LastSlot"/>
    public TableViewCellSlot LastSlot => Converters.ToOuter(Inner.LastSlot);

    /// <inheritdoc cref="Core.TableViewCellSlotRange.FromCoordinates"/>
    public static TableViewCellSlotRange FromCoordinates(int startRow, int startCol, int endRow, int endCol)
    {
        return new(Core.TableViewCellSlotRange.FromCoordinates(startRow, startCol, endRow, endCol));
    }

    /// <inheritdoc cref="Core.TableViewCellSlotRange.FromSlots"/>
    public static TableViewCellSlotRange FromSlots(TableViewCellSlot firstSlot, TableViewCellSlot? lastSlot)
    {
        return new(Core.TableViewCellSlotRange.FromSlots(Converters.ToInner(firstSlot), Converters.ToInner(lastSlot)));
    }

    internal static TableViewCellSlotRange? Wrap(Core.TableViewCellSlotRange? inner) => inner is null ? null : new(inner);
}

internal static class Converters
{
    internal static TableViewCellSlot ToOuter(Core.TableViewCellSlot slot) => new() { Row = slot.Row, Column = slot.Column };

    internal static TableViewCellSlot? ToOuter(Core.TableViewCellSlot? slot) => slot is { } value ? ToOuter(value) : null;

    internal static Core.TableViewCellSlot ToInner(TableViewCellSlot slot) => new(slot.Row, slot.Column);

    internal static Core.TableViewCellSlot? ToInner(TableViewCellSlot? slot) => slot is { } value ? ToInner(value) : null;

    internal static IList<TableViewCellSlot> ToOuter(IList<Core.TableViewCellSlot> slots)
    {
        var result = new List<TableViewCellSlot>(slots.Count);

        foreach (var slot in slots)
        {
            result.Add(ToOuter(slot));
        }

        return result;
    }

    internal static IEnumerable<Core.TableViewCellSlot> ToInner(IEnumerable<TableViewCellSlot> slots)
    {
        var result = new List<Core.TableViewCellSlot>();

        foreach (var slot in slots)
        {
            result.Add(ToInner(slot));
        }

        return result;
    }

    internal static IAsyncOperation<ContentControl?> ToOperation(Task<Core.TableViewCell?> task) => Upcast(task).AsAsyncOperation();

    internal static IAsyncOperation<ContentControl?> ToOperation(Task<Core.TableViewRow?> task) => Upcast(task).AsAsyncOperation();

    // One per result type, not a generic method: CsWinRT has to see each IAsyncOperation it marshals under Native AOT.
    internal static IAsyncOperation<bool> ToOperation(Task<bool> task) => task.AsAsyncOperation();

    internal static IAsyncOperation<int> ToOperation(Task<int> task) => task.AsAsyncOperation();

    // Completes in step with the task, so the element is handed over before it can be recycled.
    private static Task<ContentControl?> Upcast<T>(Task<T?> task) where T : ContentControl
    {
        return task.ContinueWith(static ContentControl? (done) => done.GetAwaiter().GetResult(), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    }
}
