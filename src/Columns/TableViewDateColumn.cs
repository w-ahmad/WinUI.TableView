using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using System;
using Windows.Globalization.DateTimeFormatting;
using Windows.System.UserProfile;
using WinUI.TableView.Controls;
using WinUI.TableView.Extensions;
using WinUI.TableView.Helpers;
using DayOfWeek = Windows.Globalization.DayOfWeek;

namespace WinUI.TableView;

/// <summary>
/// Represents a column in a TableView that displays a date.
/// </summary>
[StyleTypedProperty(Property = nameof(ElementStyle), StyleTargetType = typeof(TextBlock))]
[StyleTypedProperty(Property = nameof(EditingElementStyle), StyleTargetType = typeof(TableViewDatePicker))]
public partial class TableViewDateColumn : TableViewBoundColumn
{
    /// <summary>
    /// Initializes a new instance of the TableViewDateColumn class.
    /// </summary>
    public TableViewDateColumn()
    {
#if WINDOWS
        var languages = GlobalizationPreferences.Languages;
        var patterns = languages.Count > 0 ? new DateTimeFormatter("shortdate", languages).Patterns : null;
        DateFormat = patterns?.Count > 0 ? patterns[0] : "shortdate"; 
#else
        DateFormat = DateTimeFormatter.ShortDate.Patterns[0];
#endif
    }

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

        textBlock.SetValue(DateTimeFormatHelper.FormatProperty, DateFormat);
        textBlock.SetBinding(DateTimeFormatHelper.ValueProperty, Binding);

