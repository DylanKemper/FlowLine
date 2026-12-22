using FlowLine.Core.Machines;
using FlowLine.Core.Tests.Planning;

namespace FlowLine.Core.Tests.Machines;

[TestClass]
public class MachineCatalogTests
{
    private static readonly MachineCatalog Catalog = new([new FakeScalingMachine(), new FakeFixedRateMachine()]);

    [TestMethod]
    public void Find_ReturnsTheMachineWithThatId()
    {
        Assert.IsInstanceOfType<FakeFixedRateMachine>(Catalog.Find("fake-fixed"));
    }

    [TestMethod]
    public void Find_ReturnsNull_ForAnUnknownId()
    {
        Assert.IsNull(Catalog.Find("mechanical-drill"));
    }

    [TestMethod]
    public void All_KeepsTheOrderGiven()
    {
        CollectionAssert.AreEqual(
            new[] { "fake-scaling", "fake-fixed" },
            Catalog.All.Select(m => m.Id).ToArray());
    }

    [TestMethod]
    public void DuplicateIds_FailNamingTheId()
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(
            () => new MachineCatalog([new FakeScalingMachine(), new FakeScalingMachine()]));

        Assert.Contains("fake-scaling", ex.Message);
    }

    [TestMethod]
    public void BuiltIn_HasTheMechanicalPress()
    {
        Assert.IsInstanceOfType<MechanicalPress>(new MachineCatalog().Find("mechanical-press"));
    }
}
