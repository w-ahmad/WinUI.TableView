using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using System;
using System.Diagnostics;
using WinUI.TableView.Extensions;

namespace WinUI.TableView;

/// <summary>
/// Represents a column in a TableView that is bound to a data source.
/// </summary>
public abstract class TableViewBoundColumn : TableViewColumn
{
    private Func<object, object?>? _displayValueGetter;
    private Action<object, object?>? _displayValueSetter;
    private Binding? _displayGetterBinding;
    private Binding? _displaySetterBinding;
    private Type? _displayGetterItemType;
    private Type? _displaySetterItemType;

    /// <summary>
    /// Gets the property path for the binding.
    /// </summary>
    internal string? PropertyPath => Binding?.Path?.Path;

    /// <summary>
    /// Gets or sets the binding for the column.
    /// </summary>
    public virtual Binding Binding
    {
        get;
        set
        {
            if (field != value)
            {
                if (value is not null)
                {
                    value.Mode = BindingMode.TwoWay;

                    if (value.UpdateSourceTrigger == UpdateSourceTrigger.Default)
                    {
                        value.UpdateSourceTrigger = UpdateSourceTrigger.Explicit;
                    }
                }

                field = value!;
            }
        }
    } = new();

    /// <summary>
    /// Gets or sets the optional data binding used to perform operations on cell content, for example sorting, filtering and exporting.
    /// If no explicit operation binding is set, the column's <see cref="Binding"/> is returned as a fallback.
    /// </summary>
    public override Binding? OperationContentBinding
    {
        get => base.OperationContentBinding ?? Binding;
        set => base.OperationContentBinding = value;
    }

    /// <summary>
    /// Gets the value <see cref="Binding"/> gives a cell's element for an item, converter applied.
    /// </summary>
    internal virtual object? GetDisplayValue(object? dataItem)
    {
        if (dataItem is null)
        {
            return null;
        }

        // The operation binding is this binding unless the app set another, and the base class caches its getter.
        if (ReferenceEquals(OperationContentBinding, Binding))
        {
            return GetCellContent(dataItem);
        }

        var binding = Binding;

        // Reading the path makes a WinRT object each time, so it is read once per binding, not per cell.
        if (!ReferenceEquals(binding, _displayGetterBinding) || (_displayValueGetter is null && dataItem.GetType() != _displayGetterItemType))
        {
            var path = PropertyPath;

            _displayGetterBinding = binding;
            _displayGetterItemType = dataItem.GetType();
            _displayValueGetter = string.IsNullOrWhiteSpace(path) ? null : dataItem.GetCompiledValueGetter(path!);
        }

        var value = _displayValueGetter is null ? dataItem : _displayValueGetter(dataItem);

        return binding.Converter is { } converter
            ? converter.Convert(value, typeof(object), binding.ConverterParameter, binding.ConverterLanguage)
            : value;
    }

    /// <summary>
    /// Sets the property <see cref="Binding"/> reads on an item, converting the value to the property's type.
    /// </summary>
    internal virtual bool SetDisplayValue(object? dataItem, object? value)
    {
        if (dataItem is null)
        {
            return false;
        }

        try
        {
            var binding = Binding;

            if (!ReferenceEquals(binding, _displaySetterBinding) || (_displayValueSetter is null && dataItem.GetType() != _displaySetterItemType))
            {
                var path = PropertyPath;

                _displaySetterBinding = binding;
                _displaySetterItemType = dataItem.GetType();
                _displayValueSetter = string.IsNullOrWhiteSpace(path) ? null : dataItem.GetCompiledValueSetter(path!);
            }

            if (_displayValueSetter is null)
            {
                return false;
            }

            if (binding.Converter is { } converter)
            {
                value = converter.ConvertBack(value, typeof(object), binding.ConverterParameter, binding.ConverterLanguage);
            }

            _displayValueSetter(dataItem, value);
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"TableViewBoundColumn: SetDisplayValue failed: {ex}");
            return false;
        }
    }

    /// <inheritdoc/>
    internal override string? GetFindText(object? dataItem)
    {
        return GetDisplayValue(dataItem)?.ToString();
    }

    /// <inheritdoc/>
    internal override bool SetFindText(object? dataItem, string text)
    {
        return SetDisplayValue(dataItem, text);
    }

    /// <summary>
    /// Gets the style given to a cell's element when <see cref="ElementStyle"/> is not set, for a column whose
    /// element needs one. The other columns set their defaults on the element, which costs less per cell.
    /// </summary>
    /// <remarks>
    /// Null for an element of another type than the column's own, which a derived column may generate.
    /// </remarks>
    internal virtual Style? GetDefaultElementStyle(FrameworkElement element) => null;

    /// <summary>
    /// Handles changes to the ElementStyle property.
    /// </summary>
    private static void OnElementStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableViewColumn column && column.OwningCollection is { })
        {
            column.OwningCollection.HandleColumnPropertyChanged(column, nameof(ElementStyle));
        }
    }

    /// <summary>
    /// Handles changes to the EditingElementStyle property.
    /// </summary>
    private static void OnEditingElementStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableViewColumn column && column.OwningCollection is { })
        {
            column.OwningCollection.HandleColumnPropertyChanged(column, nameof(EditingElementStyle));
        }
    }

    /// <summary>
    /// Gets or sets the style that is used when rendering the element that the column
    /// displays for a cell that is not in editing mode.
    /// </summary>
    /// <remarks>
    /// A style set here replaces the defaults of a built-in column's element, such as its margin. Base it on the
    /// column's default style in <c>Themes/TableViewColumnStyles.xaml</c> to keep them.
    /// </remarks>
    public Style ElementStyle
    {
        get => (Style)GetValue(ElementStyleProperty);
        set => SetValue(ElementStyleProperty, value);
    }

    /// <summary>
    /// Gets or sets the style that is used when rendering the element that the column
    /// displays for a cell in editing mode.
    /// </summary>
    /// <remarks>
    /// A style set here replaces the defaults of a built-in column's editing element. Base it on the column's
    /// default style in <c>Themes/TableViewColumnStyles.xaml</c> to keep them.
    /// </remarks>
    public Style EditingElementStyle
    {
        get => (Style)GetValue(EditingElementStyleProperty);
        set => SetValue(EditingElementStyleProperty, value);
    }

    /// <summary>
    /// Identifies the <see cref="ElementStyle"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ElementStyleProperty = DependencyProperty.Register(nameof(ElementStyle), typeof(Style), typeof(TableViewBoundColumn), new PropertyMetadata(null, OnElementStyleChanged));

    /// <summary>
    /// Identifies the <see cref="EditingElementStyle"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty EditingElementStyleProperty = DependencyProperty.Register(nameof(EditingElementStyle), typeof(Style), typeof(TableViewBoundColumn), new PropertyMetadata(null, OnEditingElementStyleChanged));
}
