using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Windows.Globalization.DateTimeFormatting;
using Windows.System.UserProfile;
using WinUI.TableView.Extensions;

namespace WinUI.TableView.Helpers;

/// <summary>
/// Provides helper methods for formatting Date and Time values.
/// </summary>
internal static class DateTimeFormatHelper
{
    private const string _12HourClock = "12HourClock";
    private const string _24HourClock = "24HourClock";
    private const int MaxFindTexts = 4096;
    private static readonly Dictionary<(string Format, string? Clock), DateTimeFormatter> _formatters = [];

    [ThreadStatic]
    private static Dictionary<(string Format, int Kind, long Value, long Offset), string?>? t_findTexts;

    /// <summary>
    /// Sets the formatted text for a TextBlock based on its value and format.
    /// </summary>
    /// <param name="textBlock">The TextBlock to set the formatted text for.</param>
    private static void SetFormattedText(TextBlock textBlock)
    {
        try
        {
            textBlock.Text = FormatValue(GetValue(textBlock), GetFormat(textBlock));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Unable to format value. Error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Formats a date or time value the way a cell shows it.
    /// </summary>
    /// <exception cref="FormatException">The value is not a date or time the format applies to.</exception>
    internal static string? FormatValue(object? value, string format)
    {
        if (value is not null && format is _12HourClock or _24HourClock)
        {
            var formatter = GetDateTimeFormatter("shorttime", format);
            var dateTimeOffset = value switch
            {
                TimeSpan timeSpan => timeSpan.ToDateTimeOffset(),
                TimeOnly timeOnly => timeOnly.ToDateTimeOffset(),
                DateTime dateTime => dateTime.ToDateTimeOffset(),
                DateTimeOffset => (DateTimeOffset)value,
                _ => throw new FormatException()
            };

            return formatter.Format(dateTimeOffset);
        }
        else if (value is not null)
        {
            var formatter = GetDateTimeFormatter(format);

            var dateTimeOffset = value switch
            {
                DateOnly dateOnly => dateOnly.ToDateTimeOffset(),
                DateTime dateTime => dateTime.ToDateTimeOffset(),
                DateTimeOffset => (DateTimeOffset)value,
                _ => throw new FormatException()
            };

            return formatter.Format(dateTimeOffset);
        }

        return null;
    }

    /// <summary>
    /// Formats a date or time value as the text find and replace searches: what the cell shows, without the
    /// invisible direction marks the system formatter puts around the parts of a date.
    /// </summary>
    internal static string? FormatFindText(object? value, string? format)
    {
        if (value is null || format is null)
        {
            return null;
        }

        // The system formatter takes far longer than a search of the text, and a column repeats its values.
        (string Format, int Kind, long Value, long Offset) key = value switch
        {
            DateTimeOffset dateTimeOffset => (format, 1, dateTimeOffset.Ticks, dateTimeOffset.Offset.Ticks),
            DateTime dateTime => (format, 2, dateTime.Ticks, (long)dateTime.Kind),
            DateOnly dateOnly => (format, 3, dateOnly.DayNumber, 0),
            TimeOnly timeOnly => (format, 4, timeOnly.Ticks, 0),
            TimeSpan timeSpan => (format, 5, timeSpan.Ticks, 0),
            _ => (format, 0, 0, 0)
        };

        if (key.Kind is 0)
        {
            return FormatFindTextCore(value, format);
        }

        var texts = t_findTexts ??= [];

        if (!texts.TryGetValue(key, out var found))
        {
            if (texts.Count >= MaxFindTexts)
            {
                texts.Clear();
            }

            texts[key] = found = FormatFindTextCore(value, format);
        }

        return found;
    }

    private static string? FormatFindTextCore(object value, string format)
    {
        string? text;

        try
        {
            text = FormatValue(value, format);
        }
        catch (FormatException)
        {
            return null;
        }

        return text is null || text.AsSpan().IndexOfAny('\u200E', '\u200F') < 0
            ? text
            : text.Replace("\u200E", string.Empty, StringComparison.Ordinal).Replace("\u200F", string.Empty, StringComparison.Ordinal);
    }

    /// <summary>
    /// Gets a DateTimeFormatter for the specified format and clock.
    /// </summary>
    internal static DateTimeFormatter GetDateTimeFormatter(string strFormat, string? strClock = null)
    {
        if (_formatters.TryGetValue((strFormat, strClock), out var cacheFormatter))
        {
            return cacheFormatter;
        }

        var formatter = new DateTimeFormatter(strFormat);
        var result = new DateTimeFormatter(
             strFormat,
             formatter.Languages,
             formatter.GeographicRegion,
             formatter.Calendar,
             strClock ?? formatter.Clock);

#if !WINDOWS
        if (strFormat is "shorttime")
        {
            var longDateFormat = new DateTimeFormatter("longdate").Patterns[0];
            var timeFormat = result.Patterns[0].Replace(longDateFormat, "").Trim();

            result = new DateTimeFormatter(
             timeFormat,
             formatter.Languages,
             formatter.GeographicRegion,
             formatter.Calendar,
             strClock ?? formatter.Clock);
        }
#endif

        _formatters[(strFormat, strClock)] = result;

        return result;
    }

    /// <summary>
    /// Handles changes to the Value attached property.
    /// </summary>
    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBlock textBlock)
        {
            SetFormattedText(textBlock);
        }
    }

    /// <summary>
    /// Handles changes to the Format attached property.
    /// </summary>
    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBlock textBlock)
        {
            SetFormattedText(textBlock);
        }
    }

    /// <summary>
    /// Gets the value of the Value attached property.
    /// </summary>
    public static object GetValue(DependencyObject obj)
    {
        return obj.GetValue(ValueProperty);
    }

    /// <summary>
    /// Sets the value of the Value attached property.
    /// </summary>
    public static void SetValue(DependencyObject obj, object value)
    {
        obj.SetValue(ValueProperty, value);
    }

    /// <summary>
    /// Gets the value of the Format attached property.
    /// </summary>
    public static string GetFormat(DependencyObject obj)
    {
        return (string)obj.GetValue(FormatProperty);
    }

    /// <summary>
    /// Sets the value of the Format attached property.
    /// </summary>
    public static void SetFormat(DependencyObject obj, string value)
    {
        obj.SetValue(FormatProperty, value);
    }

    /// <summary>
    /// Identifies the Value attached property.
    /// </summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(object), typeof(DateTimeFormatHelper), new PropertyMetadata(default, OnValueChanged));

    /// <summary>
    /// Identifies the Format attached property.
    /// </summary>
    public static readonly DependencyProperty FormatProperty = DependencyProperty.RegisterAttached("Format", typeof(string), typeof(DateTimeFormatHelper), new PropertyMetadata(default, OnFormatChanged));
}
