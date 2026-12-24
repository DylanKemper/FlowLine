using System.Text.RegularExpressions;

namespace FlowLine.Web.Tests;

/// <summary>Checks the static files together, so the font can't go missing offline.</summary>
[TestClass]
public sealed class WebAssetsTests
{
    private static readonly string Root = FindRoot();
    private static readonly string WebRoot = Path.Combine(Root, "src", "FlowLine.Web", "wwwroot");

    [TestMethod]
    public void TheStylesheet_UsesFontsThatExist()
    {
        var css = File.ReadAllText(Path.Combine(WebRoot, "css", "app.css"));
        var fonts = Regex.Matches(css, @"url\(""?([^"")]+\.woff2)""?\)");

        Assert.IsNotEmpty(fonts);
        foreach (Match font in fonts)
        {
            var path = Path.GetFullPath(Path.Combine(WebRoot, "css", font.Groups[1].Value));
            Assert.IsTrue(File.Exists(path), $"{path} is missing.");
        }
    }

    [TestMethod]
    public void TheServiceWorker_SavesFontsForOfflineUse()
    {
        var script = File.ReadAllText(Path.Combine(WebRoot, "service-worker.published.js"));

        StringAssert.Contains(script, @"/\.woff2$/");
    }

    [TestMethod]
    public void TheFont_HasItsLicenceAndNotice()
    {
        var licence = File.ReadAllText(Path.Combine(WebRoot, "fonts", "JetBrainsMono-LICENSE.txt"));
        var notices = File.ReadAllText(Path.Combine(Root, "THIRD-PARTY-NOTICES.md"));

        StringAssert.Contains(licence, "SIL OPEN FONT LICENSE Version 1.1");
        StringAssert.Contains(notices, "JetBrains Mono");
    }

    [TestMethod]
    public void ThePageTitle_IsFlowLine()
    {
        StringAssert.Contains(File.ReadAllText(Path.Combine(WebRoot, "index.html")), "<title>FlowLine</title>");
    }

    private static string FindRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "FlowLine.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("Can't find the folder with FlowLine.slnx.");
    }
}
