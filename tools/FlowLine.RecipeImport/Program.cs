using System.Text.Json;

using FlowLine.RecipeImport;

const string Usage = """
    Regenerates src/FlowLine.Core/Recipes/recipes.json from a Create release.

    Usage:
      dotnet run --project tools/FlowLine.RecipeImport -- <create-folder> --create-version <version> [--out <file>]

      <create-folder>     An extracted Create source download for a release tag,
                          such as mc1.21.1-6.0.10. It must contain src/generated/resources/data.
      --create-version    The Create version to record, such as 6.0.10.
      --out               Where to write recipes.json. Defaults to Core's copy.

    Run it from anywhere inside the FlowLine repo.
    """;

string? createFolder = null;
string? createVersion = null;
string? outPath = null;

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "-h" or "--help":
            Console.WriteLine(Usage);
            return 0;
        case "--create-version" when i + 1 < args.Length:
            createVersion = args[++i];
            break;
        case "--out" when i + 1 < args.Length:
            outPath = args[++i];
            break;
        default:
            createFolder ??= args[i];
            break;
    }
}

if (createFolder is null || createVersion is null)
{
    Console.Error.WriteLine(Usage);
    return 1;
}

var repoRoot = FindRepoRoot(Directory.GetCurrentDirectory());
if (repoRoot is null)
{
    Console.Error.WriteLine("Run this from inside the FlowLine repo (no FlowLine.slnx found above the current folder).");
    return 1;
}

var dataFolder = Path.Combine(createFolder, "src", "generated", "resources", "data");
if (!Directory.Exists(dataFolder))
{
    Console.Error.WriteLine($"{dataFolder} doesn't exist. Point at the top folder of the extracted Create download.");
    return 1;
}

var listsFolder = Path.Combine(repoRoot, "tools", "FlowLine.RecipeImport", "Data");
var settings = new ImportSettings(
    createVersion,
    RecipeTypes.Machines,
    ReadList(Path.Combine(listsFolder, "tag-items.json")),
    ReadList(Path.Combine(listsFolder, "item-names.json")));

var files = Directory
    .EnumerateFiles(dataFolder, "*.json", SearchOption.AllDirectories)
    .Select(path => Path.GetRelativePath(dataFolder, path))
    .Where(relative => relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) is [_, "recipe", ..])
    .Select(relative => new SourceFile(relative, File.ReadAllText(Path.Combine(dataFolder, relative))));

ImportResult result;
try
{
    result = RecipeImporter.Import(files, settings);
}
catch (InvalidDataException ex)
{
    Console.Error.WriteLine($"Import stopped: {ex.Message}");
    Console.Error.WriteLine("Fix the hand-written lists in tools/FlowLine.RecipeImport/Data, then run again.");
    return 1;
}

outPath ??= Path.Combine(repoRoot, "src", "FlowLine.Core", "Recipes", "recipes.json");
File.WriteAllText(outPath, result.Json);

Console.WriteLine($"Wrote {result.ImportedIds.Count} recipes to {outPath}.");
foreach (var group in result.Skipped.GroupBy(s => s.Reason).OrderByDescending(g => g.Count()))
{
    Console.WriteLine($"Skipped {group.Count()}: {group.Key}");
}

Console.WriteLine("Review the diff, run dotnet test, and spot-check a few recipes in the game.");
return 0;

static Dictionary<string, string> ReadList(string path) =>
    JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))
        ?? throw new InvalidDataException($"{path} is empty.");

static string? FindRepoRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "FlowLine.slnx")))
        {
            return dir.FullName;
        }
    }

    return null;
}
