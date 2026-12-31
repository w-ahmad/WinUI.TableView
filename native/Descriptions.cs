using System.Collections;
using System.Runtime.CompilerServices;
using Core = global::WinUI.TableView;

namespace WinUI.TableView.Native;

/// <summary>Returns the value of a row to sort or group by.</summary>
/// <param name="item">The row.</param>
public delegate object RowValueProvider(object item);

/// <summary>Returns the value to sort or group by for the row at an index of the items source.</summary>
/// <param name="index">The index of the row in the items source.</param>
public delegate object RowIndexValueProvider(int index);

/// <summary>Decides whether a row passes a filter.</summary>
/// <param name="item">The row.</param>
public delegate bool RowPredicate(object item);

/// <summary>Decides whether the row at an index of the items source passes a filter.</summary>
/// <param name="index">The index of the row in the items source.</param>
public delegate bool RowIndexPredicate(int index);

/// <summary>Compares two values; negative when the first sorts before the second.</summary>
/// <param name="first">The first value.</param>
/// <param name="second">The second value.</param>
public delegate int ValueComparer(object first, object second);

/// <summary>Decides whether a conditional style applies to a cell.</summary>
/// <param name="column">The column of the cell.</param>
/// <param name="item">The row of the cell.</param>
public delegate bool ConditionalCellStylePredicate(ITableViewColumn column, object item);

/// <inheritdoc cref="Core.SortDescription"/>
public sealed partial class SortDescription
{
    private static readonly ConditionalWeakTable<Core.SortDescription, SortDescription> _wrappers = [];
    private readonly bool _tableMade;
    private Core.SortDescription? _inner;
    private string? _propertyName;
    private SortDirection _direction;

    /// <summary>Initializes a new instance of the <see cref="SortDescription"/> class.</summary>
    public SortDescription()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SortDescription"/> class that sorts by a property.</summary>
    /// <param name="propertyName">The property path to sort by.</param>
    /// <param name="direction">The direction of the sort.</param>
    public SortDescription(string propertyName, SortDirection direction)
    {
        _propertyName = propertyName;
        _direction = direction;
    }

    private SortDescription(Core.SortDescription inner)
    {
        _tableMade = true;
        _inner = inner;
        _propertyName = inner.PropertyName;
    }

    /// <inheritdoc cref="Core.SortDescription.PropertyName"/>
    public string? PropertyName
    {
        get => _propertyName;
        set => _propertyName = Descriptions.Unattached(_inner) ? value : _propertyName;
    }

    /// <inheritdoc cref="Core.SortDescription.Direction"/>
    public SortDirection Direction
    {
        get => _inner is null ? _direction : (SortDirection)_inner.Direction;
        set
        {
            _direction = value;

            if (_inner is not null)
            {
                _inner.Direction = (Core.SortDirection)value;
            }
        }
    }

    /// <summary>
    /// Gets or sets a function that returns the value of a row to sort by, instead of a property. A change made
    /// after the description was added to a table is used the next time the table sorts.
    /// </summary>
    public RowValueProvider? ValueProvider
    {
        get;
        set => field = Descriptions.Changeable(_tableMade) ? value : field;
    }

    /// <summary>
    /// Gets or sets a function that returns the value to sort by for a row index; the fastest way to sort many rows.
    /// A change made after the description was added to a table is used the next time the table sorts.
    /// </summary>
    public RowIndexValueProvider? IndexValueProvider
    {
        get;
        set => field = Descriptions.Changeable(_tableMade) ? value : field;
    }

    /// <summary>
    /// Gets or sets a function that compares two values, instead of their natural order. It cannot change after
    /// the description was added to a table.
    /// </summary>
    public ValueComparer? Comparer
    {
        get;
        set => field = Descriptions.Unattached(_inner) ? value : field;
    }

    internal static SortDescription Wrap(Core.SortDescription inner) => _wrappers.GetValue(inner, x => new SortDescription(x));

    internal Core.SortDescription GetInner()
    {
        if (_inner is null)
        {
            Descriptions.RequireValue(_propertyName, ValueProvider, IndexValueProvider);
            _inner = new Core.SortDescription(_propertyName, (Core.SortDirection)_direction, Descriptions.Comparer(Comparer), ReadValue);
            _wrappers.Add(_inner, this);
        }

        return _inner;
    }

    private object? ReadValue(object? item) => Descriptions.ReadValue(item, _propertyName, ValueProvider, IndexValueProvider);
}

