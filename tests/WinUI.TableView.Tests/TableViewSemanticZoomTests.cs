using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Linq;
using System.Threading.Tasks;
using static WinUI.TableView.Tests.TableViewRowHostTestHelpers;

namespace WinUI.TableView.Tests;

[TestClass]
public partial class TableViewSemanticZoomTests
{
    private const double ViewportHeight = 400d;

    [UITestMethod]
    public async Task ScrollGroupOrItemIntoView_CollectionGroupsEntry_PutsItsHeaderAtTheTop()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000);

        try
        {
            await tableView.ScrollGroupOrItemIntoView(tableView.CollectionView.CollectionGroups![2]);
            await WaitForScrollToSettleAsync(tableView);
            AssertHeaderAtTop(tableView, "C");

            await tableView.ScrollGroupOrItemIntoView(tableView.CollectionView.CollectionGroups![1]);
            await WaitForScrollToSettleAsync(tableView);
            AssertHeaderAtTop(tableView, "B");
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task ScrollGroupOrItemIntoView_GroupInfo_PutsItsHeaderAtTheTop()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000);

        try
        {
            var group = ((ICollectionViewGroup)tableView.CollectionView.CollectionGroups![1]).Group;

            Assert.IsInstanceOfType<TableViewGroupInfo>(group);

            await tableView.ScrollGroupOrItemIntoView(group);
            await WaitForScrollToSettleAsync(tableView);
            AssertHeaderAtTop(tableView, "B");
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task ScrollGroupOrItemIntoView_GroupKey_PutsItsHeaderAtTheTop()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000);

        try
        {
            await tableView.ScrollGroupOrItemIntoView("B");
            await WaitForScrollToSettleAsync(tableView);
            AssertHeaderAtTop(tableView, "B");
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task ScrollGroupOrItemIntoView_NestedGroup_PutsItsHeaderAtTheTop()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, TableViewGroupState.Expanded, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));

        try
        {
            // [A, A/x, A/y, B, B/x, B/y, C, C/x, C/y]
            await tableView.ScrollGroupOrItemIntoView(tableView.CollectionView.CollectionGroups![5]);
            await WaitForScrollToSettleAsync(tableView);
            AssertHeaderAtTop(tableView, tableView.CollectionView.CollectionGroups![5]);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task ScrollGroupOrItemIntoView_Item_ScrollsItIntoView()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000);

        try
        {
            var item = tableView.Items[2_500];

            await tableView.ScrollGroupOrItemIntoView(item);
            await WaitForScrollToSettleAsync(tableView);

            Assert.IsNotNull(tableView.ContainerFromItem(item));
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task ScrollGroupOrItemIntoView_UnknownTarget_DoesNotScroll()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000);

        try
        {
            await tableView.ScrollGroupOrItemIntoView("Z");
            await tableView.ScrollGroupOrItemIntoView(new TableViewGroupInfo());
            await WaitForScrollToSettleAsync(tableView);

            Assert.AreEqual(0d, GetScrollViewer(tableView).VerticalOffset);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task GetFirstItemAndGroupInView_ReturnsTheGroupAtTheViewportTop()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000);

        try
        {
            var scrollViewer = GetScrollViewer(tableView);

            await ScrollToAsync(tableView, scrollViewer.ExtentHeight / 2);

            tableView.GetFirstItemAndGroupInView(out var item, out var group);

            Assert.AreEqual("B", ((ZoomItem)item!).Category);
            Assert.AreSame(tableView.CollectionView.CollectionGroups![1], group);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task GetFirstItemAndGroupInView_NestedGroups_ReturnsTheInnermostGroup()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, TableViewGroupState.Expanded, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));

        try
        {
            var scrollViewer = GetScrollViewer(tableView);
            var groups = tableView.CollectionView.CollectionGroups!;

            // [A, A/x, A/y, B, B/x, B/y, C, C/x, C/y]
            CollectionAssert.AreEqual(
                new[] { 0, 1, 1, 0, 1, 1, 0, 1, 1 },
                groups.Select(x => ((TableViewGroupInfo)((ICollectionViewGroup)x).Group).Level).ToArray());

            await tableView.ScrollGroupOrItemIntoView(groups[5]);
            await WaitForScrollToSettleAsync(tableView);
            await ScrollToAsync(tableView, scrollViewer.VerticalOffset + 400d);

            tableView.GetFirstItemAndGroupInView(out var item, out var group);

            Assert.AreEqual("B", ((ZoomItem)item!).Category);
            Assert.AreEqual("y", ((ZoomItem)item!).Kind);
            Assert.AreSame(groups[5], group);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task CollectionGroups_NestedGroups_LeaveOutSubgroupsOfACollapsedGroup()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, TableViewGroupState.Expanded, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));

        try
        {
            var groups = tableView.CollectionView.CollectionGroups!;

            ((TableViewGroupInfo)((ICollectionViewGroup)groups[0]).Group).IsExpanded = false;
            await WaitForLayoutAsync(tableView);

            // [A, B, B/x, B/y, C, C/x, C/y]
            Assert.AreSame(groups, tableView.CollectionView.CollectionGroups);
            Assert.AreEqual(7, groups.Count);

            await tableView.ScrollGroupOrItemIntoView(groups[3]);
            await WaitForScrollToSettleAsync(tableView);
            AssertHeaderAtTop(tableView, groups[3]);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task ScrollGroupOrItemIntoView_SubgroupOfACollapsedGroup_ExpandsItsParent()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, TableViewGroupState.Collapsed, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));

        try
        {
            Assert.AreEqual(3, tableView.CollectionView.CollectionGroups!.Count);

            ((CollectionView)tableView.CollectionView).CollapsedSubgroups = true;
            await WaitForLayoutAsync(tableView);

            // [A, A/x, A/y, B, B/x, B/y, C, C/x, C/y], with only A, B and C shown.
            var groups = tableView.CollectionView.CollectionGroups!;
            Assert.AreEqual(9, groups.Count);
            Assert.AreEqual(3, tableView.GroupHeaderRows.Count(x => x.ActualHeight > 0 && x.VisualIndex >= 0));
            Assert.AreEqual(0, tableView.Items.Count);

            await tableView.ScrollGroupOrItemIntoView(groups[5]);
            await WaitForScrollToSettleAsync(tableView);

            groups = tableView.CollectionView.CollectionGroups!;
            Assert.IsTrue(((TableViewGroupInfo)((ICollectionViewGroup)groups[3]).Group).IsExpanded, "B is expanded");
            Assert.IsFalse(((TableViewGroupInfo)((ICollectionViewGroup)groups[0]).Group).IsExpanded, "A stays collapsed");
            Assert.IsFalse(((TableViewGroupInfo)((ICollectionViewGroup)groups[5]).Group).IsExpanded, "B/y keeps its own state");
            Assert.IsTrue(tableView.GroupHeaderRows.Any(x => x.VisualIndex >= 0 && Equals(x.GroupInfo?.Key, "y")), "the header of B/y is shown");

            ((CollectionView)tableView.CollectionView).CollapsedSubgroups = false;
            Assert.AreEqual(5, tableView.CollectionView.CollectionGroups!.Count);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task ScrollGroupOrItemIntoView_SubgroupOfTheOnlyCollapsedGroup_ExpandsIt()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, TableViewGroupState.Expanded, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));

        try
        {
            var collectionView = (CollectionView)tableView.CollectionView;

            collectionView.CollapsedSubgroups = true;
            GroupAt(tableView, 3).IsExpanded = false;
            await WaitForLayoutAsync(tableView);

            Assert.AreEqual(9, collectionView.CollectionGroups!.Count);
            Assert.AreEqual(2_000, tableView.Items.Count);

            await tableView.ScrollGroupOrItemIntoView(collectionView.CollectionGroups![5]);
            await WaitForScrollToSettleAsync(tableView);

            Assert.IsTrue(GroupAt(tableView, 3).IsExpanded);
            Assert.AreEqual(3_000, tableView.Items.Count);
            AssertHeaderAtTop(tableView, collectionView.CollectionGroups![5]);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task ScrollGroupOrItemIntoView_GroupThatNeedsNoReveal_DoesNotRebuildTheGroups()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, TableViewGroupState.Collapsed, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));

        try
        {
            var collectionView = (CollectionView)tableView.CollectionView;

            collectionView.CollapsedSubgroups = true;
            await WaitForLayoutAsync(tableView);

            var stale = GroupAt(tableView, 4);

            tableView.GroupDescriptions.RemoveAt(1);
            tableView.GroupDescriptions.Add(new GroupDescription(nameof(ZoomItem.Kind)));
            await WaitForLayoutAsync(tableView);

            var first = GroupAt(tableView, 0);

            // A group of a description that is gone, and a group that is already shown.
            await tableView.ScrollGroupOrItemIntoView(stale);
            await tableView.ScrollGroupOrItemIntoView(first);

            Assert.AreSame(first, GroupAt(tableView, 0));
            Assert.IsFalse(GroupAt(tableView, 3).IsExpanded);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task CollectionGroups_Regrouping_KeepsTheSameCollection()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000);
        var groups = tableView.CollectionView.CollectionGroups!;
        var resets = 0;
        var inserts = 0;

        void OnVectorChanged(Windows.Foundation.Collections.IObservableVector<object> sender, Windows.Foundation.Collections.IVectorChangedEventArgs e)
        {
            if (e.CollectionChange is Windows.Foundation.Collections.CollectionChange.Reset) resets++;
            else inserts++;
        }

        groups.VectorChanged += OnVectorChanged;

        try
        {
            tableView.GroupDescriptions.Add(new GroupDescription(nameof(ZoomItem.Kind)));
            await WaitForLayoutAsync(tableView);

            Assert.AreSame(groups, tableView.CollectionView.CollectionGroups);
            Assert.AreEqual(9, groups.Count);
            Assert.AreEqual(1, resets);
            Assert.AreEqual(0, inserts);

            tableView.UngroupAll();

            Assert.IsNull(tableView.CollectionView.CollectionGroups);
            Assert.AreEqual(0, groups.Count);
        }
        finally
        {
            groups.VectorChanged -= OnVectorChanged;
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task ScrollGroupOrItemIntoView_ItemOfACollapsedGroup_ExpandsItsGroups()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, TableViewGroupState.Collapsed, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));
        var item = ((ZoomItem[])tableView.ItemsSource!)[1_501];

        try
        {
            Assert.AreEqual(0, tableView.Items.Count);

            await tableView.ScrollGroupOrItemIntoView(item);
            await WaitForScrollToSettleAsync(tableView);

            // [A, B, B/x, B/y, C]
            Assert.IsFalse(GroupAt(tableView, 0).IsExpanded, "A stays collapsed");
            Assert.IsTrue(GroupAt(tableView, 1).IsExpanded, "B is expanded");
            Assert.IsFalse(GroupAt(tableView, 2).IsExpanded, "B/x stays collapsed");
            Assert.IsTrue(GroupAt(tableView, 3).IsExpanded, "B/y is expanded");
            Assert.AreEqual(500, tableView.Items.Count);
            Assert.IsNotNull(tableView.ContainerFromItem(item));
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task GetFirstItemAndGroupInView_EmptySource_ReturnsNothing()
    {
        var tableView = await CreateGroupedTableViewAsync(0);

        try
        {
            tableView.GetFirstItemAndGroupInView(out var item, out var group);
            await tableView.ScrollGroupOrItemIntoView("A");

            Assert.IsNull(item);
            Assert.IsNull(group);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task GetFirstItemAndGroupInView_Ungrouped_ReturnsOnlyTheItem()
    {
        var tableView = await CreateTableViewAsync(3_000);

        try
        {
            await ScrollToAsync(tableView, 4_000d);

            tableView.GetFirstItemAndGroupInView(out var item, out var group);

            var scrollViewer = GetScrollViewer(tableView);
            var row = (FrameworkElement)tableView.ContainerFromItem(item)!;
            var top = row.TransformToVisual(scrollViewer).TransformPoint(default).Y;

            Assert.IsTrue(top <= 0d && top + row.ActualHeight > 0d, "the item's row spans the top of the viewport");
            Assert.IsNull(group);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

#if WINDOWS
    [UITestMethod]
    public async Task SemanticZoom_PickingAGroupInTheZoomedOutView_ScrollsTheTableToIt()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, load: false);
        var groupsView = new ListView { ItemsSource = tableView.CollectionView.CollectionGroups };
        var semanticZoom = new SemanticZoom
        {
            Width = 600,
            Height = ViewportHeight,
            ZoomedInView = tableView,
            ZoomedOutView = groupsView
        };

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(semanticZoom);
        await WaitForLayoutAsync(tableView);

        try
        {
            Assert.AreSame(semanticZoom, tableView.SemanticZoomOwner);
            Assert.IsTrue(tableView.IsZoomedInView);
            Assert.IsTrue(tableView.IsActiveView);

            semanticZoom.IsZoomedInViewActive = false;
            await WaitForViewChangeAsync(semanticZoom, () => !tableView.IsActiveView);

            Assert.IsFalse(tableView.IsActiveView);

            // The view change starts from the focused item of the active view.
            await WaitUntilAsync(() => groupsView.ContainerFromIndex(2) is not null);
            Assert.IsTrue(((Control)groupsView.ContainerFromIndex(2)).Focus(FocusState.Keyboard));
            await Task.Delay(100);
            semanticZoom.ToggleActiveView();
            await WaitForViewChangeAsync(semanticZoom, () => tableView.IsActiveView);
            await WaitForScrollToSettleAsync(tableView);

            Assert.IsTrue(semanticZoom.IsZoomedInViewActive);
            Assert.IsTrue(tableView.IsActiveView);
            AssertHeaderAtTop(tableView, "C");
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(semanticZoom);
        }
    }

    [UITestMethod]
    public async Task SemanticZoom_ZoomingOut_ReportsTheGroupAtTheViewportTop()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000);

        try
        {
            var scrollViewer = GetScrollViewer(tableView);
            var source = new SemanticZoomLocation();
            var destination = new SemanticZoomLocation();

            await ScrollToAsync(tableView, scrollViewer.ExtentHeight / 2);

            tableView.StartViewChangeFrom(source, destination);

            Assert.AreEqual("B", ((ZoomItem)source.Item).Category);
            Assert.AreSame(tableView.CollectionView.CollectionGroups![1], destination.Item);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task SemanticZoom_ZoomingIn_ScrollsToTheGroupOfTheSource()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000);

        try
        {
            var source = new SemanticZoomLocation { Item = tableView.CollectionView.CollectionGroups![2] };
            var destination = new SemanticZoomLocation();

            tableView.StartViewChangeTo(source, destination);
            tableView.MakeVisible(destination);
            await WaitForScrollToSettleAsync(tableView);

            Assert.AreSame(source.Item, destination.Item);
            AssertHeaderAtTop(tableView, "C");
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task SemanticZoom_TappingAGroupHeader_ZoomsOutToItsGroup()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, load: false);
        var groupsView = new RecordingZoomView();
        var semanticZoom = new SemanticZoom
        {
            Width = 600,
            Height = ViewportHeight,
            ZoomedInView = tableView,
            ZoomedOutView = groupsView
        };

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(semanticZoom);
        await WaitForLayoutAsync(tableView);

        try
        {
            var groups = tableView.CollectionView.CollectionGroups!;
            var group = (TableViewGroupInfo)((ICollectionViewGroup)groups[2]).Group;

            Assert.IsTrue(tableView.ZoomOutToGroup(group));
            await WaitUntilAsync(() => !tableView.IsActiveView && groupsView.MadeVisible is not null);

            Assert.IsFalse(semanticZoom.IsZoomedInViewActive);
            Assert.AreSame(groups[2], groupsView.MadeVisible);
            Assert.IsFalse(tableView.ZoomOutToGroup(group));
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(semanticZoom);
        }
    }

    [UITestMethod]
    public async Task SemanticZoom_TappingANestedGroupHeader_ZoomsOutToThatSubgroup()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, load: false, TableViewGroupState.Expanded, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));
        var groupsView = new RecordingZoomView();
        var semanticZoom = new SemanticZoom
        {
            Width = 600,
            Height = ViewportHeight,
            ZoomedInView = tableView,
            ZoomedOutView = groupsView
        };

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(semanticZoom);
        await WaitForLayoutAsync(tableView);

        try
        {
            var groups = tableView.CollectionView.CollectionGroups!;

            Assert.IsTrue(tableView.ZoomOutToGroup((TableViewGroupInfo)((ICollectionViewGroup)groups[4]).Group));
            await WaitUntilAsync(() => !tableView.IsActiveView && groupsView.MadeVisible is not null);

            Assert.IsFalse(semanticZoom.IsZoomedInViewActive);
            Assert.AreSame(groups[4], groupsView.MadeVisible);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(semanticZoom);
        }
    }

    [UITestMethod]
    public async Task SemanticZoom_ZoomingOut_NestedGroups_ReportsTheInnermostGroup()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, TableViewGroupState.Expanded, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));

        try
        {
            var scrollViewer = GetScrollViewer(tableView);
            var groups = tableView.CollectionView.CollectionGroups!;
            var source = new SemanticZoomLocation();
            var destination = new SemanticZoomLocation();

            await tableView.ScrollGroupOrItemIntoView(groups[7]);
            await WaitForScrollToSettleAsync(tableView);
            await ScrollToAsync(tableView, scrollViewer.VerticalOffset + 400d);

            tableView.StartViewChangeFrom(source, destination);

            Assert.AreSame(groups[7], destination.Item);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task SemanticZoom_ListsTheSubgroupsOfCollapsedGroups()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, load: false, TableViewGroupState.Collapsed, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));
        var semanticZoom = new SemanticZoom
        {
            Width = 600,
            Height = ViewportHeight,
            ZoomedInView = tableView,
            ZoomedOutView = new RecordingZoomView()
        };

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(semanticZoom);
        await WaitForLayoutAsync(tableView);

        try
        {
            var first = GroupAt(tableView, 0);

            Assert.AreEqual(3, tableView.CollectionView.CollectionGroups!.Count, "only while zoomed out");

            semanticZoom.IsZoomedInViewActive = false;
            await WaitForViewChangeAsync(semanticZoom, () => !tableView.IsActiveView);

            Assert.AreEqual(9, tableView.CollectionView.CollectionGroups!.Count);
            Assert.AreSame(first, GroupAt(tableView, 0), "the groups shown are kept");

            var source = new SemanticZoomLocation { Item = tableView.CollectionView.CollectionGroups![7] };
            var destination = new SemanticZoomLocation();

            tableView.StartViewChangeTo(source, destination);
            tableView.MakeVisible(destination);
            await WaitForScrollToSettleAsync(tableView);

            Assert.AreEqual(9, tableView.CollectionView.CollectionGroups!.Count);
            Assert.IsTrue(tableView.GroupHeaderRows.Any(x => x.VisualIndex >= 0 && Equals(x.GroupInfo?.Key, "x")), "the header of C/x is shown");

            tableView.CompleteViewChangeTo(source, destination);

            // [A, B, C, C/x, C/y]
            Assert.AreEqual(5, tableView.CollectionView.CollectionGroups!.Count);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(semanticZoom);
        }
    }

    [UITestMethod]
    public async Task SemanticZoom_PickingASubgroupOfACollapsedGroup_ExpandsItAndZoomsIn()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, load: false, TableViewGroupState.Collapsed, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));
        var groupsView = new ListView { ItemsSource = tableView.CollectionView.CollectionGroups };
        var semanticZoom = new SemanticZoom
        {
            Width = 600,
            Height = ViewportHeight,
            ZoomedInView = tableView,
            ZoomedOutView = groupsView
        };

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(semanticZoom);
        await WaitForLayoutAsync(tableView);

        try
        {
            semanticZoom.IsZoomedInViewActive = false;
            await WaitForViewChangeAsync(semanticZoom, () => !tableView.IsActiveView && groupsView.ContainerFromIndex(5) is not null);

            Assert.AreEqual(9, groupsView.Items.Count);
            Assert.IsTrue(((Control)groupsView.ContainerFromIndex(5)).Focus(FocusState.Keyboard));
            await Task.Delay(100);
            semanticZoom.ToggleActiveView();
            await WaitForViewChangeAsync(semanticZoom, () => tableView.IsActiveView);
            await WaitForScrollToSettleAsync(tableView);

            Assert.IsTrue(semanticZoom.IsZoomedInViewActive);
            // [A, B, B/x, B/y, C]
            Assert.AreEqual(5, groupsView.Items.Count);
            Assert.IsTrue(GroupAt(tableView, 1).IsExpanded, "B is expanded");
            Assert.IsFalse(GroupAt(tableView, 0).IsExpanded, "A stays collapsed");
            Assert.IsTrue(tableView.GroupHeaderRows.Any(x => x.VisualIndex >= 0 && ReferenceEquals(x.GroupInfo, GroupAt(tableView, 3))), "the header of B/y is shown");
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(semanticZoom);
        }
    }

    [UITestMethod]
    public async Task SemanticZoom_RemovingTheTable_StopsListingCollapsedSubgroups()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, load: false, TableViewGroupState.Collapsed, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));
        var semanticZoom = new SemanticZoom
        {
            Width = 600,
            Height = ViewportHeight,
            ZoomedInView = tableView,
            ZoomedOutView = new RecordingZoomView()
        };

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(semanticZoom);
        await WaitForLayoutAsync(tableView);

        try
        {
            semanticZoom.IsZoomedInViewActive = false;
            await WaitForViewChangeAsync(semanticZoom, () => !tableView.IsActiveView);

            Assert.AreEqual(9, tableView.CollectionView.CollectionGroups!.Count);

            semanticZoom.ZoomedInView = new RecordingZoomView();
            await Task.Delay(100);

            Assert.IsNull(tableView.SemanticZoomOwner);
            Assert.AreEqual(3, tableView.CollectionView.CollectionGroups!.Count);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(semanticZoom);
        }
    }

    [UITestMethod]
    public async Task SemanticZoom_AsTheZoomedOutView_DoesNotListCollapsedSubgroups()
    {
        var tableView = await CreateGroupedTableViewAsync(3_000, load: false, TableViewGroupState.Collapsed, nameof(ZoomItem.Category), nameof(ZoomItem.Kind));
        var semanticZoom = new SemanticZoom
        {
            Width = 600,
            Height = ViewportHeight,
            ZoomedInView = new RecordingZoomView(),
            ZoomedOutView = tableView
        };

        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(semanticZoom);

        try
        {
            semanticZoom.IsZoomedInViewActive = false;
            await WaitForViewChangeAsync(semanticZoom, () => tableView.IsActiveView);
            await WaitForLayoutAsync(tableView);

            Assert.IsFalse(tableView.IsZoomedInView);

            semanticZoom.IsZoomedInViewActive = true;
            await WaitForViewChangeAsync(semanticZoom, () => !tableView.IsActiveView);

            Assert.AreEqual(3, tableView.CollectionView.CollectionGroups!.Count);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(semanticZoom);
        }
    }

    [UITestMethod]
    public async Task SemanticZoom_ZoomingOut_Ungrouped_ReportsOnlyTheItem()
    {
        var tableView = await CreateTableViewAsync(3_000);

        try
        {
            var source = new SemanticZoomLocation();
            var destination = new SemanticZoomLocation();

            tableView.StartViewChangeFrom(source, destination);

            Assert.IsNotNull(source.Item);
            Assert.IsNull(destination.Item);
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task GroupHeader_TapOnItsButton_IsNotATapOnTheHeader()
    {
        var tableView = await CreateGroupedTableViewAsync(300);

        try
        {
            var header = tableView.GroupHeaderRows.First(x => x.VisualIndex >= 0);
            var button = FindDescendant<Button>(header)!;
            var text = FindDescendant<TextBlock>(header, x => FindAncestor<Button>(x, header) is null)!;

            Assert.IsTrue(header.IsInInteractiveElement(button));
            Assert.IsTrue(header.IsInInteractiveElement(FindDescendant<FrameworkElement>(button, x => x is not Button)));
            Assert.IsFalse(header.IsInInteractiveElement(text));
            Assert.IsFalse(header.IsInInteractiveElement(header));

            var link = new Microsoft.UI.Xaml.Documents.Hyperlink();
            link.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "link" });
            var textWithLink = new TextBlock();
            textWithLink.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "see " });
            textWithLink.Inlines.Add(link);

            Assert.IsTrue(header.IsInInteractiveElement(textWithLink), "a tap on a hyperlink comes from its text block");

            button.IsTabStop = false;
            Assert.IsTrue(header.IsInInteractiveElement(button), "the sticky header's button is not a tab stop");
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }

    [UITestMethod]
    public async Task SemanticZoom_TappingAGroupHeader_DoesNothingOutsideASemanticZoom()
    {
        var tableView = await CreateGroupedTableViewAsync(300);

        try
        {
            var group = (TableViewGroupInfo)((ICollectionViewGroup)tableView.CollectionView.CollectionGroups![0]).Group;

            Assert.IsFalse(tableView.ZoomOutToGroup(group));
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
        }
    }
