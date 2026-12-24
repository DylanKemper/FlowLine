using FlowLine.Core.Machines;
using FlowLine.Core.Planning;
using FlowLine.Core.Recipes;
using FlowLine.Web.State;

using Microsoft.Extensions.DependencyInjection;

namespace FlowLine.Web.Tests.State;

[TestClass]
public sealed class ServiceRegistrationTests
{
    [TestMethod]
    public void AddFlowLine_RegistersEverythingThePageNeeds()
    {
        using var provider = new ServiceCollection().AddFlowLine().BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsNotNull(scope.ServiceProvider.GetService<MachineCatalog>());
        Assert.IsNotNull(scope.ServiceProvider.GetService<RecipeCatalog>());
        Assert.IsNotNull(scope.ServiceProvider.GetService<Planner>());
        Assert.IsNotNull(scope.ServiceProvider.GetService<CalculatorState>());
    }

    [TestMethod]
    public void AddFlowLine_LoadsTheCatalogsOnlyOnce()
    {
        using var provider = new ServiceCollection().AddFlowLine().BuildServiceProvider();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        Assert.AreSame(
            first.ServiceProvider.GetRequiredService<RecipeCatalog>(),
            second.ServiceProvider.GetRequiredService<RecipeCatalog>());
        Assert.AreSame(
            first.ServiceProvider.GetRequiredService<MachineCatalog>(),
            second.ServiceProvider.GetRequiredService<MachineCatalog>());
    }

    [TestMethod]
    public void AddFlowLine_GivesEachUserTheirOwnCalculator()
    {
        using var provider = new ServiceCollection().AddFlowLine().BuildServiceProvider();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var firstState = first.ServiceProvider.GetRequiredService<CalculatorState>();

        Assert.AreSame(firstState, first.ServiceProvider.GetRequiredService<CalculatorState>());
        Assert.AreNotSame(firstState, second.ServiceProvider.GetRequiredService<CalculatorState>());
    }
}
