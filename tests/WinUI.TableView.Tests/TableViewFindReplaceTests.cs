using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using WinUI.TableView.AutomationPeers;
using WinUI.TableView.Controls;
using WinUI.TableView.Extensions;
using WinUI.TableView.Helpers;
using static WinUI.TableView.Tests.TableViewRowHostTestHelpers;

namespace WinUI.TableView.Tests;

[TestClass]
public class TableViewFindReplaceTests
{
    private const int NameColumn = 0;
    private const int CityColumn = 1;
    private const int AmountColumn = 2;

    [TestMethod]
    public void FindText_IndexOf_HonorsCaseAndWholeWord()
    {
        Assert.AreEqual(4, TableViewFindText.IndexOf("The Cat", "cat", 0, StringComparison.OrdinalIgnoreCase, false));
        Assert.AreEqual(-1, TableViewFindText.IndexOf("The Cat", "cat", 0, StringComparison.Ordinal, false));
        Assert.AreEqual(-1, TableViewFindText.IndexOf("concatenate", "cat", 0, StringComparison.Ordinal, true));
        Assert.AreEqual(12, TableViewFindText.IndexOf("concatenate cat", "cat", 0, StringComparison.Ordinal, true));
        Assert.AreEqual(4, TableViewFindText.IndexOf("big-cat_x cat", "cat", 0, StringComparison.Ordinal, false));
        Assert.AreEqual(10, TableViewFindText.IndexOf("big-cat_x cat", "cat", 0, StringComparison.Ordinal, true), "an underscore is part of a word");
        Assert.AreEqual(-1, TableViewFindText.IndexOf("abc", string.Empty, 0, StringComparison.Ordinal, false));
    }

    [TestMethod]
    public void FindText_Replace_ReplacesEveryMatch()
    {
        Assert.AreEqual("x-x-x", TableViewFindText.Replace("a-A-a", "a", "x", StringComparison.OrdinalIgnoreCase, false));
        Assert.AreEqual("x-A-x", TableViewFindText.Replace("a-A-a", "a", "x", StringComparison.Ordinal, false));
        Assert.AreEqual("--", TableViewFindText.Replace("a-a-a", "a", null, StringComparison.Ordinal, false));
        Assert.AreEqual("aaaa", TableViewFindText.Replace("aa", "a", "aa", StringComparison.Ordinal, false), "a replacement is not searched again");

        var unchanged = "nothing here";
        Assert.AreSame(unchanged, TableViewFindText.Replace(unchanged, "a", "x", StringComparison.Ordinal, false));

        Assert.AreEqual(new string('x', 3000), TableViewFindText.Replace(new string('a', 3000), "a", "x", StringComparison.Ordinal, false));
        Assert.AreEqual("x", TableViewFindText.Replace("a", "a", "x", StringComparison.Ordinal, false), "nothing of an earlier text is left over");
    }

    [UITestMethod]
    public async Task FindNext_VisitsMatchesInRowOrder_AndWraps()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.FindText = "an";

        var visited = new List<TableViewCellSlot>();

        for (var i = 0; i < 5; i++)
        {
            Assert.IsTrue(await tableView.FindNext());
            visited.Add(tableView.CurrentCellSlot!.Value);
        }

        // "an" is in Anna, Hanoi, Dan and Santiago; the fifth step is back on the first.
        CollectionAssert.AreEqual(new TableViewCellSlot[] { new(0, NameColumn), new(1, CityColumn), new(3, NameColumn), new(3, CityColumn), new(0, NameColumn) }, visited);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task FindPrevious_VisitsMatchesBackwards_AndWraps()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.FindText = "an";

        Assert.IsTrue(await tableView.FindPrevious());
        Assert.AreEqual(new TableViewCellSlot(3, CityColumn), tableView.CurrentCellSlot);

        Assert.IsTrue(await tableView.FindPrevious());
        Assert.AreEqual(new TableViewCellSlot(3, NameColumn), tableView.CurrentCellSlot);

        Assert.IsTrue(await tableView.FindPrevious());
        Assert.IsTrue(await tableView.FindPrevious());
        Assert.AreEqual(new TableViewCellSlot(0, NameColumn), tableView.CurrentCellSlot);

