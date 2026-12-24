using RDCore.Forms.Libraries;
using RDCore.Forms.Model;
using RDCore.SDK.Runtime.Libraries;
using P = RDCore.Forms.Model.Properties;

namespace RDCore.Forms.Tests.Model;

// The description of the items a component holds, and what a host does with it alone: every class of items is served by the same calls.
[TestClass]
public sealed class ItemClassTests
{
    // A component of each class of items, with two of them: "a" and "b".
    private static readonly Dictionary<string, Func<ComponentInstance>> Components = new()
    {
        ["ListItem"] = () => new ComponentInstance(ComponentClasses.ListBox, "List1").Set(P.Items, new ListItem[] { new("a") { Name = "a" }, new("b") { Name = "b" } }),
        ["StatusBarItem"] = () => new ComponentInstance(ComponentClasses.StatusBar, "Status1")
            .Set(P.StatusBarItems, new StatusBarItem[] { new() { Name = "a" }, new() { Name = "b" } }),
        ["TreeItem"] = () => new ComponentInstance(ComponentClasses.TreeView, "Tree1").Set(P.TreeItems, new TreeItem[] { new("a") { Name = "a" }, new("b") { Name = "b" } }),
        ["ListImage"] = () => new ComponentInstance(ComponentClasses.ImageList, "Images1")
            .Set(P.ListImages, new ListImage[] { new(TestPictures.Gif1x1) { Name = "a" }, new(TestPictures.Gif1x1) { Name = "b" } }),
        ["Tab"] = () => new ComponentInstance(ComponentClasses.TabStrip, "Tabs1").Set(P.Tabs, new Tab[] { new("a", "a"), new("b", "b") }),
    };

    private static int CodeOf(Action action) => Assert.ThrowsExactly<FormErrorException>(action).Error.Number;

    private static ItemCollection ItemsOf(ComponentInstance component) => ItemClass.ItemsOf(component)!;

    // A value of a member's type that no item of these tests has.
    private static FormValue Another(string typeName, FormValue current) => typeName switch
    {
        "String" => FormValue.FromString("other"),
        "Boolean" => FormValue.FromBoolean(!current.AsBoolean()),
        "Double" => FormValue.FromDouble(12.5),
        "Integer" => FormValue.FromInteger(2),
        "Variant" => FormValue.FromDouble(7.5),
        "Picture" => FormValue.FromObject(TestPictures.Bitmap2x2),
        _ => FormValue.Nothing,
    };

    [TestMethod]
    public void EveryClassOfItems_IsAComponentsOfTheseTests() =>
        CollectionAssert.AreEquivalent(Components.Keys, ItemClass.All.Select(each => each.Name).ToArray());

    // Each member read from an item, and each the RDForms library lets a program write, assigned and read back from the component.
    [TestMethod]
    [DataRow("ListItem")]
    [DataRow("StatusBarItem")]
    [DataRow("TreeItem")]
    [DataRow("ListImage")]
    [DataRow("Tab")]
    public void AMember_IsReadAsItsType_AndAssignedWhereTheLibrarySaysSo_AndOnThatItemAlone(string className)
    {
        Assert.IsTrue(RDFormsLibraries.Instance.TryGet(RDFormsLibraries.RDForms, out var library));
        var described = library.Classes.Single(declared => declared.Name == className).Members;
        var itemClass = ItemClass.Of(ItemsOf(Components[className]())[0]);
        Assert.AreEqual(className, itemClass.Name);
        CollectionAssert.AreEquivalent(described.Select(member => member.Name).Distinct().ToArray(), itemClass.Members.Select(member => member.Name).ToArray());

        foreach (var member in itemClass.Members.Where(member => member.Value is not null))
        {
            var component = Components[className]();
            var held = ItemsOf(component)["B"];
            var other = ItemsOf(component)[0];
            var typeName = member.Value!.TypeName;
            var before = member.Read(component, held);
            var kind = typeName switch
            {
                "Variant" => FormValueKind.String,
                "Picture" or "TreeItem" or "TreeItems" => FormValueKind.Object,
                _ => Enum.Parse<FormValueKind>(typeName),
            };
            Assert.AreEqual(kind, before.Kind, member.Name);

            var value = Another(typeName, before);
            // MSForms declares a Property Let for a Tab's Index, which no item's Index has here.
            if (member.Name != "Index" && described.Any(declared => declared.Name == member.Name && declared.Kind == MemberKind.PropertyLet))
            {
                var changed = member.Assign(component, held, value);
                Assert.AreEqual(value, member.Read(component, held), member.Name);
                Assert.AreSame(changed, ItemsOf(component)[1], member.Name);
                Assert.AreSame(other, ItemsOf(component)[0], member.Name);
            }
            else
                Assert.AreEqual(383, CodeOf(() => member.Assign(component, held, value)), member.Name);
        }
    }

    [TestMethod]
    [DataRow("ListItem", 381)]
    [DataRow("StatusBarItem", 381)]
    [DataRow("TreeItem", 381)]
    [DataRow("ListImage", 381)]
    [DataRow("Tab", 5)]
    public void AnItemThatWasRemoved_KeepsItsValues_HasNoIndex_AndTakesNone(string className, int error)
    {
        var component = Components[className]();
        var held = ItemsOf(component)[1];
        var itemClass = ItemClass.Of(held);
        Assert.AreEqual(FormValue.FromLong(1), itemClass.Member("index")!.Read(component, held));
        // A list's items are removed by the list, and any other by its items.
        if (component.Class.Has(P.Items))
            component.Set(P.Items, [component.Get(P.Items)[0]]);
        else
            ItemsOf(component).Remove("B");

        Assert.AreEqual(FormValue.FromLong(-1), itemClass.Member("Index")!.Read(component, held));
        Assert.AreEqual(FormValue.FromString("b"), itemClass.Member("Name")!.Read(component, held));
        Assert.AreEqual(error, CodeOf(() => itemClass.Member("Tag")!.Assign(component, held, FormValue.FromString("x"))));
        Assert.IsNull(itemClass.Member("Key"));
    }

