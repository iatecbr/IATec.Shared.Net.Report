namespace IATec.Shared.Net.Report.Tests.NetCore.Architecture;
using System.Text.RegularExpressions;
/// <summary>
/// Keeps every .NET Framework (net481) specific construct isolated in <c>src/Compat</c> or in
/// sibling <c>*.NetFramework.cs</c> / <c>*.Modern.cs</c> files. See <c>src/Compat/README.md</c>.
/// </summary>
public sealed partial class NetFrameworkCompatibilityTests
{
    private static readonly string SolutionRoot = FindSolutionRoot();
    private static readonly string[] CompatImporters =
    [
        "IATec.Shared.Net.Report.Abstractions",
        "IATec.Shared.Net.Report.Core",
        "IATec.Shared.Net.Report.QuestPdf",
    ];
    [GeneratedRegex(@"^\s*#\s*(if|elif)\b.*\b(NETFRAMEWORK|NET4\w*|NETSTANDARD\w*|NET481)\b", RegexOptions.Multiline)]
    private static partial Regex FrameworkConditional();
    [GeneratedRegex(@"^\s*(public|protected)\s+((static|sealed|abstract|partial|readonly|unsafe)\s+)*(class|struct|enum|interface|record|delegate)\b", RegexOptions.Multiline)]
    private static partial Regex PublicTypeDeclaration();
    [Fact]
    public void FrameworkConditionalCompilationShouldNotAppearOutsideCompatFolderOrPlatformFiles()
    {
        var violations = SourceFiles(Path.Combine(SolutionRoot, "src"))
            .Where(f => !IsUnderCompat(f))
            .Where(f => FrameworkConditional().IsMatch(File.ReadAllText(f)))
            .Select(f => Path.GetRelativePath(SolutionRoot, f))
            .ToList();
        Assert.True(
            violations.Count == 0,
            "Use src/Compat or *.NetFramework.cs/*.Modern.cs partial files instead of #if. Offending files: "
            + string.Join(", ", violations));
    }
    [Fact]
    public void CompatTypesShouldNeverBePublic()
    {
        var compatFiles = SourceFiles(Path.Combine(SolutionRoot, "src", "Compat")).ToList();
        Assert.NotEmpty(compatFiles);
        var violations = compatFiles
            .Where(f => PublicTypeDeclaration().IsMatch(File.ReadAllText(f)))
            .Select(f => Path.GetRelativePath(SolutionRoot, f))
            .ToList();
        Assert.True(violations.Count == 0, "Compat types must be internal: " + string.Join(", ", violations));
    }
    [Fact]
    public void OnlyMultiTargetedPackagesShouldImportCompatProps()
    {
        var importers = Directory.GetFiles(SolutionRoot, "*.csproj", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f).Contains("Compat.props", StringComparison.Ordinal))
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();
        Assert.Equal(CompatImporters, importers);
    }
    [Fact]
    public void CompatFolderShouldDocumentItself()
    {
        Assert.True(File.Exists(Path.Combine(SolutionRoot, "src", "Compat", "README.md")));
        Assert.True(File.Exists(Path.Combine(SolutionRoot, "src", "Compat", "Compat.props")));
    }
    private static bool IsUnderCompat(string file)
    {
        var compatRoot = Path.Combine(SolutionRoot, "src", "Compat") + Path.DirectorySeparatorChar;
        return file.StartsWith(compatRoot, StringComparison.Ordinal);
    }
    private static IEnumerable<string> SourceFiles(string root) =>
        Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
    private static string FindSolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && dir.GetFiles("*.slnx").Length == 0 && dir.GetFiles("*.sln").Length == 0)
        {
            dir = dir.Parent;
        }
        return dir?.FullName
            ?? throw new InvalidOperationException("Could not locate solution root.");
    }
}
