using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Windows.Foundation.Collections;

namespace WinUI.TableView.Tests;

/// <summary>
/// Tests the tree the collection view flattens: which rows it shows, at which depth, and how it follows the
/// expansion, the sorting, the filtering and the changes of the items and their children.
/// </summary>
[TestClass]
public class CollectionViewHierarchyTests
{
    [UITestMethod]
    public void ShowsOnlyRoots_WhenNothingIsExpanded()
    {
        var view = CreateView(CreateTree());

        Assert.AreEqual("A B C", Describe(view));
        Assert.IsTrue(view.IsHierarchical);
        Assert.IsTrue(view.HasChildren(view[0]));
        Assert.IsFalse(view.HasChildren(view[2]), "C has no children");
        Assert.IsFalse(view.IsRowExpanded(0));
    }

    [UITestMethod]
    public void Expand_InsertsTheChildren_AsOneChange()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        var changes = Record(view);

        Assert.IsTrue(view.SetExpanded(roots[0], true));

        Assert.AreEqual("A >A1 >A2 B C", Describe(view));
        Assert.IsTrue(view.IsRowExpanded(0));
        Assert.AreEqual(1, view.GetLevel(1));
        Assert.AreEqual(0, view.GetParentIndex(2));
        Assert.AreEqual(-1, view.GetParentIndex(3));

