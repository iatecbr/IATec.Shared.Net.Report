using System.Reflection;
using Xunit.Abstractions;

namespace IATec.Shared.Net.Report.Tests.NetCore.Architecture;

public sealed class ProjectGraphTests(ITestOutputHelper output)
{
    private static readonly string SolutionRoot = FindSolutionRoot();

    private static string FindSolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && dir.GetFiles("*.slnx").Length == 0 && dir.GetFiles("*.sln").Length == 0)
        {
            dir = dir.Parent;
        }

        return dir?.FullName
            ?? throw new InvalidOperationException("Could not locate the solution root (.slnx/.sln file).");
    }
    
    private static readonly Dictionary<string, string[]> AllowedReferences = new()
    {
        ["IATec.Shared.Net.Report.Abstractions"] = [],
        ["IATec.Shared.Net.Report.Core"] = ["IATec.Shared.Net.Report.Abstractions"],
        ["IATec.Shared.Net.Report.QuestPdf"] = ["IATec.Shared.Net.Report.Abstractions", "IATec.Shared.Net.Report.Core"],
        ["IATec.Shared.Net.Report.AspNetCore"] = ["IATec.Shared.Net.Report.Abstractions", "IATec.Shared.Net.Report.Core"],
        ["IATec.Shared.Net.Report.Tests.NetCore"] = ["IATec.Shared.Net.Report.Abstractions", "IATec.Shared.Net.Report.Core", "IATec.Shared.Net.Report.QuestPdf", "IATec.Shared.Net.Report.AspNetCore", "IATec.Shared.Net.Report.Samples"],
        ["IATec.Shared.Net.Report.PackageSmoke"] = [],
        ["IATec.Shared.Net.Report.Tests.NetFramework"] = ["IATec.Shared.Net.Report.Abstractions", "IATec.Shared.Net.Report.Core", "IATec.Shared.Net.Report.QuestPdf"],
        ["IATec.Shared.Net.Report.Samples"] = ["IATec.Shared.Net.Report.Abstractions", "IATec.Shared.Net.Report.Core", "IATec.Shared.Net.Report.QuestPdf", "IATec.Shared.Net.Report.AspNetCore"]
    };

    private static readonly Dictionary<string, string[]> AllowedAreas = new()
    {
        ["IATec.Shared.Net.Report.Abstractions"] = ["Models", "Requests", "Results", "Interfaces", "Rendering"],
        ["IATec.Shared.Net.Report.Core"] = ["Generation", "Registry", "Validation", "Localization", "Assets", "Logging"],
        ["IATec.Shared.Net.Report.QuestPdf"] = ["Documents", "Components", "Themes", "Renderers", "Configuration"],
        ["IATec.Shared.Net.Report.AspNetCore"] = ["DependencyInjection", "HttpResults"]
    };

    [Fact]
    public void ProjectGraphShouldMatchAllowlist()
    {
        var projectFiles = Directory.GetFiles(SolutionRoot, "*.csproj", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains("$(USERPROFILE)", StringComparison.Ordinal)
                        && !f.Contains(".nuget", StringComparison.Ordinal))
            .ToList();

        var projectReferences = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        
        foreach (var projectFile in projectFiles)
        {
            var projectName = Path.GetFileNameWithoutExtension(projectFile);
            var content = File.ReadAllText(projectFile);
            var refs = ExtractProjectReferences(content);
            projectReferences[projectName] = refs;
        }

        var errors = new List<string>();

        foreach (var (project, refs) in projectReferences)
        {
            if (!AllowedReferences.TryGetValue(project, out var allowed))
            {
                errors.Add($"Project '{project}' is not in the allowlist of permitted projects.");
                continue;
            }

            foreach (var reference in refs)
            {
                if (!allowed.Contains(reference, StringComparer.Ordinal))
                {
                    errors.Add($"Project '{project}' references '{reference}' which is not in the allowlist. Allowed: [{string.Join(", ", allowed)}]");
                }
            }
        }

        Assert.Empty(errors);
    }

    [Fact]
    public void ProjectAreasShouldMatchSpecification()
    {
        var errors = new List<string>();

        foreach (var (project, expectedAreas) in AllowedAreas)
        {
            var projectPath = Path.Combine(SolutionRoot, "src", project);
            if (!Directory.Exists(projectPath))
            {
                projectPath = Path.Combine(SolutionRoot, "tests", project);
            }
            if (!Directory.Exists(projectPath))
            {
                projectPath = Path.Combine(SolutionRoot, "samples", project);
            }

            if (!Directory.Exists(projectPath))
            {
                errors.Add($"Project directory '{project}' not found.");
                continue;
            }

            var actualAreas = Directory.GetDirectories(projectPath)
                .Select(Path.GetFileName)
                .Where(d => !string.IsNullOrEmpty(d) && !d.StartsWith("bin", StringComparison.Ordinal) && !d.StartsWith("obj", StringComparison.Ordinal))
                .OrderBy(d => d, StringComparer.Ordinal)
                .ToArray();

            var expected = expectedAreas.OrderBy(a => a, StringComparer.Ordinal).ToArray();

            if (!actualAreas.SequenceEqual(expected, StringComparer.Ordinal))
            {
                errors.Add($"Project '{project}': functional areas diverge. Expected: [{string.Join(", ", expected)}], Found: [{string.Join(", ", actualAreas)}]");
            }
        }

        Assert.Empty(errors);
    }

    [Fact]
    public void AbstractionsShouldNotReferenceQuestPdf()
    {
        _ = output;
        AssertDoesNotReferenceQuestPdf("IATec.Shared.Net.Report.Abstractions");
    }

    [Fact]
    public void CoreShouldNotReferenceQuestPdf()
    {
        _ = output;
        AssertDoesNotReferenceQuestPdf("IATec.Shared.Net.Report.Core");
    }

    [Fact]
    public void AspNetCoreShouldNotReferenceQuestPdf()
    {
        _ = output;
        AssertDoesNotReferenceQuestPdf("IATec.Shared.Net.Report.AspNetCore");
    }

    private static void AssertDoesNotReferenceQuestPdf(string projectName)
    {
        var dllPath = FindAssembly(projectName);
        if (dllPath is null)
        {
            return;
        }

        var assembly = Assembly.LoadFrom(dllPath);
        var questPdfRef = assembly.GetReferencedAssemblies()
            .FirstOrDefault(a => a.Name?.Contains("QuestPDF", StringComparison.OrdinalIgnoreCase) == true);

        Assert.Null(questPdfRef);
    }

    private static string? FindAssembly(string projectName)
    {
        foreach (var configuration in new[] { "Release", "Debug" })
        {
            var candidate = Path.Combine(SolutionRoot, "src", projectName, "bin", configuration, "net10.0", $"{projectName}.dll");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static HashSet<string> ExtractProjectReferences(string csprojContent)
    {
        var refs = new HashSet<string>(StringComparer.Ordinal);
        var lines = csprojContent.Split('\n');
        
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("<ProjectReference Include=\"", StringComparison.Ordinal))
            {
                var start = trimmed.IndexOf("Include=\"", StringComparison.Ordinal) + 9;
                var end = trimmed.IndexOf('"', start);
                if (start > 8 && end > start)
                {
                    var path = trimmed.Substring(start, end - start);
                    // Normalizes Windows/Unix separators to extract the project name
                    // in a platform-independent way.
                    var normalized = path.Replace('\\', '/');
                    var fileName = normalized.Substring(normalized.LastIndexOf('/') + 1);
                    var projectName = Path.GetFileNameWithoutExtension(fileName);
                    refs.Add(projectName);
                }
            }
        }
        
        return refs;
    }
}