        Assert.IsTrue(await tableView.FindPrevious());
        Assert.AreEqual(new TableViewCellSlot(3, CityColumn), tableView.CurrentCellSlot);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task FindNext_StartsAfterTheCurrentCell()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.CurrentCellSlot = new TableViewCellSlot(1, CityColumn);
        tableView.FindText = "an";

        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(3, NameColumn), tableView.CurrentCellSlot);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task FindNext_ReturnsFalse_WhenNothingMatches()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.FindText = "zzz";

        Assert.IsFalse(await tableView.FindNext());
        Assert.IsNull(tableView.CurrentCellSlot);

        tableView.FindText = string.Empty;
        Assert.IsFalse(await tableView.FindNext());

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task OpenPanel_CountsMatches_AndNumbersTheCurrentOne()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.FindText = "an";
        tableView.ShowFind();
        await SettleAsync(tableView);

        Assert.AreEqual(4, tableView.FindMatchCount);
        Assert.AreEqual(0, tableView.CurrentFindMatchIndex);

        await tableView.FindNext();
        Assert.AreEqual(1, tableView.CurrentFindMatchIndex);

        await tableView.FindNext();
        await tableView.FindNext();
        Assert.AreEqual(3, tableView.CurrentFindMatchIndex);

        await tableView.FindPrevious();
        Assert.AreEqual(2, tableView.CurrentFindMatchIndex);

        tableView.CloseFindReplace();
        await SettleAsync(tableView);

        Assert.AreEqual(0, tableView.FindMatchCount);
        Assert.AreEqual(0, tableView.CurrentFindMatchIndex);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task MatchCase_And_WholeWord_NarrowTheMatches()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.ShowFind();

        tableView.FindText = "an";
        tableView.FindMatchCase = true;
        await SettleAsync(tableView);
        Assert.AreEqual(3, tableView.FindMatchCount, "Anna's capital A no longer matches");

        tableView.FindMatchCase = false;
        tableView.FindText = "dan";
        tableView.FindMatchWholeWord = true;
        await SettleAsync(tableView);
        Assert.AreEqual(1, tableView.FindMatchCount);

        tableView.FindText = "da";
        await SettleAsync(tableView);
        Assert.AreEqual(0, tableView.FindMatchCount, "'da' is only ever part of a word");

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Scope_CurrentColumn_SearchesOnlyThatColumn()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.CurrentCellSlot = new TableViewCellSlot(0, CityColumn);
        tableView.FindScope = TableViewFindScope.CurrentColumn;
        tableView.FindText = "an";
        tableView.ShowFind();
        await SettleAsync(tableView);

        Assert.AreEqual(2, tableView.FindMatchCount);

        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(1, CityColumn), tableView.CurrentCellSlot);
        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(3, CityColumn), tableView.CurrentCellSlot);
        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(1, CityColumn), tableView.CurrentCellSlot);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Scope_CurrentRow_SearchesOnlyThatRow()
    {
        var items = CreateItems();
        var tableView = await CreateTableViewAsync(items);
        tableView.CurrentCellSlot = new TableViewCellSlot(3, AmountColumn);
        tableView.FindScope = TableViewFindScope.CurrentRow;
        tableView.FindText = "an";
        tableView.ShowFind();
        await SettleAsync(tableView);

        Assert.AreEqual(2, tableView.FindMatchCount, "Dan and Santiago are in the current row");
        Assert.AreEqual(TableViewFindCellState.None, GetState(tableView, 0, NameColumn), "Anna is in another row");

        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(3, NameColumn), tableView.CurrentCellSlot);
        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(3, CityColumn), tableView.CurrentCellSlot);
        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(3, NameColumn), tableView.CurrentCellSlot);
        Assert.AreEqual(1, tableView.CurrentFindMatchIndex);

        // The row is still the one searched after the rows are sorted and the current cell is gone.
        tableView.SortDescriptions.Add(new SortDescription(nameof(FindItem.Name), SortDirection.Descending));
        await SettleAsync(tableView);
        Assert.IsNull(tableView.CurrentCellSlot);
        Assert.AreEqual(2, tableView.FindMatchCount);
        Assert.IsTrue(await tableView.FindNext());
        Assert.AreSame(items[3], tableView.Items[tableView.CurrentCellSlot!.Value.Row]);

        tableView.IsFindFilterEnabled = true;
        await SettleAsync(tableView);
        Assert.AreEqual(4, tableView.Items.Count, "one row is not something to filter by");

        tableView.ReplaceText = "#";
        Assert.AreEqual(2, await tableView.ReplaceAll());
        Assert.AreEqual("D#", items[3].Name);
        Assert.AreEqual("Anna", items[0].Name);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Scope_Selection_SearchesTheSelection_AndLeavesItAlone()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.SelectionUnit = TableViewSelectionUnit.Cell;
        tableView.SelectedCellRanges.Add(new TableViewCellSlotRange(2, NameColumn, 2, 2));
        tableView.FindScope = TableViewFindScope.Selection;
        tableView.FindText = "an";
        tableView.ShowFind();
        await SettleAsync(tableView);

        Assert.AreEqual(2, tableView.FindMatchCount, "only Dan and Santiago are selected");

        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(3, NameColumn), tableView.CurrentCellSlot);
        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(3, CityColumn), tableView.CurrentCellSlot);
        Assert.AreEqual(1, tableView.SelectedCellRanges.Count, "finding did not change the selection");

        tableView.ReplaceText = "AN";
        Assert.AreEqual(2, await tableView.ReplaceAll());
        Assert.AreEqual("Anna", ((FindItem)tableView.Items[0]).Name, "a row outside the selection is not replaced");

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task HiddenColumns_And_ColumnsWithoutText_AreNotSearched()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.Columns.Add(new TableViewCheckBoxColumn
        {
            Header = "Active",
            Binding = new Binding { Path = new PropertyPath(nameof(FindItem.IsActive)) }
        });
        tableView.ShowFind();

        tableView.FindText = "true";
        await SettleAsync(tableView);
        Assert.AreEqual(0, tableView.FindMatchCount, "a check box shows no text");

        tableView.FindText = "an";
        tableView.Columns[CityColumn].Visibility = Visibility.Collapsed;
        await SettleAsync(tableView);
        Assert.AreEqual(2, tableView.FindMatchCount, "the city column is hidden");

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task DateColumn_IsSearchedByTheTextItShows()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        var column = new TableViewDateColumn
        {
            Header = "Due",
            Binding = new Binding { Path = new PropertyPath(nameof(FindItem.Due)) }
        };
        tableView.Columns.Add(column);
        await WaitForLayoutAsync(tableView);

        var shown = column.GetFindText(tableView.Items[0]);

        Assert.IsFalse(string.IsNullOrEmpty(shown));
        Assert.IsFalse(shown!.Contains('‎'), "direction marks are not part of what the user reads");

        tableView.FindText = shown;
        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(0, 3), tableView.CurrentCellSlot);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task DateColumn_IsSearchedAgain_WhenItsFormatChanges()
    {
        var items = CreateItems();
        var tableView = await CreateTableViewAsync(items);
        var column = new TableViewDateColumn
        {
            Header = "Due",
            DateFormat = "shortdate",
            Binding = new Binding { Path = new PropertyPath(nameof(FindItem.Due)) }
        };
        tableView.Columns.Add(column);
        tableView.ShowFind();

        var shown = column.GetFindText(items[0])!;
        tableView.FindText = shown;
        await SettleAsync(tableView);
        Assert.AreEqual(1, tableView.FindMatchCount);

        column.DateFormat = "longdate";

        if (column.GetFindText(items[0]) == shown)
        {
            Assert.Inconclusive("The short and the long date are the same text here.");
        }

        await SettleAsync(tableView);
        Assert.AreEqual(items.Count(item => column.GetFindText(item)!.Contains(shown, StringComparison.OrdinalIgnoreCase)), tableView.FindMatchCount);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public void DateFindText_IsTheSameWhenAskedAgain_ForEachFormat()
    {
        var date = new DateTimeOffset(2026, 3, 14, 0, 0, 0, TimeSpan.Zero);
        var first = DateTimeFormatHelper.FormatFindText(date, "shortdate");

        Assert.IsFalse(string.IsNullOrEmpty(first));
        Assert.AreEqual(first, DateTimeFormatHelper.FormatFindText(date, "shortdate"));
        Assert.AreNotEqual(first, DateTimeFormatHelper.FormatFindText(date.AddDays(1), "shortdate"));
        Assert.AreNotEqual(first, DateTimeFormatHelper.FormatFindText(date, "longdate"));
        Assert.AreEqual(first, DateTimeFormatHelper.FormatFindText(new DateOnly(2026, 3, 14), "shortdate"), "a date is the same text whatever type holds it");

        // More values than are remembered.
        for (var day = 0; day < 5000; day++)
        {
            Assert.IsNotNull(DateTimeFormatHelper.FormatFindText(date.AddDays(day), "shortdate"));
        }

        Assert.AreEqual(first, DateTimeFormatHelper.FormatFindText(date, "shortdate"));
        Assert.IsNull(DateTimeFormatHelper.FormatFindText("not a date", "shortdate"));
    }

    [UITestMethod]
    public void TemplateAndHyperlinkColumns_AreSearchedByTheirBindings()
    {
        var item = CreateItems()[0];
        var template = new TableViewTemplateColumn();

        Assert.IsNull(template.GetFindText(item), "without a clipboard binding there is no text to search");
        Assert.IsFalse(template.SetFindText(item, "x"));

        template.ClipboardContentBinding = new Binding { Path = new PropertyPath(nameof(FindItem.City)) };
        Assert.AreEqual("Oslo", template.GetFindText(item));
        Assert.AreEqual("Oslo", template.GetFindText(item));
        Assert.IsTrue(template.SetFindText(item, "Bergen"));
        Assert.AreEqual("Bergen", item.City);

        var link = new TableViewHyperlinkColumn
        {
            Binding = new Binding { Path = new PropertyPath(nameof(FindItem.Name)) },
            ContentBinding = new Binding { Path = new PropertyPath(nameof(FindItem.City)) }
        };

        Assert.AreEqual("Bergen", link.GetFindText(item), "the text of a link is its content");
        Assert.AreEqual("Bergen", link.GetFindText(item));
        Assert.IsFalse(link.SetFindText(item, "x"));

        link.ContentBinding = new Binding { Path = new PropertyPath(nameof(FindItem.Group)) };
        Assert.AreEqual("a", link.GetFindText(item), "another binding is read from then on");
    }

    [UITestMethod]
    public async Task ComboBoxColumn_IsSearchedByItsDisplayMember_AndReplacedWithAChoice()
    {
        var choices = new[] { new FindChoice(1, "Low"), new FindChoice(2, "High") };
        var items = CreateItems();
        items[0].Choice = choices[0];
        items[1].Choice = choices[1];

        var tableView = await CreateTableViewAsync(items);
        tableView.Columns.Add(new TableViewComboBoxColumn
        {
            Header = "Priority",
            ItemsSource = choices,
            DisplayMemberPath = nameof(FindChoice.Label),
            Binding = new Binding { Path = new PropertyPath(nameof(FindItem.Choice)) }
        });
        await WaitForLayoutAsync(tableView);

        tableView.FindText = "Low";
        tableView.ReplaceText = "High";
        Assert.AreEqual(1, await tableView.ReplaceAll());
        Assert.AreSame(choices[1], items[0].Choice);

        tableView.FindText = "High";
        tableView.ReplaceText = "Urgent";
        Assert.AreEqual(0, await tableView.ReplaceAll(), "there is no such choice");
        Assert.AreSame(choices[1], items[0].Choice);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Replace_FindsFirst_ThenReplacesAndMovesOn()
    {
        var items = CreateItems();
        var tableView = await CreateTableViewAsync(items);
        tableView.FindText = "an";
        tableView.ReplaceText = "#";

        Assert.IsFalse(await tableView.Replace(), "the first call only finds");
        Assert.AreEqual(new TableViewCellSlot(0, NameColumn), tableView.CurrentCellSlot);
        Assert.AreEqual("Anna", items[0].Name);

        Assert.IsTrue(await tableView.Replace());
        Assert.AreEqual("#na", items[0].Name);
        Assert.AreEqual(new TableViewCellSlot(1, CityColumn), tableView.CurrentCellSlot);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Replace_LeavesReadOnlyCellsAlone()
    {
        var items = CreateItems();
        var tableView = await CreateTableViewAsync(items);
        tableView.Columns[NameColumn].IsReadOnly = true;
        tableView.FindText = "an";
        tableView.ReplaceText = "#";

        Assert.AreEqual(2, await tableView.ReplaceAll(), "only the cities are replaced");
        Assert.AreEqual("Anna", items[0].Name);
        Assert.AreEqual("H#oi", items[1].City);
        Assert.AreEqual("S#tiago", items[3].City);

        tableView.IsReadOnly = true;
        tableView.FindText = "o";
        Assert.AreEqual(0, await tableView.ReplaceAll());
        Assert.IsFalse(await tableView.Replace());

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task ReplaceAll_ConvertsToTheValueType_AndSkipsWhatCannotBeConverted()
    {
        var items = CreateItems();
        var tableView = await CreateTableViewAsync(items);
        tableView.CurrentCellSlot = new TableViewCellSlot(0, AmountColumn);
        tableView.FindScope = TableViewFindScope.CurrentColumn;

        tableView.FindText = "10";
        tableView.ReplaceText = "77";
        Assert.AreEqual(2, await tableView.ReplaceAll(), "10 and 210 become 77 and 277");
        Assert.AreEqual(77, items[0].Amount);
        Assert.AreEqual(277, items[2].Amount);

        tableView.FindText = "7";
        tableView.ReplaceText = "x";
        Assert.AreEqual(0, await tableView.ReplaceAll(), "'xx' is not a number");
        Assert.AreEqual(77, items[0].Amount);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task CellReplacing_CanCancel_AndChangeTheText()
    {
        var items = CreateItems();
        var tableView = await CreateTableViewAsync(items);
        var seen = new List<(string Old, string New)>();

        tableView.CellReplacing += (_, e) =>
        {
            seen.Add((e.OldText, e.NewText));

            if (ReferenceEquals(e.DataItem, items[0]))
            {
                e.Cancel = true;
            }
            else if (ReferenceEquals(e.DataItem, items[3]) && e.Column == tableView.Columns[NameColumn])
            {
                e.NewText = "Daniel";
            }
        };

        tableView.FindText = "an";
        tableView.ReplaceText = "#";

        Assert.AreEqual(3, await tableView.ReplaceAll());
        Assert.AreEqual("Anna", items[0].Name, "canceled");
        Assert.AreEqual("Daniel", items[3].Name, "changed by the handler");
        Assert.AreEqual("H#oi", items[1].City);
        CollectionAssert.Contains(seen, ("Anna", "#na"));

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Matches_AreHighlighted_WhileThePanelIsOpen()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.FindText = "an";
        tableView.ShowFind();
        await SettleAsync(tableView);

        Assert.AreEqual(TableViewFindCellState.Match, GetState(tableView, 0, NameColumn));
        Assert.AreEqual(TableViewFindCellState.Match, GetState(tableView, 1, CityColumn));
        Assert.AreEqual(TableViewFindCellState.None, GetState(tableView, 1, NameColumn));

        await tableView.FindNext();
        await SettleAsync(tableView);

        Assert.AreEqual(TableViewFindCellState.CurrentMatch, GetState(tableView, 0, NameColumn));
        Assert.IsNotNull(tableView.GetCellFromSlot(new TableViewCellSlot(0, NameColumn))!.FindDescendants().OfType<Border>().FirstOrDefault(x => x.Name is "FindMatchBorder" && x.Visibility is Visibility.Visible));

        // Moving the current cell away leaves a plain match behind.
        tableView.CurrentCellSlot = new TableViewCellSlot(2, NameColumn);
        await SettleAsync(tableView);
        Assert.AreEqual(TableViewFindCellState.Match, GetState(tableView, 0, NameColumn));

        tableView.CloseFindReplace();
        await SettleAsync(tableView);

        Assert.AreEqual(TableViewFindCellState.None, GetState(tableView, 0, NameColumn));
        Assert.IsFalse(tableView.Rows.SelectMany(x => x.Cells).SelectMany(x => x.FindDescendants().OfType<Border>()).Any(x => x.Name is "FindMatchBorder" && x.Visibility is Visibility.Visible));

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Count_FollowsEdits_Sorting_AndTheSource()
    {
        var items = new ObservableCollection<FindItem>(CreateItems());
        var tableView = await CreateTableViewAsync(items);
        tableView.FindText = "an";
        tableView.ShowFind();
        await SettleAsync(tableView);
        Assert.AreEqual(4, tableView.FindMatchCount);

        items.Add(new FindItem { Name = "Jan", City = "Oslo" });
        await SettleAsync(tableView);
        Assert.AreEqual(5, tableView.FindMatchCount);

        items.RemoveAt(0);
        await SettleAsync(tableView);
        Assert.AreEqual(4, tableView.FindMatchCount);

        tableView.FilterDescriptions.Add(new FilterDescription(nameof(FindItem.City), item => ((FindItem)item!).City != "Hanoi"));
        await SettleAsync(tableView);
        Assert.AreEqual(3, tableView.FindMatchCount);

        tableView.SortDescriptions.Add(new SortDescription(nameof(FindItem.Name), SortDirection.Descending));
        await SettleAsync(tableView);
        Assert.AreEqual(3, tableView.FindMatchCount);

        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual("Jan", ((FindItem)tableView.Items[tableView.CurrentCellSlot!.Value.Row]).Name, "Jan sorts first, descending");

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task CollapsedGroups_AreCounted_AndExpandedToShowAMatch()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.DefaultGroupState = TableViewGroupState.Collapsed;
        tableView.GroupDescriptions.Add(new GroupDescription(nameof(FindItem.Group)));
        await WaitForLayoutAsync(tableView);
        Assert.AreEqual(0, tableView.Items.Count, "every group is collapsed");

        tableView.FindText = "an";
        tableView.ShowFind();
        await SettleAsync(tableView);
        Assert.AreEqual(4, tableView.FindMatchCount);

        Assert.IsTrue(await tableView.FindNext());
        await SettleAsync(tableView);

        // Group "a" holds Anna and Bo; it was expanded to show Anna.
        Assert.AreEqual(2, tableView.Items.Count);
        Assert.AreEqual("Anna", ((FindItem)tableView.Items[tableView.CurrentCellSlot!.Value.Row]).Name);
        Assert.AreEqual(4, tableView.FindMatchCount);
        Assert.AreEqual(1, tableView.CurrentFindMatchIndex);

        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual("Hanoi", ((FindItem)tableView.Items[tableView.CurrentCellSlot!.Value.Row]).City);

        Assert.IsTrue(await tableView.FindNext());
        await SettleAsync(tableView);
        Assert.AreEqual(4, tableView.Items.Count, "group b was expanded as well");
        Assert.AreEqual("Dan", ((FindItem)tableView.Items[tableView.CurrentCellSlot!.Value.Row]).Name);
        Assert.AreEqual(3, tableView.CurrentFindMatchIndex);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task FindPrevious_ExpandsACollapsedGroup_AndLandsOnItsLastMatch()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.DefaultGroupState = TableViewGroupState.Collapsed;
        tableView.GroupDescriptions.Add(new GroupDescription(nameof(FindItem.Group)));
        await WaitForLayoutAsync(tableView);

        tableView.FindText = "an";

        Assert.IsTrue(await tableView.FindPrevious());
        Assert.AreEqual(2, tableView.Items.Count, "only group b was expanded");

        var slot = tableView.CurrentCellSlot!.Value;
        Assert.AreEqual("Santiago", ((FindItem)tableView.Items[slot.Row]).City);
        Assert.AreEqual(CityColumn, slot.Column);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task ReplaceAll_ReplacesInsideCollapsedGroups()
    {
        var items = CreateItems();
        var tableView = await CreateTableViewAsync(items);
        tableView.DefaultGroupState = TableViewGroupState.Collapsed;
        tableView.GroupDescriptions.Add(new GroupDescription(nameof(FindItem.Group)));
        await WaitForLayoutAsync(tableView);

        tableView.FindText = "an";
        tableView.ReplaceText = "#";

        Assert.AreEqual(4, await tableView.ReplaceAll());
        Assert.AreEqual("#na", items[0].Name);
        Assert.AreEqual("S#tiago", items[3].City);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task LargeTable_IsCountedAndSearched()
    {
        const int count = 100_000;
        var items = Enumerable.Range(0, count).Select(i => new FindItem { Name = $"Name {i}", City = i % 10_000 == 9_999 ? "needle" : "hay", Amount = i }).ToList();
        var tableView = await CreateTableViewAsync(items);

        tableView.FindText = "needle";
        tableView.ShowFind();
        await SettleAsync(tableView);

        Assert.AreEqual(10, tableView.FindMatchCount);

        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(9_999, CityColumn), tableView.CurrentCellSlot);
        Assert.AreEqual(1, tableView.CurrentFindMatchIndex);

        Assert.IsTrue(await tableView.FindPrevious());
        Assert.AreEqual(new TableViewCellSlot(99_999, CityColumn), tableView.CurrentCellSlot);
        Assert.AreEqual(10, tableView.CurrentFindMatchIndex);

        tableView.ReplaceText = "pin";
        Assert.AreEqual(10, await tableView.ReplaceAll());
        Assert.AreEqual("pin", items[9_999].City);

        await SettleAsync(tableView);
        Assert.AreEqual(0, tableView.FindMatchCount);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task CanFindReplace_False_TurnsItOff()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.FindText = "an";
        tableView.ShowFind();
        await SettleAsync(tableView);
        Assert.IsTrue(tableView.IsFindReplaceOpen);

        tableView.CanFindReplace = false;
        await SettleAsync(tableView);

        Assert.IsFalse(tableView.IsFindReplaceOpen);
        Assert.IsFalse(await tableView.FindNext());

        tableView.ShowFind();
        tableView.IsFindReplaceOpen = true;
        Assert.IsFalse(tableView.IsFindReplaceOpen);
        Assert.IsFalse(tableView.HandleFindShortcutKeys(false, true, Windows.System.VirtualKey.F));

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Panel_OpensWithShortcuts_ShowsTheState_AndCloses()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        var panel = tableView.FindDescendants().OfType<TableViewFindReplacePanel>().Single();

        Assert.AreEqual(Visibility.Collapsed, panel.Visibility);

        Assert.IsTrue(tableView.HandleFindShortcutKeys(false, true, Windows.System.VirtualKey.H));
        await SettleAsync(tableView);

        Assert.IsTrue(tableView.IsFindReplaceOpen);
        Assert.IsTrue(tableView.IsReplaceExpanded);
        Assert.AreEqual(Visibility.Visible, panel.Visibility);

        var findBox = panel.FindDescendants().OfType<TextBox>().First(x => x.Name is "FindBox");
        var replaceBox = panel.FindDescendants().OfType<TextBox>().First(x => x.Name is "ReplaceBox");
        var status = panel.FindDescendants().OfType<TextBlock>().First(x => x.Name is "StatusText");

        Assert.AreEqual(Visibility.Visible, replaceBox.Visibility);

        tableView.FindText = "an";
        await SettleAsync(tableView);
        Assert.AreEqual("an", findBox.Text);
        Assert.IsTrue(status.Text.Contains('4'), status.Text);

        await tableView.FindNext();
        await SettleAsync(tableView);
        Assert.IsTrue(status.Text.Contains('1') && status.Text.Contains('4'), status.Text);

        tableView.FindText = "zzz";
        await SettleAsync(tableView);
        Assert.AreEqual(TableViewLocalizedStrings.FindNoResults, status.Text);

        tableView.IsReadOnly = true;
        await SettleAsync(tableView);
        Assert.AreEqual(Visibility.Collapsed, replaceBox.Visibility, "a read-only table has nothing to replace");

        Assert.IsTrue(tableView.HandleFindShortcutKeys(false, false, Windows.System.VirtualKey.Escape));
        await SettleAsync(tableView);
        Assert.IsFalse(tableView.IsFindReplaceOpen);
        Assert.AreEqual(Visibility.Collapsed, panel.Visibility);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task FindNext_MovesTheCurrentCell_AndLeavesTheSelectionAlone()
    {
        var items = CreateItems();
        var tableView = await CreateTableViewAsync(items);
        tableView.SelectRange(new Microsoft.UI.Xaml.Data.ItemIndexRange(2, 1));
        tableView.FindText = "an";

        Assert.IsTrue(await tableView.FindNext());
        await SettleAsync(tableView);

        Assert.AreEqual(new TableViewCellSlot(0, NameColumn), tableView.CurrentCellSlot);
        Assert.AreEqual(1, tableView.SelectedItems.Count);
        Assert.AreSame(items[2], tableView.SelectedItems[0]);
        Assert.AreEqual(0, tableView.SelectedCells.Count);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task FindFilter_ShowsOnlyTheRowsWithAMatch_WhileThePanelIsOpen()
    {
        var items = CreateItems();
        var tableView = await CreateTableViewAsync(items);
        tableView.IsFindFilterEnabled = true;
        tableView.FindText = "an";
        await SettleAsync(tableView);
        Assert.AreEqual(4, tableView.Items.Count, "nothing is filtered while the panel is closed");

        tableView.ShowFind();
        await SettleAsync(tableView);
        CollectionAssert.AreEqual(new[] { items[0], items[1], items[3] }, tableView.Items.ToArray());
        Assert.AreEqual(4, tableView.FindMatchCount);

        Assert.IsTrue(await tableView.FindNext());
        Assert.AreEqual(new TableViewCellSlot(0, NameColumn), tableView.CurrentCellSlot);

        tableView.FindText = "dan";
        await SettleAsync(tableView);
        CollectionAssert.AreEqual(new[] { items[3] }, tableView.Items.ToArray());

        tableView.FindText = "zzz";
        await SettleAsync(tableView);
        Assert.AreEqual(0, tableView.Items.Count);

        tableView.FindText = string.Empty;
        await SettleAsync(tableView);
        Assert.AreEqual(4, tableView.Items.Count, "no text, no filter");

        tableView.FindText = "an";
        await SettleAsync(tableView);
        Assert.AreEqual(3, tableView.Items.Count);

        tableView.IsFindFilterEnabled = false;
        await SettleAsync(tableView);
        Assert.AreEqual(4, tableView.Items.Count);

        tableView.IsFindFilterEnabled = true;
        await SettleAsync(tableView);
        Assert.AreEqual(3, tableView.Items.Count);

        tableView.CloseFindReplace();
        await SettleAsync(tableView);
        Assert.AreEqual(4, tableView.Items.Count);
        Assert.AreEqual(0, tableView.FilterDescriptions.Count);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task FindFilter_KeepsToTheColumn_AndWorksWithOtherFilters()
    {
        var items = CreateItems();
        var tableView = await CreateTableViewAsync(items);
        tableView.FilterDescriptions.Add(new FilterDescription(nameof(FindItem.Amount), item => ((FindItem)item!).Amount < 100));
        tableView.CurrentCellSlot = new TableViewCellSlot(0, CityColumn);
        tableView.FindScope = TableViewFindScope.CurrentColumn;
        tableView.IsFindFilterEnabled = true;
        tableView.FindText = "an";
        tableView.ShowFind();
        await SettleAsync(tableView);

        // Only Hanoi and Santiago have "an" in the city column; the view was rebuilt, and the column is still the one searched.
        CollectionAssert.AreEqual(new[] { items[1], items[3] }, tableView.Items.ToArray());
        Assert.AreEqual(2, tableView.FindMatchCount);

        tableView.CloseFindReplace();
        await SettleAsync(tableView);
        Assert.AreEqual(3, tableView.Items.Count, "the table's own filter stays");
        Assert.AreEqual(1, tableView.FilterDescriptions.Count);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Panel_OpensWithTheFindBoxOnly_AndShowsAButtonForEachOptionThatIsOn()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        var panel = tableView.FindDescendants().OfType<TableViewFindReplacePanel>().Single();

        tableView.ShowFind();
        await SettleAsync(tableView);

        FrameworkElement Part(string name) => panel.FindDescendants().OfType<FrameworkElement>().First(x => x.Name == name);

        var options = new[] { "MatchCaseButton", "MatchWholeWordButton", "FilterButton", "ScopeButton" };

        Assert.IsTrue(options.All(x => Part(x).Visibility is Visibility.Collapsed), "no option is on yet");
        Assert.AreEqual(Visibility.Collapsed, Part("ReplaceRow").Visibility);

        var width = panel.ActualWidth;

        tableView.FindMatchCase = true;
        tableView.IsFindFilterEnabled = true;
        tableView.FindScope = TableViewFindScope.CurrentColumn;
        await SettleAsync(tableView);

        Assert.AreEqual(Visibility.Visible, Part("MatchCaseButton").Visibility);
        Assert.AreEqual(Visibility.Collapsed, Part("MatchWholeWordButton").Visibility);
        Assert.AreEqual(Visibility.Visible, Part("FilterButton").Visibility);
        Assert.AreEqual(Visibility.Visible, Part("ScopeButton").Visibility);
        Assert.AreEqual(width, panel.ActualWidth, 0.5, "the find box gives way to the buttons");

        // Pressing an option's button turns the option off, and the button goes.
        var matchCase = (Microsoft.UI.Xaml.Controls.Primitives.ToggleButton)Part("MatchCaseButton");
        ((IToggleProvider)FrameworkElementAutomationPeer.CreatePeerForElement(matchCase).GetPattern(PatternInterface.Toggle)).Toggle();
        await SettleAsync(tableView);

        Assert.IsFalse(tableView.FindMatchCase);
        Assert.AreEqual(Visibility.Collapsed, matchCase.Visibility);

        // The options belong to the table, so they are as they were left when the panel opens again.
        tableView.ShowReplace();
        await SettleAsync(tableView);
        Assert.AreEqual(Visibility.Visible, Part("ReplaceRow").Visibility);

        tableView.CloseFindReplace();
        await SettleAsync(tableView);
        tableView.ShowFind();
        await SettleAsync(tableView);

        Assert.AreEqual(Visibility.Collapsed, Part("ReplaceRow").Visibility, "Ctrl+F opens the find box alone");
        Assert.AreEqual(Visibility.Visible, Part("FilterButton").Visibility);
        Assert.AreEqual(Visibility.Visible, Part("ScopeButton").Visibility);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Panel_DoesNotWriteOverTheFindBox_WhileItIsAheadOfTheTable()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        var panel = tableView.FindDescendants().OfType<TableViewFindReplacePanel>().Single();

        tableView.FindText = "d";
        tableView.ShowFind();
        await SettleAsync(tableView);

        var findBox = panel.FindDescendants().OfType<TextBox>().First(x => x.Name is "FindBox");
        Assert.AreEqual("d", findBox.Text);

        // A key has been typed, and the table has not been told yet when its state is shown again.
        findBox.Text = "da";
        findBox.SelectionStart = 2;
        panel.UpdateState();

        Assert.AreEqual("da", findBox.Text);
        Assert.AreEqual(2, findBox.SelectionStart);

        // The box reports its change a moment later.
        for (var attempt = 0; attempt < 20 && tableView.FindText != "da"; attempt++)
        {
            await Task.Delay(25);
        }

        Assert.AreEqual("da", tableView.FindText);
        Assert.AreEqual("da", findBox.Text);

        // A text set on the table is still shown.
        tableView.FindText = "an";
        await SettleAsync(tableView);
        Assert.AreEqual("an", findBox.Text);

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Panel_ReplaceButtons_ReplaceThroughTheTable()
    {
        var items = CreateItems();
        var tableView = await CreateTableViewAsync(items);
        var panel = tableView.FindDescendants().OfType<TableViewFindReplacePanel>().Single();

        tableView.FindText = "an";
        tableView.ReplaceText = "#";
        tableView.ShowReplace();
        await SettleAsync(tableView);

        var replace = panel.FindDescendants().OfType<Button>().First(x => x.Name is "ReplaceButton");
        var replaceAll = panel.FindDescendants().OfType<Button>().First(x => x.Name is "ReplaceAllButton");
        var status = panel.FindDescendants().OfType<TextBlock>().First(x => x.Name is "StatusText");

        Assert.IsTrue(replace.IsEnabled);

        Invoke(replace);
        await SettleAsync(tableView);
        Assert.AreEqual(new TableViewCellSlot(0, NameColumn), tableView.CurrentCellSlot, "the first press finds");

        Invoke(replace);
        await SettleAsync(tableView);
        Assert.AreEqual("#na", items[0].Name);

        Invoke(replaceAll);
        await SettleAsync(tableView);
        Assert.AreEqual("S#tiago", items[3].City);
        Assert.IsTrue(status.Text.Contains('3'), status.Text);

        await UnloadAsync(tableView);
    }

    private static void Invoke(Button button)
    {
        ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(button).GetPattern(PatternInterface.Invoke)).Invoke();
    }

    [UITestMethod]
    public async Task Panel_IsInTheAutomationTree_WhileItIsOpen()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(tableView);

        Assert.IsFalse(peer.GetChildren().Any(x => x is TableViewFindReplacePanelAutomationPeer));

        tableView.ShowFind();
        await SettleAsync(tableView);

        var panelPeer = peer.GetChildren().OfType<TableViewFindReplacePanelAutomationPeer>().Single();
        Assert.AreEqual(TableViewLocalizedStrings.FindReplace, panelPeer.GetName());
        Assert.IsTrue(panelPeer.GetChildren().Any(x => x.GetName() == TableViewLocalizedStrings.FindNext), "its buttons are reachable");

        tableView.CloseFindReplace();
        await SettleAsync(tableView);

        Assert.IsFalse(peer.GetChildren().Any(x => x is TableViewFindReplacePanelAutomationPeer));

        await UnloadAsync(tableView);
    }

    [UITestMethod]
    public async Task Unloading_StopsTheSearch_AndReloadingBringsItBack()
    {
        var tableView = await CreateTableViewAsync(CreateItems());
        tableView.FindText = "an";
        tableView.ShowFind();
        await SettleAsync(tableView);

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        Assert.AreEqual(0, tableView.FindMatchCount);

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await SettleAsync(tableView);
        Assert.AreEqual(4, tableView.FindMatchCount);

        await UnloadAsync(tableView);
    }

    private static TableViewFindCellState GetState(TableView tableView, int row, int column)
    {
        return tableView.GetFindCellState(tableView.GetCellFromSlot(new TableViewCellSlot(row, column))!);
    }

    private static async Task SettleAsync(TableView tableView)
    {
        await WaitForLayoutAsync(tableView);
        await tableView.CountFindMatchesAsync();
        await WaitForLayoutAsync(tableView);
    }

    private static Task UnloadAsync(TableView tableView)
    {
        return UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
    }

    private static async Task<TableView> CreateTableViewAsync(IEnumerable<FindItem> items)
    {
        var tableView = new TableView
        {
            Width = 700,
            Height = 400,
            RowHeight = 40,
            AutoGenerateColumns = false,
            SelectionMode = ListViewSelectionMode.Extended,
            SelectionUnit = TableViewSelectionUnit.CellOrRow
        };

        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Name",
            Width = new GridLength(150),
            Binding = new Binding { Path = new PropertyPath(nameof(FindItem.Name)) }
        });

        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "City",
            Width = new GridLength(150),
            Binding = new Binding { Path = new PropertyPath(nameof(FindItem.City)) }
        });

        tableView.Columns.Add(new TableViewNumberColumn
        {
            Header = "Amount",
            Width = new GridLength(100),
            Binding = new Binding { Path = new PropertyPath(nameof(FindItem.Amount)) }
        });

        tableView.ItemsSource = items;

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await WaitForLayoutAsync(tableView);

        return tableView;
    }

    /// <summary>
    /// Four rows in two groups. "an" is in Anna, Hanoi, Dan and Santiago.
    /// </summary>
    private static List<FindItem> CreateItems()
    {
        return
        [
            new() { Name = "Anna", City = "Oslo", Amount = 10, Group = "a", Due = new DateOnly(2026, 3, 14), IsActive = true },
            new() { Name = "Bo", City = "Hanoi", Amount = 25, Group = "a", Due = new DateOnly(2026, 4, 2) },
            new() { Name = "Cy", City = "Lima", Amount = 210, Group = "b", Due = new DateOnly(2026, 5, 9), IsActive = true },
            new() { Name = "Dan", City = "Santiago", Amount = 40, Group = "b", Due = new DateOnly(2026, 6, 21) },
        ];
    }

    private sealed record FindChoice(int Id, string Label);

    private sealed partial class FindItem : INotifyPropertyChanged
    {
        public string? Name { get; set => Set(ref field, value); }

        public string? City { get; set => Set(ref field, value); }

        public int Amount { get; set => Set(ref field, value); }

        public string? Group { get; set => Set(ref field, value); }

        public DateOnly Due { get; set => Set(ref field, value); }

        public bool IsActive { get; set => Set(ref field, value); }

        public FindChoice? Choice { get; set => Set(ref field, value); }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (!EqualityComparer<T>.Default.Equals(field, value))
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
