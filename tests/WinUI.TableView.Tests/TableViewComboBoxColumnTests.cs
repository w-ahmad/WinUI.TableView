using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
#if WINDOWS
using WinUI.TableView.Collections;
#endif

namespace WinUI.TableView.Tests;

[TestClass]
public class TableViewComboBoxColumnTests
{
    [UITestMethod]
    public async Task TableViewComboBoxColumn_GeneratesDisplayAndEditingElements()
    {
        var options = new List<ColumnTestOptionItem>
        {
            new() { Id = 1, Name = "One" },
            new() { Id = 2, Name = "Two" }
        };

        var item = new ColumnTestItem
        {
            SelectedOption = options[1],
            SelectedOptionId = options[1].Id,
            SelectedOptionText = options[1].Name
        };

        var column = new TableViewComboBoxColumn
        {
            Binding = new Binding { Path = new PropertyPath(nameof(ColumnTestItem.SelectedOption)) },
            DisplayMemberPath = nameof(ColumnTestOptionItem.Name),
            SelectedValuePath = nameof(ColumnTestOptionItem.Id),
            ItemsSource = options,
            IsEditable = true,
            TextBinding = new Binding { Path = new PropertyPath(nameof(ColumnTestItem.SelectedOptionText)), Mode = BindingMode.OneWay },
            SelectedValueBinding = new Binding { Path = new PropertyPath(nameof(ColumnTestItem.SelectedOptionId)), Mode = BindingMode.OneWay }
        };

        Assert.AreEqual(BindingMode.TwoWay, column.TextBinding!.Mode);
        Assert.AreEqual(BindingMode.TwoWay, column.SelectedValueBinding!.Mode);

        var element = (TextBlock)column.GenerateElement(new TableViewCell(), item);
        var editingElement = (ComboBox)column.GenerateEditingElement(new TableViewCell(), item);

        Assert.IsNotNull(element.GetBindingExpression(FrameworkElement.DataContextProperty));
        Assert.IsNotNull(element.GetBindingExpression(TextBlock.TextProperty));
        Assert.AreEqual(new Thickness(12, 0, 12, 0), element.Margin);

        try
        {
            editingElement.DataContext = item;
            await UnitTestApp.Current.MainWindow.LoadTestContentAsync(editingElement);
            Assert.AreSame(options, editingElement.ItemsSource);
            Assert.AreEqual(nameof(ColumnTestOptionItem.Name), editingElement.DisplayMemberPath);
            Assert.AreEqual(nameof(ColumnTestOptionItem.Id), editingElement.SelectedValuePath);
            Assert.IsTrue(editingElement.IsEditable);
            Assert.AreSame(options[1], editingElement.SelectedItem);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(editingElement);
        }

        var cell = new TableViewCell { Content = editingElement };
        Assert.AreSame(options[1], column.PrepareCellForEdit(cell, new RoutedEventArgs()));
    }

    [UITestMethod]
    public async Task TableViewComboBoxColumn_GeneratesDisplayElementWithoutDisplayMemberPath()
    {
        var item = new ColumnTestItem { SelectedOptionText = "Direct text" };
        var column = new TableViewComboBoxColumn
        {
            Binding = new Binding { Path = new PropertyPath(nameof(ColumnTestItem.SelectedOptionText)) }
        };

        var element = (TextBlock)column.GenerateElement(new TableViewCell(), item);

        try
        {
            element.DataContext = item;
            await UnitTestApp.Current.MainWindow.LoadTestContentAsync(element);
            Assert.AreEqual("Direct text", element.Text);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(element);
        }
    }

    [UITestMethod]
    public void TableViewComboBoxColumn_GenerateEditingElement_DoesNotBindOptionalProperties_WhenUnset()
    {
        var column = new TableViewComboBoxColumn
        {
            Binding = new Binding { Path = new PropertyPath(nameof(ColumnTestItem.SelectedOptionText)) }
        };

        var editingElement = (ComboBox)column.GenerateEditingElement(new TableViewCell(), new ColumnTestItem());

        Assert.IsNull(editingElement.GetBindingExpression(ComboBox.TextProperty));
        Assert.IsNull(editingElement.GetBindingExpression(Selector.SelectedValueProperty));
        Assert.AreEqual(HorizontalAlignment.Stretch, editingElement.HorizontalAlignment);
    }

#if WINDOWS
    [UITestMethod]
    public void BindableListAdapter_LeavesASourceWinUICanTakeAsItIs()
    {
        var list = new List<ColumnTestOptionItem> { new() { Id = 1, Name = "One" } };
        var set = new SortedSet<string> { "a" };

        Assert.AreSame(list, BindableListAdapter.AdaptIfNeeded(list));
        Assert.AreSame(set, BindableListAdapter.AdaptIfNeeded(set));
        Assert.AreEqual("text", BindableListAdapter.AdaptIfNeeded("text"));
        Assert.IsNull(BindableListAdapter.AdaptIfNeeded(null));
    }

    [UITestMethod]
    public async Task BindableListAdapter_ShowsAListAndItsChangesInAComboBox()
    {
        var options = new ObservableCollection<ColumnTestOptionItem>
        {
            new() { Id = 1, Name = "One" },
            new() { Id = 2, Name = "Two" }
        };
        var adapter = BindableListAdapter.Create(options);
        var comboBox = new ComboBox { ItemsSource = adapter, DisplayMemberPath = nameof(ColumnTestOptionItem.Name) };

        Assert.IsFalse(adapter.IsCopy);

        try
        {
            await UnitTestApp.Current.MainWindow.LoadTestContentAsync(comboBox);

            comboBox.SelectedItem = options[1];
            Assert.AreEqual(2, comboBox.Items.Count);
            Assert.AreEqual(1, comboBox.SelectedIndex);

            options.Add(new ColumnTestOptionItem { Id = 3, Name = "Three" });
            options.RemoveAt(0);

            Assert.AreEqual(2, comboBox.Items.Count);
            Assert.AreSame(options[0], comboBox.Items[0]);
            Assert.AreSame(options[1], comboBox.Items[1]);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(comboBox);
        }
    }

    [UITestMethod]
    public async Task BindableListAdapter_CopiesASourceThatIsNotAList()
    {
        var options = new SortedSet<string> { "b", "a" };
        var adapter = BindableListAdapter.Create(options);
        var comboBox = new ComboBox { ItemsSource = adapter };

        options.Add("c");

        Assert.IsTrue(adapter.IsCopy);
        Assert.AreSame(options, adapter.Source);

        try
        {
            await UnitTestApp.Current.MainWindow.LoadTestContentAsync(comboBox);

            Assert.AreEqual(2, comboBox.Items.Count);
            Assert.AreEqual("a", comboBox.Items[0]);
            Assert.AreEqual("b", comboBox.Items[1]);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(comboBox);
        }
    }

    [UITestMethod]
    public void ItemsSourceChange_ReleasesTheAdapterOfTheOldSource()
    {
        var options = new ObservableCollection<string> { "a" };
        var column = new TableViewComboBoxColumn { ItemsSource = options };

        // The test host never needs an adapter, so one is put in place.
        column._itemsSourceAdapter = BindableListAdapter.Create(options);
        column.ItemsSource = null;
        Assert.IsNull(column._itemsSourceAdapter);

        column.ItemsSource = options;
        column._itemsSourceAdapter = BindableListAdapter.Create(options);
        column.SetValue(TableViewComboBoxColumn.ItemsSourceProperty, new SortedSet<string> { "b" });
        Assert.IsNull(column._itemsSourceAdapter);
    }
#endif
}
