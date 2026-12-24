using RDCore.Forms.Model;

namespace RDCore.Forms.Tests.Model;

// What the collections of a component's items share, where a list's and a StatusBar's own tests do not show it: a TabStrip's tabs.
[TestClass]
public sealed class ItemCollectionTests
{
    [TestMethod]
    public void ATab_IsTheSameTab_AfterItIsRenamedAndMoved_AndAnEmptyNameFindsIt()
    {
        var tabs = Tabs.Of(new ComponentInstance(ComponentClasses.TabStrip, "TabStrip1"));
        var held = tabs[1];

        tabs.Replace(1, held with { Name = "" });
        tabs.Add("First", index: 0);

        Assert.AreEqual(2, tabs.IndexOf(held));
        Assert.AreEqual(2, tabs.IndexOf(""));
        tabs.Remove("");
        Assert.AreEqual(-1, tabs.IndexOf(held));
    }
}
