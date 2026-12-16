using FlowLine.Core.Items;

namespace FlowLine.Core.Tests.Items;

[TestClass]
public class ItemIdTests
{
    [TestMethod]
    public void ToString_ReturnsTheFullId()
    {
        Assert.AreEqual("minecraft:iron_ingot", new ItemId("minecraft:iron_ingot").ToString());
    }

    [TestMethod]
    public void Ids_WithTheSameValue_AreEqual()
    {
        Assert.AreEqual(new ItemId("create:iron_sheet"), new ItemId("create:iron_sheet"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("iron_ingot")]
    [DataRow(":iron_ingot")]
    [DataRow("minecraft:")]
    [DataRow("minecraft:iron:ingot")]
    public void Constructor_RejectsIdsThatAreNotNamespaced(string value)
    {
        Assert.ThrowsExactly<ArgumentException>(() => new ItemId(value));
    }
}
