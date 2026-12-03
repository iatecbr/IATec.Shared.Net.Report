namespace IATec.Shared.Net.Report.Tests.NetCore.Core;
using System.Collections.Immutable;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Assets;
/// <summary>
/// Symbolic link containment of the local asset provider on net10.0. The net481 build rejects every
/// reparse point instead of following it; see the net481 test project.
/// </summary>
public sealed class AssetSymlinkTests
{
    private static readonly byte[] MinimalPngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];
    [Fact]
    public async Task FileSystemProviderShouldRejectSymlinkEscapingAuthorizedRoot()
    {
        var tempRoot = CreateTempDirectory();
        var outsideDir = CreateTempDirectory();
        try
        {
            var secretPath = Path.Combine(outsideDir, "secret.png");
            await File.WriteAllBytesAsync(secretPath, MinimalPngHeader);

            var linkPath = Path.Combine(tempRoot, "escape.png");
            File.CreateSymbolicLink(linkPath, secretPath);

            var provider = new FileSystemAssetProvider(new AssetPolicyOptions
            {
                LocalRoots = [new LocalAssetRoot(tempRoot)],
                AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
                MaxAssetBytes = 1024,
            });

            var result = await provider.GetAsync(AssetIdentifier.Create("escape.png"));
            Assert.True(result.IsFailed);
            var error = result.Errors.OfType<ReportError>().Single();
            Assert.Equal("asset.outside_root", error.Code);
            Assert.DoesNotContain(outsideDir, error.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
            Directory.Delete(outsideDir, recursive: true);
        }
    }

    [Fact]
    public async Task FileSystemProviderShouldRejectDirectorySymlinkEscapingAuthorizedRoot()
    {
        var tempRoot = CreateTempDirectory();
        var outsideDir = CreateTempDirectory();
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(outsideDir, "secret.png"), MinimalPngHeader);
            Directory.CreateSymbolicLink(Path.Combine(tempRoot, "linked"), outsideDir);
            var provider = PngOnlyProvider(tempRoot);
            var result = await provider.GetAsync(AssetIdentifier.Create("linked/secret.png"));
            Assert.True(result.IsFailed);
            var error = result.Errors.OfType<ReportError>().Single();
            Assert.Equal(ReportErrorCodes.AssetOutsideRoot, error.Code);
            Assert.DoesNotContain(outsideDir, error.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
            Directory.Delete(outsideDir, recursive: true);
        }
    }
    [Fact]
    public async Task FileSystemProviderShouldRejectChainedSymlinkThatEndsOutsideTheRoot()
    {
        var tempRoot = CreateTempDirectory();
        var outsideDir = CreateTempDirectory();
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(outsideDir, "secret.png"), MinimalPngHeader);
            // root/hop -> root/inner (inside) and root/inner/out -> outside: the final location is outside.
            Directory.CreateDirectory(Path.Combine(tempRoot, "inner"));
            Directory.CreateSymbolicLink(Path.Combine(tempRoot, "inner", "out"), outsideDir);
            Directory.CreateSymbolicLink(Path.Combine(tempRoot, "hop"), Path.Combine(tempRoot, "inner"));
            var provider = PngOnlyProvider(tempRoot);
            var result = await provider.GetAsync(AssetIdentifier.Create("hop/out/secret.png"));
            Assert.True(result.IsFailed);
            Assert.Equal(ReportErrorCodes.AssetOutsideRoot, result.Errors.OfType<ReportError>().Single().Code);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
            Directory.Delete(outsideDir, recursive: true);
        }
    }
    [Fact]
    public async Task FileSystemProviderShouldAcceptDirectorySymlinkThatStaysInsideTheRoot()
    {
        var tempRoot = CreateTempDirectory();
        try
        {
            Directory.CreateDirectory(Path.Combine(tempRoot, "inner"));
            await File.WriteAllBytesAsync(Path.Combine(tempRoot, "inner", "ok.png"), MinimalPngHeader);
            Directory.CreateSymbolicLink(Path.Combine(tempRoot, "alias"), Path.Combine(tempRoot, "inner"));
            var result = await PngOnlyProvider(tempRoot).GetAsync(AssetIdentifier.Create("alias/ok.png"));
            Assert.True(result.IsSuccess);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }
    private static FileSystemAssetProvider PngOnlyProvider(string root) => new(new AssetPolicyOptions
    {
        LocalRoots = [new LocalAssetRoot(root)],
        AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
        MaxAssetBytes = 1024,
    });
    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "iatec-report-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    [Fact]
    public async Task LocalAssetOutsideRootIsLoggedWithTheLogicalIdNotThePhysicalPath()
    {
        var root = Path.Combine(Path.GetTempPath(), "iatec-log-" + Guid.NewGuid().ToString("N"));
        var outside = Path.Combine(Path.GetTempPath(), "iatec-log-out-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(outside);
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(outside, "a.png"), [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
            Directory.CreateSymbolicLink(Path.Combine(root, "linked"), outside);
            var logger = new CapturingLogger<FileSystemAssetProvider>();
            var provider = new FileSystemAssetProvider(
                new AssetPolicyOptions
                {
                    LocalRoots = [new LocalAssetRoot(root)],
                    AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
                },
                logger);
            var result = await provider.GetAsync(AssetIdentifier.Create("linked/a.png"));
            Assert.True(result.IsFailed);
            var logged = Assert.Single(logger.Entries, e => e.EventId == 1102);
            Assert.Contains("linked/a.png", logged.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(outside, logged.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(root, logged.Message, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            Directory.Delete(outside, recursive: true);
        }
    }
}
