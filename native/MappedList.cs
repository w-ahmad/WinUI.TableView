using System.Collections;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Core = global::WinUI.TableView;

namespace WinUI.TableView.Native;

// Maps a library list to the component's objects; handed out in a Collection<T>, which CsWinRT can expose under AOT.
internal abstract class MappedList<TOuter, TInner>(Func<IList<TInner>> inner) : IList<TOuter>
{
    private IList<TInner> Inner => inner();

    public int Count => Inner.Count;

    public bool IsReadOnly => Inner.IsReadOnly;

    public TOuter this[int index]
    {
        get => ToOuter(Inner[index]);
        set => Inner[index] = ToInner(value);
    }

    protected abstract TOuter ToOuter(TInner item);

    protected abstract TInner ToInner(TOuter item);

    public void Add(TOuter item) => Inner.Add(ToInner(item));

    public void Insert(int index, TOuter item) => Inner.Insert(index, ToInner(item));

    public bool Remove(TOuter item) => Inner.Remove(ToInner(item));

    public void RemoveAt(int index) => Inner.RemoveAt(index);

    public void Clear() => Inner.Clear();

    public bool Contains(TOuter item) => Inner.Contains(ToInner(item));

    public int IndexOf(TOuter item) => Inner.IndexOf(ToInner(item));

    public void CopyTo(TOuter[] array, int arrayIndex)
    {
        foreach (var item in Inner)
        {
            array[arrayIndex++] = ToOuter(item);
        }
    }

    public IEnumerator<TOuter> GetEnumerator()
    {
        foreach (var item in Inner)
        {
            yield return ToOuter(item);
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

internal sealed partial class ColumnList(Core.TableView table) : MappedList<ITableViewColumn, Core.TableViewColumn>(() => table.Columns)
{
    protected override ITableViewColumn ToOuter(Core.TableViewColumn item) => ColumnMap.Get(item)!;

    protected override Core.TableViewColumn ToInner(ITableViewColumn item) => ColumnMap.Inner(item);
}

internal sealed partial class RowList(TableView owner, Func<IList<object>> inner) : MappedList<object, object>(inner)
{
    internal RowList(TableView owner, IList<object> items) : this(owner, () => items)
    {
    }

    protected override object ToOuter(object item) => Rows.Unwrap(item)!;

    // A row that is not in the table maps to an object no list contains.
    protected override object ToInner(object item) => owner.ToViewItem(item) ?? _missing;

    private static readonly object _missing = new();
}

internal sealed partial class SortDescriptionList(TableView owner) : MappedList<SortDescription, Core.SortDescription>(() => owner.Inner.SortDescriptions)
{
    protected override SortDescription ToOuter(Core.SortDescription item) => SortDescription.Wrap(item);

    protected override Core.SortDescription ToInner(SortDescription item) => item.GetInner();
}

internal sealed partial class GroupDescriptionList(TableView owner) : MappedList<GroupDescription, Core.GroupDescription>(() => owner.Inner.GroupDescriptions)
{
    protected override GroupDescription ToOuter(Core.GroupDescription item) => GroupDescription.Wrap(item);

    protected override Core.GroupDescription ToInner(GroupDescription item) => item.GetInner();
}

internal sealed partial class FilterDescriptionList(TableView owner) : MappedList<FilterDescription, Core.FilterDescription>(() => owner.Inner.FilterDescriptions)
{
    protected override FilterDescription ToOuter(Core.FilterDescription item) => FilterDescription.Wrap(item);

    protected override Core.FilterDescription ToInner(FilterDescription item) => item.GetInner();
}

internal sealed partial class ConditionalCellStyleList(Func<IList<Core.TableViewConditionalCellStyle>> inner)
    : MappedList<TableViewConditionalCellStyle, Core.TableViewConditionalCellStyle>(inner)
{
    protected override TableViewConditionalCellStyle ToOuter(Core.TableViewConditionalCellStyle item) => TableViewConditionalCellStyle.Wrap(item);

    protected override Core.TableViewConditionalCellStyle ToInner(TableViewConditionalCellStyle item) => item.Inner;

    internal static IList<TableViewConditionalCellStyle> Create(Func<IList<Core.TableViewConditionalCellStyle>> inner)
    {
        return new Collection<TableViewConditionalCellStyle>(new ConditionalCellStyleList(inner));
    }
}

internal static partial class ColumnMap
{
    private static readonly ConditionalWeakTable<Core.TableViewColumn, ITableViewColumn> _wrappers = [];

    internal static void Register(Core.TableViewColumn inner, ITableViewColumn wrapper) => _wrappers.Add(inner, wrapper);

    // A column the library created itself gets its wrapper the first time it is asked for.
    internal static ITableViewColumn? Get(Core.TableViewColumn? inner) => inner is null ? null : _wrappers.GetValue(inner, Create);
}