#endif

    private static void AssertHeaderAtTop(TableView tableView, string expectedKey)
    {
        AssertHeaderAtTop(tableView, x => Equals(x?.Key, expectedKey), expectedKey);
    }

    private static void AssertHeaderAtTop(TableView tableView, object collectionGroup)
    {
        var group = ((ICollectionViewGroup)collectionGroup).Group;

        AssertHeaderAtTop(tableView, x => ReferenceEquals(x, group), $"{group}");
    }

    private static void AssertHeaderAtTop(TableView tableView, Func<TableViewGroupInfo?, bool> isExpected, string name)
    {
        var scrollViewer = GetScrollViewer(tableView);

        Assert.IsTrue(
            tableView.GroupHeaderRows.Any(x => isExpected(x.GroupInfo)
                && x.VisualIndex >= 0
                && x.ActualHeight > 0
                && Math.Abs(x.TransformToVisual(scrollViewer).TransformPoint(default).Y) <= 1d),
            $"the header of group {name} should be at the top of the viewport");
    }

    private static TableViewGroupInfo GroupAt(TableView tableView, int index)
    {
        return (TableViewGroupInfo)((ICollectionViewGroup)tableView.CollectionView.CollectionGroups![index]).Group;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
        {
            await Task.Delay(50);
        }

        Assert.IsTrue(condition(), "the awaited state was not reached in 5 seconds");
        await Task.Delay(50);
    }

