using System.Collections.Generic;
using Windows.Foundation.Collections;

namespace WinUI.TableView;

/// <summary>
/// Vector changed EventArgs
/// </summary>
internal partial class VectorChangedEventArgs : IVectorChangedEventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VectorChangedEventArgs"/> class.
    /// </summary>
    /// <param name="cc">collection change type</param>
    /// <param name="index">index of item changed</param>
    /// <param name="item">item changed</param>
    /// <param name="items">The consecutive items inserted or removed, starting at <paramref name="index"/>, when there are several.</param>
    public VectorChangedEventArgs(CollectionChange cc, int index = -1, object? item = null!, IReadOnlyList<object?>? items = null)
    {
        CollectionChange = cc;
        Index = (uint)index;
        Item = item;
        Items = items is { Count: > 1 } ? items : null;
    }

    /// <summary>
    /// Gets the type of change that occurred in the vector.
    /// </summary>
    /// <returns>
    /// The type of change in the vector.
    /// </returns>
    public CollectionChange CollectionChange { get; }

    /// <summary>
    /// Gets the item that was inserted or removed, the first one when there are several.
    /// </summary>
    public object? Item { get; }

    /// <summary>
    /// Gets the position where the change occurred in the vector.
    /// </summary>
    /// <returns>
    /// The zero-based position where the change occurred in the vector, if applicable.
    /// </returns>
    public uint Index { get; }

    /// <summary>
    /// Gets the number of consecutive items inserted or removed, starting at <see cref="Index"/>.
    /// </summary>
    public int Count => Items?.Count ?? 1;

    /// <summary>
    /// Gets the items inserted or removed when there are several, in the order they have in the view.
    /// </summary>
    public IReadOnlyList<object?>? Items { get; }
}
