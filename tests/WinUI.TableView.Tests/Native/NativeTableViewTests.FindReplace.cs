using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Threading.Tasks;

namespace WinUI.TableView.Tests;

public partial class NativeTableViewTests
{
    [UITestMethod]
    public async Task Find_Reads_And_Replace_Writes_The_Rows_The_Native_Table_Holds()
    {
        var source = CreateSource(3);
        var table = new Native.TableView { ItemsSource = source, Width = 400, Height = 300 };

        ((Row)source[0]).Text = "alpha";
        ((Row)source[1]).Text = "beta";
        ((Row)source[2]).Text = "alphabet";
        table.Columns.Add(new Native.TableViewTextColumn { Header = "Text", Binding = new Binding { Path = new PropertyPath(nameof(Row.Text)) } });
        table.Columns.Add(new Native.TableViewNumberColumn { Header = "Value", Binding = new Binding { Path = new PropertyPath(nameof(Row.Value)) } });

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(table);

        try
        {
            table.FindText = "alpha";
            Assert.IsTrue(await table.FindNext());

            table.ReplaceText = "omega";
            Assert.AreEqual(2, await table.ReplaceAll());
            Assert.AreEqual("omega", ((Row)source[0]).Text);
            Assert.AreEqual("beta", ((Row)source[1]).Text);
            Assert.AreEqual("omegabet", ((Row)source[2]).Text);

            // A number column takes the new text as a number.
            table.FindText = "20";
            table.ReplaceText = "25";
            Assert.AreEqual(1, await table.ReplaceAll());
            Assert.AreEqual(25, ((Row)source[2]).Value);

            table.FindText = "25";
            table.ReplaceText = "many";
            Assert.AreEqual(0, await table.ReplaceAll(), "a number column leaves the row alone when the text is not a number");
            Assert.AreEqual(25, ((Row)source[2]).Value);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(table);
        }
    }
}