/// <inheritdoc cref="Core.GroupDescription"/>
public sealed partial class GroupDescription
{
    private static readonly ConditionalWeakTable<Core.GroupDescription, GroupDescription> _wrappers = [];
    private readonly bool _tableMade;
    private Core.GroupDescription? _inner;
    private string? _propertyName;
    private SortDirection _direction;
    private GroupSortMode _sortMode;

    /// <summary>Initializes a new instance of the <see cref="GroupDescription"/> class.</summary>
    public GroupDescription()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GroupDescription"/> class that groups by a property.</summary>
    /// <param name="propertyName">The property path to group by.</param>
    /// <param name="direction">The direction the groups are sorted in.</param>
    public GroupDescription(string propertyName, SortDirection direction)
    {
        _propertyName = propertyName;
        _direction = direction;
    }

    private GroupDescription(Core.GroupDescription inner)
    {
        _tableMade = true;
        _inner = inner;
        _propertyName = inner.PropertyName;
    }

    /// <inheritdoc cref="Core.SortDescription.PropertyName"/>
    public string? PropertyName
    {
        get => _propertyName;
        set => _propertyName = Descriptions.Unattached(_inner) ? value : _propertyName;
    }

    /// <inheritdoc cref="Core.SortDescription.Direction"/>
    public SortDirection Direction
    {
        get => _inner is null ? _direction : (SortDirection)_inner.Direction;
        set
        {
            _direction = value;

            if (_inner is not null)
            {
                _inner.Direction = (Core.SortDirection)value;
            }
        }
    }

    /// <inheritdoc cref="Core.GroupDescription.SortMode"/>
    public GroupSortMode SortMode
    {
        get => _inner is null ? _sortMode : (GroupSortMode)_inner.SortMode;
        set
        {
            _sortMode = value;

            if (_inner is not null)
            {
                _inner.SortMode = (Core.GroupSortMode)value;
            }
        }
    }

    /// <summary>
    /// Gets or sets a function that returns the value of a row to group by, instead of a property. A change made
    /// after the description was added to a table is used the next time the table groups.
    /// </summary>
    public RowValueProvider? ValueProvider
    {
        get;
        set => field = Descriptions.Changeable(_tableMade) ? value : field;
    }

    /// <summary>
    /// Gets or sets a function that returns the value to group by for a row index. A change made after the
    /// description was added to a table is used the next time the table groups.
    /// </summary>
    public RowIndexValueProvider? IndexValueProvider
    {
        get;
        set => field = Descriptions.Changeable(_tableMade) ? value : field;
    }

    /// <summary>
    /// Gets or sets a function that compares two group keys, instead of their natural order. It cannot change
    /// after the description was added to a table.
    /// </summary>
    public ValueComparer? Comparer
    {
        get;
        set => field = Descriptions.Unattached(_inner) ? value : field;
    }

    internal static GroupDescription Wrap(Core.GroupDescription inner) => _wrappers.GetValue(inner, x => new GroupDescription(x));

    internal Core.GroupDescription GetInner()
    {
        if (_inner is null)
        {
            Descriptions.RequireValue(_propertyName, ValueProvider, IndexValueProvider);
            _inner = new Core.GroupDescription(_propertyName, (Core.SortDirection)_direction, Descriptions.Comparer(Comparer), ReadValue)
            {
                SortMode = (Core.GroupSortMode)_sortMode,
            };
            _wrappers.Add(_inner, this);
        }

        return _inner;
    }

    private object? ReadValue(object? item) => Descriptions.ReadValue(item, _propertyName, ValueProvider, IndexValueProvider);
}

/// <inheritdoc cref="Core.FilterDescription"/>
public sealed partial class FilterDescription
{
    private static readonly ConditionalWeakTable<Core.FilterDescription, FilterDescription> _wrappers = [];
    private readonly bool _tableMade;
    private Core.FilterDescription? _inner;
    private string? _propertyName;

    /// <summary>Initializes a new instance of the <see cref="FilterDescription"/> class.</summary>
    public FilterDescription()
    {
    }

    private FilterDescription(Core.FilterDescription inner)
    {
        _tableMade = true;
        _inner = inner;
        _propertyName = inner.PropertyName;
    }

    /// <inheritdoc cref="Core.FilterDescription.PropertyName"/>
    public string? PropertyName
    {
        get => _propertyName;
        set => _propertyName = Descriptions.Unattached(_inner) ? value : _propertyName;
    }

    /// <summary>
    /// Gets or sets the function that decides whether a row is shown. A change made after the description was added
    /// to a table is used the next time the table filters; with no function left, every row is shown.
    /// </summary>
    public RowPredicate? Predicate
    {
        get;
        set => field = Descriptions.Changeable(_tableMade) ? value : field;
    }

