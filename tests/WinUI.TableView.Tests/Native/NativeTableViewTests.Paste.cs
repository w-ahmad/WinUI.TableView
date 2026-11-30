using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace WinUI.TableView.Tests;

public partial class NativeTableViewTests
{
    [UITestMethod]
    public void A_Paste_Reports_Whether_The_Row_Took_The_Value()
    {
        var source = CreateSource(2);
        var table = CreateTable(source);
        var row = (Row)source[1];
        var when = new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.Zero);

        Assert.IsTrue(Paste(table, nameof(Row.Value), row, "77"));
        Assert.AreEqual(77, row.Value);
        Assert.IsFalse(Paste(table, nameof(Row.Value), row, "abc"));
        Assert.IsFalse(Paste(table, nameof(Row.Value), row, "12abc"));
        Assert.IsFalse(Paste(table, nameof(Row.Value), row, string.Empty));
        Assert.AreEqual(77, row.Value);

        Assert.IsTrue(Paste(table, nameof(Row.Amount), row, 1.5.ToString(CultureInfo.CurrentCulture)));
        Assert.AreEqual(1.5, row.Amount);
        Assert.IsFalse(Paste(table, nameof(Row.Amount), row, "much"));
        Assert.AreEqual(1.5, row.Amount);

        Assert.IsTrue(Paste(table, nameof(Row.Flag), row, "True"));
        Assert.IsTrue(row.Flag);
        Assert.IsFalse(Paste(table, nameof(Row.Flag), row, "maybe"));
        Assert.IsTrue(row.Flag);

        Assert.IsTrue(Paste(table, nameof(Row.Text), row, "hello"));
        Assert.AreEqual("hello", row.Text);
        Assert.IsTrue(Paste(table, nameof(Row.Text), row, string.Empty));
        Assert.AreEqual(string.Empty, row.Text);

        Assert.IsTrue(Paste(table, nameof(Row.When), row, when.ToString(CultureInfo.CurrentCulture)));
        Assert.AreEqual(when, row.When);
        Assert.IsFalse(Paste(table, nameof(Row.When), row, "someday"));
        Assert.AreEqual(when, row.When);

        Assert.IsTrue(Paste(table, nameof(Row.Span), row, "01:30:00"));
        Assert.AreEqual(TimeSpan.FromMinutes(90), row.Span);
        Assert.IsFalse(Paste(table, nameof(Row.Span), row, "a while"));
        Assert.AreEqual(TimeSpan.FromMinutes(90), row.Span);
    }

    [UITestMethod]
    public void A_Paste_Fails_For_A_Read_Only_Property_And_A_Path_That_Is_Not_There()
    {
        var source = CreateSource(2);
        var table = CreateTable(source);
        var row = (Row)source[0];

        Assert.IsFalse(Paste(table, nameof(Row.Name), row, "Renamed"));
        Assert.IsFalse(Paste(table, nameof(Row.Name), row, string.Empty));
        Assert.AreEqual("Row0", row.Name);
        Assert.IsFalse(Paste(table, nameof(Row.Parity), row, "Odd"));

        Assert.IsFalse(Paste(table, "Missing", row, "1"));
        Assert.IsFalse(Paste(table, "Missing", row, string.Empty));
        Assert.IsFalse(Paste(table, "Missing.Deeper", row, string.Empty));
        Assert.IsFalse(Paste(table, nameof(Row.Name) + ".Missing", row, string.Empty));
    }

    [UITestMethod]
    public void A_Paste_Into_A_Nullable_Reports_What_Happened()
    {
        var source = CreateSource(2);
        var table = CreateTable(source);
        var row = (Row)source[0];

        Assert.IsTrue(Paste(table, nameof(Row.Maybe), row, "5"));
        Assert.AreEqual(5, row.Maybe);

        Assert.IsTrue(Paste(table, nameof(Row.Maybe), row, "8"));
        Assert.AreEqual(8, row.Maybe);
        Assert.IsFalse(Paste(table, nameof(Row.Maybe), row, "eight"));
        Assert.AreEqual(8, row.Maybe);

        // Whether empty text clears it is the binding's call; the result has to say what happened.
        var cleared = Paste(table, nameof(Row.Maybe), row, string.Empty);
        Assert.AreEqual(row.Maybe is null, cleared);

        // Empty text into a nullable that holds nothing leaves it as it is, which is what was asked.
        row.Maybe = null;
        Assert.IsTrue(Paste(table, nameof(Row.Maybe), row, string.Empty));
        Assert.IsNull(row.Maybe);
    }

    [UITestMethod]
    public void A_Paste_A_Setter_Adjusts_Still_Counts()
    {
        var source = CreateSource(1);
        var table = CreateTable(source);
        var row = (Row)source[0];

        Assert.IsTrue(Paste(table, nameof(Row.Capped), row, "500"));
        Assert.AreEqual(100, row.Capped);
        Assert.IsTrue(Paste(table, nameof(Row.Trimmed), row, "  padded  "));
        Assert.AreEqual("padded", row.Trimmed);
    }

    [UITestMethod]
    public void A_Paste_Goes_Through_The_Converter_And_Fails_With_It()
    {
        var source = CreateSource(2);
        var table = CreateTable(source);
        var row = (Row)source[0];
        var column = new Native.TableViewTextColumn
        {
            Binding = new Binding { Path = new PropertyPath(nameof(Row.Value)), Converter = new HashConverter() },
        };
        table.Columns.Add(column);

        Assert.IsTrue(column.SetClipboardContent(row, "#42"));
        Assert.AreEqual(42, row.Value);
        Assert.IsFalse(column.SetClipboardContent(row, "42"));
        Assert.AreEqual(42, row.Value);
    }

    [UITestMethod]
    public void A_Paste_Does_Not_Keep_The_Row()
    {
        var source = CreateSource(1);
        var table = CreateTable(source);
        var reference = PasteAndDrop(table, source);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.IsFalse(reference.TryGetTarget(out _));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<object> PasteAndDrop(Native.TableView table, TestVector source)
    {
        var row = source[0];
        Assert.IsTrue(Paste(table, nameof(Row.Value), row, "5"));
        Assert.AreEqual(5, table.Columns[0].GetCellContent(row));
        source.Clear();

        return new WeakReference<object>(row);
    }

    private static bool Paste(Native.TableView table, string path, object row, string text)
    {
        var column = new Native.TableViewTextColumn { Binding = new Binding { Path = new PropertyPath(path) } };
        table.Columns.Add(column);

        try
        {
            return column.SetClipboardContent(row, text);
        }
        finally
        {
            table.Columns.Remove(column);
        }
    }

    // Shows a number as "#n" and takes only that form back.
    private sealed partial class HashConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language) => "#" + value;

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return value is string text && text.StartsWith('#') ? int.Parse(text[1..], CultureInfo.InvariantCulture) : throw new FormatException();
        }
    }
}