        return textBlock;
    }

    /// <inheritdoc/>
    internal override string? GetFindText(object? dataItem)
    {
        return DateTimeFormatHelper.FormatFindText(GetDisplayValue(dataItem), DateFormat);
    }

    /// <inheritdoc/>
    internal override void UpdateElementFormat(TableViewCell cell)
    {
        if (cell.Content is TextBlock textBlock)
        {
            textBlock.SetValue(DateTimeFormatHelper.FormatProperty, DateFormat);
        }
    }

    /// <summary>
    /// Generates a TableViewDatePicker element for editing the cell.
    /// </summary>
    /// <param name="cell">The cell for which the editing element is generated.</param>
    /// <param name="dataItem">The data item associated with the cell.</param>
    /// <returns>A TableViewDatePicker element.</returns>
    public override FrameworkElement GenerateEditingElement(TableViewCell cell, object? dataItem)
    {
        var timePicker = new TableViewDatePicker
        {
            MinDate = MinDate,
            MaxDate = MaxDate,
            DateFormat = DateFormat,
            IsTodayHighlighted = IsTodayHighlighted,
            IsGroupLabelVisible = IsGroupLabelVisible,
            IsOutOfScopeEnabled = IsOutOfScopeEnabled,
            PlaceholderText = PlaceHolderText ?? TableViewLocalizedStrings.DatePickerPlaceholder,
            DayOfWeekFormat = DayOfWeekFormat,
            FirstDayOfWeek = FirstDayOfWeek,
            SourceType = GetSourcePropertyType(dataItem),
        };

        if (EditingElementStyle is null)
        {
            timePicker.VerticalAlignment = VerticalAlignment.Stretch;
            timePicker.HorizontalAlignment = HorizontalAlignment.Stretch;
        }

        timePicker.SetBinding(TableViewDatePicker.SelectedDateProperty, Binding);

        return timePicker;
    }

    /// <inheritdoc/>
    protected internal override object? PrepareCellForEdit(TableViewCell cell, RoutedEventArgs routedEvent)
    {
        if (cell.Content is TableViewDatePicker datePicker)
        {
            return datePicker.SelectedDate;
        }

        return base.PrepareCellForEdit(cell, routedEvent);
    }

    /// <inheritdoc/>
    protected internal override void EndCellEditing(TableViewCell cell, object? dataItem, TableViewEditAction editAction, object? uneditedValue)
    {
        if (cell.Content is TableViewDatePicker datePicker)
        {
            if (editAction == TableViewEditAction.Commit)
            {
                var bindingExpression = datePicker.GetBindingExpression(TableViewDatePicker.SelectedDateProperty);
                bindingExpression?.UpdateSource();
            }
        }
    }

    /// <summary>
    /// Gets the type of the source property.
    /// </summary>
    /// <param name="dataItem">The data item associated with the cell.</param>
    /// <returns>The type of the source property.</returns>
    private Type? GetSourcePropertyType(object? dataItem)
    {
        if (Binding is not null && dataItem is not null)
        {
            var type = dataItem.GetType();

            if (!string.IsNullOrEmpty(PropertyPath))
            {
                var propertyInfo = type.GetProperty(PropertyPath);
                if (propertyInfo is not null)
                {
                    type = propertyInfo.PropertyType;
                }
            }

            if (type.IsDateOnly() || type.IsDateTime() || type.IsDateTimeOffset())
            {
                return type;
            }
        }

        return typeof(DateTimeOffset);
    }

    /// <summary>
    /// Gets or sets the date format for the column.
    /// </summary>
    public string? DateFormat
    {
        get => (string?)GetValue(DateFormatProperty);
        set => SetValue(DateFormatProperty, value);
    }

    /// <summary>
    /// Gets or sets the minimum date for the date picker.
    /// </summary>
    public DateTimeOffset MinDate
    {
        get => (DateTimeOffset)GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }

    /// <summary>
    /// Gets or sets the maximum date for the date picker.
    /// </summary>
    public DateTimeOffset MaxDate
    {
        get => (DateTimeOffset)GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether today's date is highlighted in date picker.
    /// </summary>
    public bool IsTodayHighlighted
    {
        get => (bool)GetValue(IsTodayHighlightedProperty);
        set => SetValue(IsTodayHighlightedProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether out-of-scope dates are enabled in date picker.
    /// </summary>
    public bool IsOutOfScopeEnabled
    {
        get => (bool)GetValue(IsOutOfScopeEnabledProperty);
        set => SetValue(IsOutOfScopeEnabledProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the group label is visible in date picker.
    /// </summary>
    public bool IsGroupLabelVisible
    {
        get => (bool)GetValue(IsGroupLabelVisibleProperty);
        set => SetValue(IsGroupLabelVisibleProperty, value);
    }

    /// <summary>
    /// Gets or sets the placeholder text for the date picker in date picker.
    /// </summary>
    public string? PlaceHolderText
    {
        get => (string?)GetValue(PlaceHolderTextProperty);
        set => SetValue(PlaceHolderTextProperty, value);
    }

    /// <summary>
    /// Gets or sets the format for the day of the week in date picker.
    /// </summary>
    public string DayOfWeekFormat
    {
        get => (string)GetValue(DayOfWeekFormatProperty);
        set => SetValue(DayOfWeekFormatProperty, value);
    }

    /// <summary>
    /// Gets or sets the first day of the week in date picker.
    /// </summary>
    public DayOfWeek FirstDayOfWeek
    {
        get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }

    /// <summary>
    /// Identifies the FirstDayOfWeek dependency property.
    /// </summary>
    public static readonly DependencyProperty FirstDayOfWeekProperty = DependencyProperty.Register(nameof(FirstDayOfWeek), typeof(DayOfWeek), typeof(TableViewDateColumn), new PropertyMetadata(DayOfWeek.Sunday));

    /// <summary>
    /// Identifies the DayOfWeekFormat dependency property.
    /// </summary>
    public static readonly DependencyProperty DayOfWeekFormatProperty = DependencyProperty.Register(nameof(DayOfWeekFormat), typeof(string), typeof(TableViewDateColumn), new PropertyMetadata(string.Empty));

    /// <summary>
    /// Identifies the PlaceHolderText dependency property.
    /// </summary>
    public static readonly DependencyProperty PlaceHolderTextProperty = DependencyProperty.Register(nameof(PlaceHolderText), typeof(string), typeof(TableViewDateColumn), new PropertyMetadata(null));

    /// <summary>
    /// Identifies the IsGroupLabelVisible dependency property.
    /// </summary>
    public static readonly DependencyProperty IsGroupLabelVisibleProperty = DependencyProperty.Register(nameof(IsGroupLabelVisible), typeof(bool), typeof(TableViewDateColumn), new PropertyMetadata(true));

    /// <summary>
    /// Identifies the IsOutOfScopeEnabled dependency property.
    /// </summary>
    public static readonly DependencyProperty IsOutOfScopeEnabledProperty = DependencyProperty.Register(nameof(IsOutOfScopeEnabled), typeof(bool), typeof(TableViewDateColumn), new PropertyMetadata(true));

    /// <summary>
    /// Identifies the IsTodayHighlighted dependency property.
    /// </summary>
    public static readonly DependencyProperty IsTodayHighlightedProperty = DependencyProperty.Register(nameof(IsTodayHighlighted), typeof(bool), typeof(TableViewDateColumn), new PropertyMetadata(true));

    /// <summary>
    /// Identifies the MinDate dependency property.
    /// </summary>
    public static readonly DependencyProperty MinDateProperty = DependencyProperty.Register(nameof(MinDate), typeof(DateTimeOffset), typeof(TableViewDateColumn), new PropertyMetadata(DateTimeOffset.MinValue));

    /// <summary>
    /// Identifies the MaxDate dependency property.
    /// </summary>
    public static readonly DependencyProperty MaxDateProperty = DependencyProperty.Register(nameof(MaxDate), typeof(DateTimeOffset), typeof(TableViewDateColumn), new PropertyMetadata(DateTimeOffset.MaxValue));

    /// <summary>
    /// Identifies the DateFormat dependency property.
    /// </summary>
    public static readonly DependencyProperty DateFormatProperty = DependencyProperty.Register(nameof(DateFormat), typeof(string), typeof(TableViewDateColumn), new PropertyMetadata("shortdate", OnDateFormatChanged));

    /// <summary>
    /// Handles changes to the DateFormat property.
    /// </summary>
    private static void OnDateFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableViewDateColumn column)
        {
            column.OwningCollection?.HandleColumnPropertyChanged(column, nameof(DateFormat));
        }
    }
}