    /// <summary>
    /// Gets or sets a function that decides by row index whether a row is shown; the fastest way to filter many
    /// rows. A change made after the description was added to a table is used the next time the table filters.
    /// </summary>
    public RowIndexPredicate? IndexPredicate
    {
        get;
        set => field = Descriptions.Changeable(_tableMade) ? value : field;
    }

    internal static FilterDescription Wrap(Core.FilterDescription inner) => _wrappers.GetValue(inner, x => new FilterDescription(x));

    internal Core.FilterDescription GetInner()
    {
        if (_inner is null)
        {
            if (IndexPredicate is null && Predicate is null)
            {
                throw new InvalidOperationException("A filter needs a Predicate or an IndexPredicate.");
            }

            _inner = new Core.FilterDescription(_propertyName, Passes);
            _wrappers.Add(_inner, this);
        }

        return _inner;
    }

    private bool Passes(object? item)
    {
        // A row that left the vector passes, so that the view looks for it to take it out.
        if (Rows.HasLeft(item)) return true;

        if (IndexPredicate is { } byIndex) return item is RowHandle handle && byIndex(handle.Index);

        return Predicate is not { } byItem || (Rows.Unwrap(item) is { } row && byItem(row));
    }
}

/// <inheritdoc cref="Core.TableViewConditionalCellStyle"/>
public sealed partial class TableViewConditionalCellStyle
{
    private static readonly ConditionalWeakTable<Core.TableViewConditionalCellStyle, TableViewConditionalCellStyle> _wrappers = [];
    private ConditionalCellStylePredicate? _predicate;

    /// <summary>Initializes a new instance of the <see cref="TableViewConditionalCellStyle"/> class.</summary>
    public TableViewConditionalCellStyle() : this(new Core.TableViewConditionalCellStyle()) => _wrappers.Add(Inner, this);

    private TableViewConditionalCellStyle(Core.TableViewConditionalCellStyle inner) => Inner = inner;

    internal Core.TableViewConditionalCellStyle Inner { get; }

    /// <inheritdoc cref="Core.TableViewConditionalCellStyle.Style"/>
    public Microsoft.UI.Xaml.Style? Style { get => Inner.Style; set => Inner.Style = value; }

    /// <inheritdoc cref="Core.TableViewConditionalCellStyle.Predicate"/>
    public ConditionalCellStylePredicate? Predicate
    {
        get => _predicate;
        set
        {
            _predicate = value;
            Inner.Predicate = value is null ? null : context => value(ColumnMap.Get(context.Column)!, Rows.Unwrap(context.DataItem)!);
        }
    }

    internal static TableViewConditionalCellStyle Wrap(Core.TableViewConditionalCellStyle inner) => _wrappers.GetValue(inner, x => new TableViewConditionalCellStyle(x));
}

internal static class Descriptions
{
    // A description the table made reads its values itself; a function set on it would do nothing.
    internal static bool Changeable(bool tableMade)
    {
        return !tableMade ? true : throw new InvalidOperationException("A description the table added itself cannot be given a function.");
    }

    internal static bool Unattached(object? inner)
    {
        return inner is null ? true : throw new InvalidOperationException("The property cannot change after the description was added to a table.");
    }

    internal static IComparer? Comparer(ValueComparer? comparer) => comparer is null ? null : new ComparerAdapter(comparer);

    internal static void RequireValue(string? propertyName, RowValueProvider? byItem, RowIndexValueProvider? byIndex)
    {
        if (byIndex is null && byItem is null && string.IsNullOrEmpty(propertyName))
        {
            throw new InvalidOperationException("A description needs a PropertyName, a ValueProvider or an IndexValueProvider.");
        }
    }

    // Reads through the table the row is in, so a description holds no table and can move to another.
    internal static object? ReadValue(object? item, string? propertyName, RowValueProvider? byItem, RowIndexValueProvider? byIndex)
    {
        if (byIndex is not null)
        {
            return item is RowHandle { Index: >= 0 } handle ? byIndex(handle.Index) : null;
        }

        if (byItem is not null)
        {
            return Rows.Unwrap(item) is { } row ? byItem(row) : null;
        }

        if (string.IsNullOrEmpty(propertyName)) return null;

        // Below the first level of a tree the table holds the rows themselves, not stand-ins.
        return item switch
        {
            RowHandle { Table: { } table } => table.ReadValue(item, propertyName),
            null or RowHandle => null,
            _ => TableView.ReadChildRowValue(item, propertyName),
        };
    }

    private sealed class ComparerAdapter(ValueComparer comparer) : IComparer
    {
        public int Compare(object? x, object? y) => comparer(x!, y!);
    }
}