#if WINDOWS
    private static async Task WaitForViewChangeAsync(SemanticZoom semanticZoom, Func<bool> condition)
    {
        var completed = false;

        void OnCompleted(object sender, SemanticZoomViewChangedEventArgs e) => completed = true;

        semanticZoom.ViewChangeCompleted += OnCompleted;

        try
        {
            await WaitUntilAsync(() => completed && condition());
        }
        finally
        {
            semanticZoom.ViewChangeCompleted -= OnCompleted;
        }
    }

    private static T? FindDescendant<T>(DependencyObject parent, Func<T, bool>? predicate = null) where T : DependencyObject
    {
        for (var i = 0; i < Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(parent, i);

            if (child is T match && predicate?.Invoke(match) is not false)
            {
                return match;
            }

            if (FindDescendant(child, predicate) is { } descendant)
            {
                return descendant;
            }
        }

        return null;
    }

    private static T? FindAncestor<T>(DependencyObject element, DependencyObject stopAt) where T : DependencyObject
    {
        for (var parent = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(element);
             parent is not null && !ReferenceEquals(parent, stopAt);
             parent = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(parent))
        {
            if (parent is T match)
            {
                return match;
            }
        }

        return null;
    }
#endif

    private static async Task<TableView> CreateGroupedTableViewAsync(
        int itemCount,
        TableViewGroupState defaultGroupState = TableViewGroupState.Expanded,
        params string[] properties)
    {
        return await CreateGroupedTableViewAsync(itemCount, load: true, defaultGroupState, properties);
    }

    private static async Task<TableView> CreateGroupedTableViewAsync(
        int itemCount,
        bool load,
        TableViewGroupState defaultGroupState = TableViewGroupState.Expanded,
        params string[] properties)
    {
        var tableView = await CreateTableViewAsync(itemCount, load);

        tableView.DefaultGroupState = defaultGroupState;

        foreach (var property in properties.Length > 0 ? properties : [nameof(ZoomItem.Category)])
        {
            tableView.GroupDescriptions.Add(new GroupDescription(property));
        }

        if (load)
        {
            await WaitForLayoutAsync(tableView);
        }

        return tableView;
    }

    private static async Task<TableView> CreateTableViewAsync(int itemCount, bool load = true)
    {
        var categories = new[] { "A", "B", "C" };
        var perCategory = (itemCount + 2) / 3;
        var tableView = new TableView
        {
            Width = 600,
            Height = ViewportHeight,
            RowHeight = 40,
            AutoGenerateColumns = false
        };

        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Category",
            Width = new GridLength(200),
            Binding = new Binding { Path = new PropertyPath(nameof(ZoomItem.Category)) }
        });

        tableView.ItemsSource = Enumerable.Range(0, itemCount).Select(i => new ZoomItem
        {
            Id = i,
            Category = categories[i / perCategory],
            Kind = i % 2 is 0 ? "x" : "y"
        }).ToArray();

        if (load)
        {
            await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
            await WaitForLayoutAsync(tableView);
        }

        return tableView;
    }

#if WINDOWS
    private sealed partial class RecordingZoomView : Grid, ISemanticZoomInformation
    {
        public object? MadeVisible { get; private set; }

        public SemanticZoom? SemanticZoomOwner { get; set; }

        public bool IsActiveView { get; set; }

        public bool IsZoomedInView { get; set; }

        public void InitializeViewChange() { }

        public void CompleteViewChange() { }

        public void MakeVisible(SemanticZoomLocation item) => MadeVisible = item?.Item;

        public void StartViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination) { }

        public void StartViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination) { }

        public void CompleteViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination) { }

        public void CompleteViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination) { }
    }
#endif

    private sealed class ZoomItem
    {
        public int Id { get; set; }

        public string Category { get; set; } = string.Empty;

        public string Kind { get; set; } = string.Empty;
    }
}