        Assert.AreEqual(1, changes.Count);
        Assert.AreEqual(CollectionChange.ItemInserted, changes[0].CollectionChange);
        Assert.AreEqual(1u, changes[0].Index);
        Assert.AreEqual(2, changes[0].Count);
        Assert.IsFalse(view.SetExpanded(roots[0], true), "already expanded");
    }

    [UITestMethod]
    public void Collapse_RemovesTheWholeSubtree_AsOneChange()
    {
        var roots = CreateTree();
        var view = CreateView(roots);

        view.SetExpanded(roots[0], true);
        view.SetExpanded(roots[0].Children[0], true);
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B C", Describe(view));

        var changes = Record(view);
        view.SetExpanded(roots[0], false);

        Assert.AreEqual("A B C", Describe(view));
        Assert.AreEqual(1, changes.Count);
        Assert.AreEqual(CollectionChange.ItemRemoved, changes[0].CollectionChange);
        Assert.AreEqual(1u, changes[0].Index);
        Assert.AreEqual(4, changes[0].Count);
        CollectionAssert.AreEqual(new[] { "A1", "A1a", "A1b", "A2" }, changes[0].Items!.Select(x => ((Node)x!).Name).ToArray());

        // What was expanded below it is remembered.
        view.SetExpanded(roots[0], true);
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B C", Describe(view));
    }

    [UITestMethod]
    public void PublicVectorChanged_ReportsSeveralRowsAsAReset()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        var changes = new List<CollectionChange>();
        view.VectorChanged += (_, e) => changes.Add(e.CollectionChange);

        view.SetExpanded(roots[0], true);
        view.SetExpanded(roots[1], true); // one child

        CollectionAssert.AreEqual(new[] { CollectionChange.Reset, CollectionChange.ItemInserted }, changes);
    }

    [UITestMethod]
    public void DefaultExpandedLevels_ExpandsThatManyLevels()
    {
        var view = CreateView(CreateTree());

        view.SetDefaultExpandedLevels(1, resetItems: false);
        Assert.AreEqual("A >A1 >A2 B >B1 C", Describe(view));

        view.SetDefaultExpandedLevels(int.MaxValue, resetItems: false);
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B >B1 C", Describe(view));

        view.SetDefaultExpandedLevels(0, resetItems: false);
        Assert.AreEqual("A B C", Describe(view));
    }

    [UITestMethod]
    public void DefaultExpandedLevels_KeepsWhatAnItemWasSetTo_UnlessReset()
    {
        var roots = CreateTree();
        var view = CreateView(roots);

        view.SetExpanded(roots[1], true);
        view.SetDefaultExpandedLevels(0, resetItems: false);
        Assert.AreEqual("A B >B1 C", Describe(view));

        view.SetDefaultExpandedLevels(0, resetItems: true);
        Assert.AreEqual("A B C", Describe(view));
    }

    [UITestMethod]
    public void Sorting_OrdersTheItemsOfEachParent()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SetDefaultExpandedLevels(int.MaxValue, resetItems: false);

        view.SortDescriptions.Add(new SortDescription(nameof(Node.Name), SortDirection.Descending));

        Assert.AreEqual("C B >B1 A >A2 >A1 >>A1b >>A1a", Describe(view));

        view.SortDescriptions.Clear();
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B >B1 C", Describe(view));
    }

    [UITestMethod]
    public void Filter_KeepsAnItemThatPasses_AndTheItemsItIsBelow()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SetDefaultExpandedLevels(int.MaxValue, resetItems: false);

        view.FilterDescriptions.Add(new FilterDescription(nameof(Node.Name), x => ((Node)x!).Name is "A1b" or "C"));

        Assert.AreEqual("A >A1 >>A1b C", Describe(view));
        Assert.IsTrue(view.HasChildren(roots[0]));
        Assert.IsFalse(view.HasChildren(roots[0].Children[0].Children[1]));

        view.FilterDescriptions.Clear();
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B >B1 C", Describe(view));
    }

    [UITestMethod]
    public void Filter_FindsAMatchBelowACollapsedItem()
    {
        var roots = CreateTree();
        var view = CreateView(roots);

        view.FilterDescriptions.Add(new FilterDescription(nameof(Node.Name), x => ((Node)x!).Name is "A1b"));

        Assert.AreEqual("A", Describe(view));
        Assert.IsTrue(view.HasChildren(roots[0]));

        view.SetExpanded(roots[0], true);
        view.SetExpanded(roots[0].Children[0], true);
        Assert.AreEqual("A >A1 >>A1b", Describe(view));
    }

    [UITestMethod]
    public void ChildAdded_ToAnExpandedItem_IsInsertedAfterItsSiblingsRows()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SetExpanded(roots[0], true);
        view.SetExpanded(roots[0].Children[0], true);
        var changes = Record(view);

        roots[0].Children.Insert(1, new Node("A1x"));
        Assert.AreEqual("A >A1 >>A1a >>A1b >A1x >A2 B C", Describe(view));
        Assert.AreEqual(4u, changes.Single().Index);

        roots[0].Children.Add(new Node("A3"));
        Assert.AreEqual("A >A1 >>A1a >>A1b >A1x >A2 >A3 B C", Describe(view));

        roots[0].Children.Insert(0, new Node("A0"));
        Assert.AreEqual("A >A0 >A1 >>A1a >>A1b >A1x >A2 >A3 B C", Describe(view));
    }

    [UITestMethod]
    public void ChildAdded_ToASortedLevel_GoesWhereTheSortingPutsIt()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SortDescriptions.Add(new SortDescription(nameof(Node.Name), SortDirection.Descending));
        view.SetExpanded(roots[0], true);
        Assert.AreEqual("C B A >A2 >A1", Describe(view));

        roots[0].Children.Add(new Node("A15"));

        Assert.AreEqual("C B A >A2 >A15 >A1", Describe(view));
    }

    [UITestMethod]
    public void ChildRemoved_TakesItsRowsWithIt()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SetDefaultExpandedLevels(int.MaxValue, resetItems: false);
        var changes = Record(view);

        roots[0].Children.RemoveAt(0);

        Assert.AreEqual("A >A2 B >B1 C", Describe(view));
        Assert.AreEqual(CollectionChange.ItemRemoved, changes.Single().CollectionChange);
        Assert.AreEqual(3, changes.Single().Count);
    }

    [UITestMethod]
    public void ChildrenCleared_OrReplaced_ShowsTheChildrenAsTheyAre()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SetDefaultExpandedLevels(int.MaxValue, resetItems: false);

        roots[0].Children[1] = new Node("A2x");
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2x B >B1 C", Describe(view));

        roots[0].Children.Move(0, 1);
        Assert.AreEqual("A >A2x >A1 >>A1a >>A1b B >B1 C", Describe(view));

        roots[0].Children.Clear();
        Assert.AreEqual("A B >B1 C", Describe(view));
        Assert.IsFalse(view.HasChildren(roots[0]));

        roots[0].Children.Add(new Node("A9"));
        Assert.AreEqual("A >A9 B >B1 C", Describe(view));
    }

    [UITestMethod]
    public void ChildrenOfACollapsedItem_AreNotListenedTo()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        var changes = Record(view);

        roots[0].Children.Add(new Node("A3"));
        Assert.AreEqual(0, changes.Count);
        Assert.AreEqual(0, roots[0].Children.Subscribers);

        view.SetExpanded(roots[0], true);
        Assert.AreEqual(1, roots[0].Children.Subscribers);
        Assert.AreEqual("A >A1 >A2 >A3 B C", Describe(view));

        view.SetExpanded(roots[0], false);
        Assert.AreEqual(0, roots[0].Children.Subscribers, "a collapsed item is let go of");
    }

    [UITestMethod]
    public void RootsAddedAndRemoved_BringAndTakeTheirRows()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SetDefaultExpandedLevels(int.MaxValue, resetItems: false);
        var changes = Record(view);

        var added = new Node("Ab", new Node("Ab1"));
        roots.Insert(1, added);
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 Ab >Ab1 B >B1 C", Describe(view));
        Assert.AreEqual(5u, changes[0].Index);
        Assert.AreEqual(2, changes[0].Count);

        roots.RemoveAt(0);
        Assert.AreEqual("Ab >Ab1 B >B1 C", Describe(view));
        Assert.AreEqual(5, changes[1].Count);
        Assert.AreEqual(1, added.Children.Subscribers, "the added root is listened to once");

        roots.Remove(added);
        Assert.AreEqual("B >B1 C", Describe(view));
        Assert.AreEqual(0, added.Children.Subscribers);
    }

    [UITestMethod]
    public void IsExpandedOfTheItem_IsReadAndWritten()
    {
        var roots = CreateTree();
        roots[1].IsExpanded = true;
        var view = CreateView(roots, withItemState: true);

        Assert.AreEqual("A B >B1 C", Describe(view));

        // The view writes the state to the item.
        view.SetExpanded(roots[0], true);
        Assert.IsTrue(roots[0].IsExpanded);
        Assert.AreEqual("A >A1 >A2 B >B1 C", Describe(view));

        // And follows the item.
        roots[1].IsExpanded = false;
        Assert.AreEqual("A >A1 >A2 B C", Describe(view));

        roots[0].Children[0].IsExpanded = true;
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B C", Describe(view));

        view.SetDefaultExpandedLevels(0, resetItems: true);
        Assert.AreEqual("A B C", Describe(view));
        Assert.IsFalse(roots[0].IsExpanded);
        Assert.IsFalse(roots[0].Children[0].IsExpanded);
    }

    [UITestMethod]
    public void PropertyChange_MovesTheRowAndItsSubtree_WithinItsSiblings()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SetDefaultExpandedLevels(int.MaxValue, resetItems: false);
        view.SortDescriptions.Add(new SortDescription(nameof(Node.Name), SortDirection.Ascending));
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B >B1 C", Describe(view));

        roots[0].Children[0].Name = "A9";
        Assert.AreEqual("A >A2 >A9 >>A1a >>A1b B >B1 C", Describe(view));

        roots[0].Name = "Z";
        Assert.AreEqual("B >B1 C Z >A2 >A9 >>A1a >>A1b", Describe(view));

        // The roots are kept in step, so a root added later still lands in order.
        roots.Add(new Node("D"));
        Assert.AreEqual("B >B1 C D Z >A2 >A9 >>A1a >>A1b", Describe(view));
    }

    [UITestMethod]
    public void PropertyChange_OfAFilteredProperty_RefiltersTheTree()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SetDefaultExpandedLevels(int.MaxValue, resetItems: false);
        view.FilterDescriptions.Add(new FilterDescription(nameof(Node.Name), x => ((Node)x!).Name.StartsWith('A')));
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2", Describe(view));

        var child = roots[0].Children[1];
        child.Name = "X2";
        Assert.AreEqual("A >A1 >>A1a >>A1b", Describe(view));

        // A child the filter hides is still listened to while the item it is below is expanded.
        child.Name = "A2";
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2", Describe(view));

        // The items below a hidden item are not, so the filter is refreshed for them.
        roots[1].Children[0].Name = "AB1";
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2", Describe(view));

        view.RefreshFilter();
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B >AB1", Describe(view));
    }

    [UITestMethod]
    public void ItemBelowItself_IsShownOnce()
    {
        var roots = CreateTree();
        roots[2].Children.Add(roots[2]);
        var view = CreateView(roots);

        view.SetDefaultExpandedLevels(int.MaxValue, resetItems: false);

        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B >B1 C >C", Describe(view));
        Assert.AreEqual(roots.Sum(Count) + 1, view.EnumerateHierarchy(roots).Count());

        static int Count(Node node) => 1 + node.Children.Where(x => !ReferenceEquals(x, node)).Sum(Count);
    }

    [UITestMethod]
    public void SameItemInTwoPlaces_ExpandsInBoth()
    {
        var shared = new Node("S", new Node("S1"));
        var roots = new TrackedCollection { new Node("A", shared), new Node("B", shared) };
        var view = CreateView(roots);
        view.SetDefaultExpandedLevels(1, resetItems: false);
        Assert.AreEqual("A >S B >S", Describe(view));

        view.SetExpanded(shared, true);
        Assert.AreEqual("A >S >>S1 B >S >>S1", Describe(view));
        Assert.AreEqual(1, shared.Children.Subscribers);

        shared.Children.Add(new Node("S2"));
        Assert.AreEqual("A >S >>S1 >>S2 B >S >>S1 >>S2", Describe(view));

        view.SetExpanded(shared, false);
        Assert.AreEqual("A >S B >S", Describe(view));
        Assert.AreEqual(0, shared.Children.Subscribers);
    }

    [UITestMethod]
    public void Detached_StopsListening_AndAttachKeepsAnUnchangedView()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SetExpanded(roots[0], true);
        var changes = Record(view);

        view.DetachFromSource();
        Assert.AreEqual(0, roots.Subscribers);
        Assert.AreEqual(0, roots[0].Children.Subscribers);
        Assert.AreEqual(0, roots[0].Children[0].Subscribers, "the items are let go of too");

        Assert.IsFalse(view.AttachToSource(), "the same tree is not a reset");
        Assert.AreEqual(0, changes.Count);
        Assert.AreEqual(1, roots[0].Children.Subscribers);
        Assert.AreEqual("A >A1 >A2 B C", Describe(view));

        view.DetachFromSource();
        roots[0].Children.Add(new Node("A3"));
        Assert.AreEqual("A >A1 >A2 B C", Describe(view), "not followed while detached");

        Assert.IsTrue(view.AttachToSource());
        Assert.AreEqual("A >A1 >A2 >A3 B C", Describe(view));
        Assert.AreEqual(CollectionChange.Reset, changes.Single().CollectionChange);
    }

    [UITestMethod]
    public void NewSource_LetsGoOfTheOldTree()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SetDefaultExpandedLevels(int.MaxValue, resetItems: false);
        Assert.AreEqual(1, roots[0].Children.Subscribers);

        view.Source = new TrackedCollection { new Node("X") };

        Assert.AreEqual("X", Describe(view));
        Assert.AreEqual(0, roots.Subscribers);
        Assert.AreEqual(0, roots[0].Children.Subscribers);
        Assert.AreEqual(0, roots[0].Children[0].Children.Subscribers);
        Assert.AreEqual(0, roots[0].Children[0].Subscribers);
    }

    [UITestMethod]
    public void TurningTheTreeOff_ShowsTheRootsAgain()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.SetDefaultExpandedLevels(int.MaxValue, resetItems: false);

        view.Hierarchy = null;

        Assert.AreEqual("A B C", Describe(view));
        Assert.IsFalse(view.IsHierarchical);
        Assert.AreEqual(0, roots[0].Children.Subscribers);
        Assert.AreEqual(0, view.GetLevel(1));
    }

    [UITestMethod]
    public void Grouped_ShowsTheRowsBelowTheItemsOfEachGroup()
    {
        var roots = CreateTree();
        roots[0].Kind = roots[2].Kind = "x";
        roots[1].Kind = "y";
        var view = CreateView(roots);
        view.DefaultGroupState = TableViewGroupState.Expanded;
        view.SetDefaultExpandedLevels(1, resetItems: false);
        view.GroupDescriptions.Add(new GroupDescription(nameof(Node.Kind)));

        Assert.AreEqual("A >A1 >A2 C B >B1", Describe(view));

        var rows = new TableViewVisualRows(view);
        Assert.AreEqual(8, rows.Count, "two headers and six rows");
        Assert.AreEqual("x", rows.GetGroupHeader(0)?.Key);
        Assert.AreEqual("y", rows.GetGroupHeader(5)?.Key);
        Assert.AreEqual(4, rows.GetItemIndex(6));

        view.SetExpanded(roots[0].Children[0], true);
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 C B >B1", Describe(view));

        roots[1].Children.Add(new Node("B2"));
        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 C B >B1 >B2", Describe(view));
    }

    [UITestMethod]
    public void RevealHierarchyItem_ExpandsTheItemsItIsBelow()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        var target = roots[0].Children[0].Children[1];

        Assert.IsTrue(view.RevealHierarchyItem(target));

        Assert.AreEqual("A >A1 >>A1a >>A1b >A2 B C", Describe(view));
        Assert.IsFalse(view.RevealHierarchyItem(new Node("nowhere")));
    }

    [UITestMethod]
    public void ChildrenAssignedLater_AreShownWhenTheItemSaysSo()
    {
        var lazy = new LazyNode("L");
        var view = new CollectionView(new List<object> { lazy })
        {
            Hierarchy = new HierarchyDescription
            {
                Children = x => ((LazyNode)x).Children,
                HasChildren = _ => true,
                ChildrenPropertyName = nameof(LazyNode.Children),
            }
        };

        Assert.IsTrue(view.HasChildren(lazy), "the item says it has children before it has any");

        view.SetExpanded(lazy, true);
        Assert.AreEqual(1, view.Count);
        Assert.IsTrue(view.IsRowExpanded(0));

        lazy.Children = [new LazyNode("L1"), new LazyNode("L2")];

        Assert.AreEqual(3, view.Count);
        Assert.AreEqual(1, view.GetLevel(2));
    }

    [UITestMethod]
    public void CurrentItem_StaysTheSameItem_AsRowsComeAndGo()
    {
        var roots = CreateTree();
        var view = CreateView(roots);
        view.MoveCurrentTo(roots[1]);
        Assert.AreEqual(1, view.CurrentPosition);

        view.SetExpanded(roots[0], true);
        Assert.AreEqual(3, view.CurrentPosition);
        Assert.AreSame(roots[1], view.CurrentItem);

        view.SetExpanded(roots[0], false);
        Assert.AreEqual(1, view.CurrentPosition);
    }

    [UITestMethod]
    public void LargeTree_ExpandsWithoutReadingWhatIsCollapsed()
    {
        var reads = 0;
        var roots = Enumerable.Range(0, 1000).Select(i => new Node($"R{i}", new Node($"R{i}a"))).ToList();
        var view = new CollectionView(roots)
        {
            Hierarchy = new HierarchyDescription
            {
                Children = x =>
                {
                    reads++;
                    return ((Node)x).Children;
                }
            }
        };

        Assert.AreEqual(1000, view.Count);
        Assert.AreEqual(0, reads, "nothing is expanded, so no children are read");

        view.SetExpanded(roots[500], true);
        Assert.AreEqual(1001, view.Count);
        Assert.IsTrue(reads <= 2, $"only the expanded item's children are read, not {reads}");
    }

    private static string Describe(CollectionView view)
    {
        return string.Join(' ', Enumerable.Range(0, view.Count).Select(i => new string('>', view.GetLevel(i)) + ((Node)view[i]!).Name));
    }

    private static List<VectorChangedEventArgs> Record(CollectionView view)
    {
        var changes = new List<VectorChangedEventArgs>();
        view.ViewChanged += (_, e) => changes.Add((VectorChangedEventArgs)e);

        return changes;
    }

    private static CollectionView CreateView(TrackedCollection roots, bool withItemState = false)
    {
        return new CollectionView(roots)
        {
            Hierarchy = new HierarchyDescription
            {
                Children = x => ((Node)x).Children,
                IsExpanded = withItemState ? x => ((Node)x).IsExpanded : null,
                SetIsExpanded = withItemState ? (x, value) => { ((Node)x).IsExpanded = value; return true; } : null,
                IsExpandedPropertyName = withItemState ? nameof(Node.IsExpanded) : null,
            }
        };
    }

    // A (A1 (A1a, A1b), A2), B (B1), C
    private static TrackedCollection CreateTree()
    {
        return
        [
            new Node("A", new Node("A1", new Node("A1a"), new Node("A1b")), new Node("A2")),
            new Node("B", new Node("B1")),
            new Node("C"),
        ];
    }

    /// <summary>
    /// A collection that counts the handlers listening to it, to see what the view holds on to.
    /// </summary>
    internal sealed class TrackedCollection : ObservableCollection<Node>
    {
        public int Subscribers { get; private set; }

        public override event NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add
            {
                base.CollectionChanged += value;
                Subscribers++;
            }
            remove
            {
                base.CollectionChanged -= value;
                Subscribers--;
            }
        }
    }

    internal sealed class Node : INotifyPropertyChanged
    {
        private PropertyChangedEventHandler? _propertyChanged;

        public Node(string name, params Node[] children)
        {
            Name = name;

            foreach (var child in children)
            {
                Children.Add(child);
            }
        }

        public string Name
        {
            get;
            set
            {
                field = value;
                _propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        }

        public string Kind { get; set; } = string.Empty;

        public bool IsExpanded
        {
            get;
            set
            {
                if (field == value) return;

                field = value;
                _propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
            }
        }

        public TrackedCollection Children { get; } = [];

        public int Subscribers { get; private set; }

        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _propertyChanged += value;
                Subscribers++;
            }
            remove
            {
                _propertyChanged -= value;
                Subscribers--;
            }
        }

        public override string ToString() => Name;
    }

    private sealed class LazyNode(string name) : INotifyPropertyChanged
    {
        public string Name { get; } = name;

        public List<LazyNode>? Children
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Children)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
