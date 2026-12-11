using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace WinUI.TableView;

/// <summary>
/// Represents a column in a TableView that is bound to a data source.
/// </summary>
public abstract class TableViewBoundColumn : TableViewColumn
{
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
