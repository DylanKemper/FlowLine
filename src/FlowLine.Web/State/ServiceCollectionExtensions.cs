using FlowLine.Core.Machines;
using FlowLine.Core.Planning;
using FlowLine.Core.Recipes;

using Microsoft.Extensions.DependencyInjection;

namespace FlowLine.Web.State;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers Core and the calculator state. Program.cs and the tests both use this.</summary>
    public static IServiceCollection AddFlowLine(this IServiceCollection services)
    {
        // The catalogs never change, so load them once. The factories pick the built-in
        // constructors: left to itself, the container would pass MachineCatalog an empty list.
        services.AddSingleton(_ => new MachineCatalog());
        services.AddSingleton(_ => new RecipeCatalog());
        services.AddSingleton<Planner>();
        services.AddSingleton<ItemIcons>();

        // One calculator per user. In the browser, "scoped" lasts as long as the page is open.
        services.AddScoped<CalculatorState>();
        services.AddScoped<UnitPreference>();

        return services;
    }
}
