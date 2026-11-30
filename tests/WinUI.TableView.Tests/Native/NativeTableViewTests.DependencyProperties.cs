using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;

namespace WinUI.TableView.Tests;

public partial class NativeTableViewTests
{
    [UITestMethod]
    public void Every_Dependency_Property_Starts_At_The_Table_Value()
    {
        var table = CreateTable(CreateSource(3));
        var mismatches = new List<string>();

        foreach (var (name, property) in DependencyProperties())
        {
            var expected = typeof(Native.TableView).GetProperty(name)!.GetValue(table);
            var actual = table.GetValue(property);

            if (!Equals(expected, actual))
            {
                mismatches.Add($"{name}: {actual ?? "null"} instead of {expected ?? "null"}");
            }
        }

        Assert.AreEqual(0, mismatches.Count, string.Join("; ", mismatches));
    }

    [UITestMethod]
    public void A_Dependency_Property_Change_Updates_The_Properties_That_Follow_It()
    {
        var source = CreateSource(5);
        var table = CreateTable(source);

        table.SetValue(Native.TableView.SelectedIndexProperty, 2);

        Assert.AreEqual(2, table.Inner.SelectedIndex);
        Assert.AreSame(source[2], table.GetValue(Native.TableView.SelectedItemProperty));

        table.SetValue(Native.TableView.SelectedItemProperty, source[4]);

        Assert.AreEqual(4, table.GetValue(Native.TableView.SelectedIndexProperty));
        Assert.AreEqual(4, table.SelectedIndex);
    }

    [UITestMethod]
    public void A_Value_The_Table_Rejects_Does_Not_Stay_In_The_Dependency_Property()
    {
        var source = CreateSource(3);
        var table = CreateTable(source);

        table.SetValue(Native.TableView.SelectedIndexProperty, 99);

        Assert.AreEqual(table.Inner.SelectedIndex, table.GetValue(Native.TableView.SelectedIndexProperty));

        table.SetValue(Native.TableView.SelectedItemProperty, new Row("Stranger", 0));

        Assert.IsNull(table.Inner.SelectedItem);
        Assert.IsNull(table.GetValue(Native.TableView.SelectedItemProperty));
    }

    [UITestMethod]
    public void Setters_SetValue_And_ClearValue_Agree()
    {
        var table = CreateTable(CreateSource(3));
        var initial = table.RowHeight;

        table.RowHeight = 60d;
        Assert.AreEqual(60d, table.GetValue(Native.TableView.RowHeightProperty));

        table.SetValue(Native.TableView.RowHeightProperty, 50d);
        Assert.AreEqual(50d, table.RowHeight);
        Assert.AreEqual(50d, table.Inner.RowHeight);

        table.ClearValue(Native.TableView.RowHeightProperty);
        Assert.AreEqual(initial, table.RowHeight);
        Assert.AreEqual(initial, table.Inner.RowHeight);
        Assert.AreEqual(initial, table.GetValue(Native.TableView.RowHeightProperty));

        table.SetValue(Native.TableView.CornerButtonModeProperty, Native.TableViewCornerButtonMode.SelectAll);
        Assert.AreEqual(TableViewCornerButtonMode.SelectAll, table.Inner.CornerButtonMode);

        table.ClearValue(Native.TableView.CornerButtonModeProperty);
        Assert.AreEqual(TableViewCornerButtonMode.Options, table.Inner.CornerButtonMode);
        Assert.AreEqual(Native.TableViewCornerButtonMode.Options, table.GetValue(Native.TableView.CornerButtonModeProperty));
    }

    [UITestMethod]
    public void A_Style_Setter_Reaches_The_Table()
    {
        var table = CreateTable(CreateSource(3));
        var initial = table.RowHeight;
        var style = new Style(typeof(Microsoft.UI.Xaml.Controls.UserControl));
        style.Setters.Add(new Setter(Native.TableView.RowHeightProperty, 48d));
        style.Setters.Add(new Setter(Native.TableView.CanFilterColumnsProperty, false));

        table.Style = style;
        Assert.AreEqual(48d, table.Inner.RowHeight);
        Assert.IsFalse(table.Inner.CanFilterColumns);
        Assert.AreEqual(48d, table.GetValue(Native.TableView.RowHeightProperty));

        table.Style = null;
        Assert.AreEqual(initial, table.Inner.RowHeight);
        Assert.IsTrue(table.Inner.CanFilterColumns);
    }

    [UITestMethod]
    public void A_Value_Set_While_The_Property_Follows_The_Table_Reaches_The_Table()
    {
        var table = CreateTable(CreateSource(5));
        var answered = false;
        table.RegisterPropertyChangedCallback(Native.TableView.SelectedIndexProperty, (_, _) =>
        {
            if (!answered && table.SelectedIndex == 3)
            {
                answered = true;
                table.SetValue(Native.TableView.SelectedIndexProperty, 1);
            }
        });

        table.Inner.SelectedIndex = 3;

        Assert.IsTrue(answered);
        Assert.AreEqual(1, table.Inner.SelectedIndex);
        Assert.AreEqual(1, table.GetValue(Native.TableView.SelectedIndexProperty));
    }

    [UITestMethod]
    public void A_Two_Way_Binding_Follows_The_Table_And_Drives_It()
    {
        var source = CreateSource(5);
        var table = CreateTable(source);
        var holder = new Holder();
        BindingOperations.SetBinding(table, Native.TableView.SelectedIndexProperty, new Binding
        {
            Source = holder,
            Path = new PropertyPath(nameof(Holder.Index)),
            Mode = BindingMode.TwoWay,
        });

        table.Inner.SelectedIndex = 3;
        Assert.AreEqual(3, holder.Index);

        holder.Index = 1;
        Assert.AreEqual(1, table.Inner.SelectedIndex);
        Assert.AreSame(source[1], table.GetValue(Native.TableView.SelectedItemProperty));

        table.SelectedItem = source[4];
        Assert.AreEqual(4, holder.Index);
    }

    private static IEnumerable<(string Name, DependencyProperty Property)> DependencyProperties()
    {
        return typeof(Native.TableView)
            .GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(x => x.PropertyType == typeof(DependencyProperty) && x.Name != nameof(Native.TableView.ItemsSourceProperty))
            .Select(x => (x.Name[..^"Property".Length], (DependencyProperty)x.GetValue(null)!));
    }

    private sealed partial class Holder : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int Index
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Index)));
            }
        } = -1;
    }
}