    [TestMethod]
    [DataRow("StatusBarItem", "Caption")]
    [DataRow("TreeItem", "Text")]
    [DataRow("ListImage", "Picture")]
    [DataRow("Tab", "Caption")]
    public void AnItem_IsAddedWithWhatItShows_AndRemoved_ByTheCallsOfEveryClass(string className, string shownBy)
    {
        var component = Components[className]();
        var items = ItemsOf(component);
        var shown = Another(items.Class.Shown!.TypeName, default);

        var added = items.Add("c", shown, 0);
        items.Remove(1);

        Assert.AreEqual(shownBy, items.Class.Shown!.Name);
        Assert.AreEqual(shown, items.Class.Member(shownBy)!.Read(component, added));
        Assert.AreEqual("c b", string.Join(" ", Enumerable.Range(0, items.Count).Select(index => items[index].Name)));
        Assert.AreEqual(13, CodeOf(() => items.Add("d", FormValue.FromObject(new object()), null)));
        Assert.AreEqual(5, CodeOf(() => items.Add("B", shown, null)));
        items.Clear();
        Assert.AreEqual(0, items.Count);
    }

    [TestMethod]
    public void AListsItems_AreNotAddedOrRemovedThere_438()
    {
        var items = ItemsOf(Components["ListItem"]());

        Assert.IsNull(items.Class.Shown);
        Assert.AreEqual("438 438 438 438", string.Join(" ", CodeOf(() => items.Add("c", null, null)), CodeOf(() => items.Remove(0)), CodeOf(() => items.Remove("a")),
            CodeOf(items.Clear)));
        Assert.AreEqual(2, items.Count);
    }

    // An item under another is reached, read and changed as one of the TreeView's own, by the same calls.
    [TestMethod]
    public void AnItemUnderAnother_IsOfItsParentsItems_WhichAreTheSameCollectionAfterAChange()
    {
        var tree = Components["TreeItem"]();
        var above = ItemsOf(tree)[0];
        var itemClass = ItemClass.Of(above);
        ItemCollection Under() => (ItemCollection)itemClass.Member("Items")!.Read(tree, above).AsObject()!;
        FormValue Read(string member, ComponentItem item) => itemClass.Member(member)!.Read(tree, item);

        var identity = Under().Identity;
        var first = Under().Add("c", null, null);
        var second = Under().Add("d", null, null);
        itemClass.Member("Text")!.Assign(tree, second, FormValue.FromString("changed"));

        Assert.AreSame(identity, Under().Identity);
        Assert.AreNotSame(identity, ItemsOf(tree).Identity);
        Assert.AreSame(tree, ItemsOf(tree).Identity);
        Assert.AreEqual("0 1", $"{Read("Index", first).AsLong()} {Read("Index", second).AsLong()}");
        Assert.AreEqual(@"a\changed", Read("FullPath", second).AsString());
        Assert.AreSame(above.Identity, ((ComponentItem)Read("Parent", second).AsObject()!).Identity);
        Assert.AreEqual(FormValue.Nothing, Read("Parent", above));
        Assert.AreEqual(438, CodeOf(() => Read("EnsureVisible", above)));
        Assert.AreEqual(438, CodeOf(() => itemClass.Member("EnsureVisible")!.Assign(tree, above, FormValue.Empty)));
    }

    [TestMethod]
    public void ANumber_IsRoundedAndChecked_AndAValueOfAnotherTypeRefused_AndNothingChanges()
    {
        var bar = Components["StatusBarItem"]();
        var item = ItemsOf(bar)[0];
        int Refused(string member, FormValue value) => CodeOf(() => ItemClass.Of(item).Member(member)!.Assign(bar, item, value));

        Assert.AreEqual("94 13 6 380 380 94 481 5", string.Join(" ", Refused("Caption", FormValue.Null), Refused("Width", FormValue.FromString("wide")),
            Refused("Alignment", FormValue.FromLong(40000)), Refused("Alignment", FormValue.FromLong(3)), Refused("Width", FormValue.FromLong(-1)),
            Refused("Enabled", FormValue.Null), Refused("Icon", FormValue.FromObject(TestPictures.Hex("89504E47"))), Refused("Name", FormValue.FromString("B"))));
        Assert.AreSame(item, ItemsOf(bar)[0]);
        ItemClass.Of(item).Member("Alignment")!.Assign(bar, item, FormValue.FromDouble(1.6));
        Assert.AreEqual(TextAlignment.Center, bar.Get(P.StatusBarItems)[0].Alignment);
    }

    [TestMethod]
    public void AComponentWithNoItems_IsAnArgumentError()
    {
        var item = new ListItem("a");
        Assert.ThrowsExactly<ArgumentException>(() => ItemClass.Of(item).Member("Tag")!.Read(new ComponentInstance(ComponentClasses.Label, "Label1"), item));
    }
}
