namespace IATec.Shared.Net.Report.Tests.NetCore.Packaging;

using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;

public sealed class NuGetPackagingTests
{
    private static readonly string SolutionRoot = FindSolutionRoot();

    private static readonly string[] PublishablePackages =
    [
        "IATec.Shared.Net.Report.Abstractions",
        "IATec.Shared.Net.Report.Core",
        "IATec.Shared.Net.Report.QuestPdf",
        "IATec.Shared.Net.Report.AspNetCore",
    ];

    // Feature: iatec-report-library, Property 31: Integridade do package manifest
    [Fact]
    public async Task AllFourPackagesShouldPackWithCompleteMetadataDocsLicenseSymbolsAndValidDependencies()
    {
        var versionsJson = await File.ReadAllTextAsync(Path.Combine(SolutionRoot, "eng", "versions.json"));
        using var versionsDoc = JsonDocument.Parse(versionsJson);

        var outputDir = Path.Combine(Path.GetTempPath(), "iatec-pack-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(outputDir);

        try
        {
            foreach (var packageId in PublishablePackages)
            {
                var projectPath = Path.Combine(SolutionRoot, "src", packageId, $"{packageId}.csproj");
                await RunDotnetPackAsync(projectPath, outputDir);

                var expectedVersion = versionsDoc.RootElement.GetProperty(packageId).GetProperty("version").GetString()!;
                var nupkgPath = Path.Combine(outputDir, $"{packageId}.{expectedVersion}.nupkg");
                var snupkgPath = Path.Combine(outputDir, $"{packageId}.{expectedVersion}.snupkg");

                Assert.True(File.Exists(nupkgPath), $"Missing nupkg: {nupkgPath}");
                Assert.True(File.Exists(snupkgPath), $"Missing snupkg: {snupkgPath}");

                await using (var nupkg = await ZipFile.OpenReadAsync(nupkgPath))
                {
                    var entries = nupkg.Entries.Select(e => e.FullName).ToHashSet(StringComparer.Ordinal);
                    Assert.Contains("README.md", entries);
                    Assert.Contains("CHANGELOG.md", entries);
                    Assert.Contains("LICENSE", entries);
                    Assert.Contains("THIRD-PARTY-NOTICES.md", entries);
                    Assert.Contains($"lib/net10.0/{packageId}.dll", entries);
                    Assert.Contains($"lib/net10.0/{packageId}.xml", entries);
                    // Abstractions, Core and QuestPdf also ship a .NET Framework build (src/Compat).
                    if (packageId != "IATec.Shared.Net.Report.AspNetCore")
                    {
                        Assert.Contains($"lib/net481/{packageId}.dll", entries);
                        Assert.Contains($"lib/net481/{packageId}.xml", entries);
                    }
                    else
                    {
                        Assert.DoesNotContain(entries, e => e.StartsWith("lib/net481/", StringComparison.Ordinal));
                    }

                    var nuspecEntry = nupkg.GetEntry($"{packageId}.nuspec");
                    Assert.NotNull(nuspecEntry);

                    await using var nuspecStream = await nuspecEntry.OpenAsync();
                    var nuspec = await XDocument.LoadAsync(nuspecStream, LoadOptions.None, CancellationToken.None);
                    var ns = nuspec.Root!.GetDefaultNamespace();
                    var metadata = nuspec.Root.Element(ns + "metadata")!;

                    Assert.Equal(packageId, metadata.Element(ns + "id")?.Value);
                    Assert.Equal(expectedVersion, metadata.Element(ns + "version")?.Value);
                    Assert.False(string.IsNullOrWhiteSpace(metadata.Element(ns + "description")?.Value));
                    Assert.False(string.IsNullOrWhiteSpace(metadata.Element(ns + "authors")?.Value));
                    Assert.Equal("MIT", metadata.Element(ns + "license")?.Value);
                    Assert.Equal("expression", metadata.Element(ns + "license")?.Attribute("type")?.Value);

                    var repoUrl = metadata.Element(ns + "repository")?.Attribute("url")?.Value ?? string.Empty;
                    Assert.StartsWith("https://", repoUrl, StringComparison.OrdinalIgnoreCase);

                    var dependencies = metadata
                        .Descendants(ns + "dependency")
                        .Select(d => (Id: d.Attribute("id")?.Value ?? string.Empty, Version: d.Attribute("version")?.Value ?? string.Empty))
                        .ToList();

                    // Internal dependencies must use [validated, next-major) ranges.
                    foreach (var dep in dependencies.Where(d => d.Id.StartsWith("IATec.Shared.Net.Report.", StringComparison.Ordinal)))
                    {
                        Assert.StartsWith("[", dep.Version, StringComparison.Ordinal);
                        Assert.EndsWith(")", dep.Version, StringComparison.Ordinal);
                    }

                    // QuestPDF must never appear as a dependency outside IATec.Shared.Net.Report.QuestPdf.
                    if (!string.Equals(packageId, "IATec.Shared.Net.Report.QuestPdf", StringComparison.Ordinal))
                    {
                        Assert.DoesNotContain(dependencies, d => d.Id.Equals("QuestPDF", StringComparison.OrdinalIgnoreCase));
                    }
                    else
                    {
                        Assert.Contains(dependencies, d => d.Id.Equals("QuestPDF", StringComparison.Ordinal));
                    }

                    // AspNetCore must declare FrameworkReference Microsoft.AspNetCore.App for net10.0.
                    if (string.Equals(packageId, "IATec.Shared.Net.Report.AspNetCore", StringComparison.Ordinal))
                    {
                        var fwRefs = metadata.Descendants(ns + "frameworkReference")
                            .Select(f => f.Attribute("name")?.Value)
                            .ToList();
                        Assert.Single(fwRefs);
                        Assert.Equal("Microsoft.AspNetCore.App", fwRefs[0]);
                    }
                }

                await using (var snupkg = await ZipFile.OpenReadAsync(snupkgPath))
                {
                    var entries = snupkg.Entries.Select(e => e.FullName).ToHashSet(StringComparer.Ordinal);
                    Assert.Contains($"lib/net10.0/{packageId}.pdb", entries);
                }
            }
        }
        finally
        {
            if (Directory.Exists(outputDir))
            {
                Directory.Delete(outputDir, recursive: true);
            }
        }
    }

    private static async Task RunDotnetPackAsync(string projectPath, string outputDir)
    {
        var dotnetExe = ResolveDotnetExecutable();
        var psi = new ProcessStartInfo(dotnetExe)
        {
            WorkingDirectory = SolutionRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add("pack");
        psi.ArgumentList.Add(projectPath);
        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add("Release");
        psi.ArgumentList.Add("--no-restore");
        psi.ArgumentList.Add("-o");
        psi.ArgumentList.Add(outputDir);

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start dotnet pack.");
        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        Assert.True(process.ExitCode == 0, $"dotnet pack failed for '{projectPath}' (exit {process.ExitCode}):\n{stdout}\n{stderr}");
    }

    private static string ResolveDotnetExecutable()
    {
        var homeDotnet = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".dotnet",
            OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");

        return File.Exists(homeDotnet) ? homeDotnet : "dotnet";
    }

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
