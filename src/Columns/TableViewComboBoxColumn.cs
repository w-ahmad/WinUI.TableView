using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using System;
using System.Collections;
#if WINDOWS
using WinUI.TableView.Collections;
#endif
using WinUI.TableView.Extensions;

namespace WinUI.TableView;

/// <summary>
/// Represents a column in a TableView that displays a ComboBox.
/// </summary>
[StyleTypedProperty(Property = nameof(ElementStyle), StyleTargetType = typeof(TextBlock))]
[StyleTypedProperty(Property = nameof(EditingElementStyle), StyleTargetType = typeof(ComboBox))]
public partial class TableViewComboBoxColumn : TableViewBoundColumn
{
#if WINDOWS
    internal BindableListAdapter? _itemsSourceAdapter;
#endif

    /// <summary>
    /// Generates a TextBlock element for the cell.
    /// </summary>
    /// <param name="cell">The cell for which the element is generated.</param>
    /// <param name="dataItem">The data item associated with the cell.</param>
    /// <returns>A TextBlock element.</returns>
    public override FrameworkElement GenerateElement(TableViewCell cell, object? dataItem)
    {
        var textBlock = new TextBlock();

        if (ElementStyle is null)
        {
            textBlock.Margin = new Thickness(12, 0, 12, 0);
        }

        if (!string.IsNullOrEmpty(DisplayMemberPath))
        {
            textBlock.SetBinding(FrameworkElement.DataContextProperty, Binding);
            textBlock.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath(DisplayMemberPath) });
        }
        else
        {
            textBlock.SetBinding(TextBlock.TextProperty, Binding);
        }

        return textBlock;
    }

    /// <summary>
    /// Generates a ComboBox element for editing the cell.
    /// </summary>
    /// <param name="cell">The cell for which the editing element is generated.</param>
    /// <param name="dataItem">The data item associated with the cell.</param>
    /// <returns>A ComboBox element.</returns>
    public override FrameworkElement GenerateEditingElement(TableViewCell cell, object? dataItem)
    {
        var comboBox = new ComboBox
        {
            ItemsSource = GetEditingItemsSource(),
            SelectedValuePath = SelectedValuePath,
            DisplayMemberPath = DisplayMemberPath,
            IsEditable = IsEditable
        };

        if (EditingElementStyle is null)
        {
            comboBox.HorizontalAlignment = HorizontalAlignment.Stretch;
        }

        comboBox.SetBinding(Selector.SelectedItemProperty, Binding);

        if (TextBinding is not null)
        {
            comboBox.SetBinding(ComboBox.TextProperty, TextBinding);
        }

        if (SelectedValueBinding is not null)
        {
            comboBox.SetBinding(Selector.SelectedValueProperty, SelectedValueBinding);
        }

        return comboBox;
    }

    private object? GetEditingItemsSource()
    {
#if WINDOWS
        var source = ItemsSource;

        if (_itemsSourceAdapter is { } adapter && ReferenceEquals(adapter.Source, source))
        {
            return adapter;
        }

        var adapted = BindableListAdapter.AdaptIfNeeded(source);

        // A copy is made again for the next editor, so it shows the items as they are then.
        if (adapted is BindableListAdapter { IsCopy: false } listAdapter)
        {
            _itemsSourceAdapter = listAdapter;
        }

        return adapted;
#else
        return ItemsSource;
#endif
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
#if WINDOWS
        ((TableViewComboBoxColumn)d)._itemsSourceAdapter = null;
#endif
    }

    /// <inheritdoc/>
    protected internal override object? PrepareCellForEdit(TableViewCell cell, RoutedEventArgs routedEvent)
    {
        if (cell.Content is ComboBox comboBox)
        {
            return comboBox.SelectedItem;
        }

        return base.PrepareCellForEdit(cell, routedEvent);
    }

    /// <inheritdoc/>
    protected internal override void EndCellEditing(TableViewCell cell, object? dataItem, TableViewEditAction editAction, object? uneditedValue)
    {
        if (cell.Content is ComboBox comboBox)
        {
            if (editAction == TableViewEditAction.Commit)
            {
                var bindingExpression = comboBox.GetBindingExpression(Selector.SelectedItemProperty);
                bindingExpression?.UpdateSource();
            }
        }
    }

    /// <inheritdoc/>
    internal override string? GetFindText(object? dataItem)
    {
        return GetDisplayText(GetDisplayValue(dataItem));
    }

    /// <inheritdoc/>
    internal override bool SetFindText(object? dataItem, string text)
    {
        if (string.IsNullOrEmpty(DisplayMemberPath))
        {
            return base.SetFindText(dataItem, text);
        }

        // The text names one of the choices; the cell takes that choice, and stays as it is when there is none.
        if (ItemsSource is IEnumerable choices)
        {
            foreach (var choice in choices)
            {
                if (string.Equals(GetDisplayText(choice), text, StringComparison.Ordinal))
                {
                    return SetDisplayValue(dataItem, choice);
                }
            }
        }

        return false;
    }

    private string? GetDisplayText(object? value)
    {
        var path = DisplayMemberPath;

        if (value is null || string.IsNullOrEmpty(path))
        {
            return value?.ToString();
        }

        if (_displayMemberGetter is null || !string.Equals(path, _displayMemberGetterPath, StringComparison.Ordinal))
        {
            _displayMemberGetterPath = path;
            _displayMemberGetter = value.GetCompiledValueGetter(path);
        }

        return _displayMemberGetter?.Invoke(value)?.ToString();
    }

    private Func<object, object?>? _displayMemberGetter;
    private string? _displayMemberGetterPath;

    /// <summary>
    /// Gets or sets the items source for the ComboBox.
    /// </summary>
    /// <remarks>
    /// A list such as <see cref="List{T}"/> or <see cref="System.Collections.ObjectModel.ObservableCollection{T}"/>
    /// works best. In an app published with Native AOT, WinUI cannot use every collection as it is. A collection
    /// it cannot use that is not a list is copied each time a cell enters edit mode, and the open editor does not
    /// show later changes to it.
    /// </remarks>
    public object? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>
    /// Gets or sets the path to the display member for the ComboBox.
    /// </summary>
    public string? DisplayMemberPath
    {
        get => (string?)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    /// <summary>
    /// Gets or sets the path to the selected value for the ComboBox.
    /// </summary>
    public string? SelectedValuePath
    {
        get => (string?)GetValue(SelectedValuePathProperty);
        set => SetValue(SelectedValuePathProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the ComboBox is editable.
    /// </summary>
    public bool IsEditable
    {
        get => (bool)GetValue(IsEditableProperty);
        set => SetValue(IsEditableProperty, value);
    }

    /// <summary>
    /// Gets or sets the binding for the text property of the ComboBox.
    /// </summary>
    public virtual Binding? TextBinding
    {
        get;
        set
        {
            field = value;
            field?.Mode = BindingMode.TwoWay;
        }
    }

    /// <summary>
    /// Gets or sets the binding for the selected value property of the ComboBox.
    /// </summary>
    public virtual Binding? SelectedValueBinding
    {
        get;
        set
        {
            field = value;
            field?.Mode = BindingMode.TwoWay;
        }
    }

    /// <summary>
    /// Identifies the SelectedValuePath dependency property.
    /// </summary>
    public static readonly DependencyProperty SelectedValuePathProperty = DependencyProperty.Register(nameof(SelectedValuePath), typeof(string), typeof(TableViewComboBoxColumn), new PropertyMetadata(default));

    /// <summary>
    /// Identifies the DisplayMemberPath dependency property.
    /// </summary>
    public static readonly DependencyProperty DisplayMemberPathProperty = DependencyProperty.Register(nameof(DisplayMemberPath), typeof(string), typeof(TableViewComboBoxColumn), new PropertyMetadata(default));

    /// <summary>
    /// Identifies the ItemsSource dependency property.
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(TableViewComboBoxColumn), new PropertyMetadata(default, OnItemsSourceChanged));

    /// <summary>
    /// Identifies the IsEditable dependency property.
    /// </summary>
    public static readonly DependencyProperty IsEditableProperty = DependencyProperty.Register(nameof(IsEditable), typeof(bool), typeof(TableViewComboBoxColumn), new PropertyMetadata(false));
}
