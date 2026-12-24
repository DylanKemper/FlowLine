using Bunit;

using FlowLine.Web.Layout;
using FlowLine.Web.Pages;

namespace FlowLine.Web.Tests;

internal static class CalculatorInLayout
{
    /// <summary>Draws the calculator inside the real layout, because the unit switch is in the header.</summary>
    public static IRenderedComponent<MainLayout> RenderCalculatorInLayout(this BunitContext context) =>
        context.Render<MainLayout>(parameters => parameters.Add(layout => layout.Body, builder =>
        {
            builder.OpenComponent<Calculator>(0);
            builder.CloseComponent();
        }));
}
