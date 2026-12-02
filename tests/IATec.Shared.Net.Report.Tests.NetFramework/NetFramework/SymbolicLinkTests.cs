namespace IATec.Shared.Net.Report.Tests.NetFramework;
using System.Collections.Immutable;
using System.Diagnostics;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Assets;
/// <summary>
/// On net481 the file provider cannot resolve link targets, so any reparse point below an authorized root is
/// rejected (fail closed). Junctions are used because creating symbolic links needs administrator rights.
/// </summary>
public sealed class SymbolicLinkTests
{
    private static readonly byte[] PngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];
    [Fact]
    public async Task RegularFilesInsideTheRootAreServed()
    {
        var root = NewDirectory();
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "sub"));
            await File.WriteAllBytesAsync(Path.Combine(root, "sub", "ok.png"), PngHeader);
            var result = await Provider(root).GetAsync(AssetIdentifier.Create("sub/ok.png"));
            Assert.True(result.IsSuccess);
            Assert.Equal(AssetFormat.Png, result.Value.Format);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
    [Fact]
    public async Task JunctionPointingOutsideTheRootIsRejected()
    {
        var root = NewDirectory();
        var outside = NewDirectory();
        var link = Path.Combine(root, "linked");
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(outside, "secret.png"), PngHeader);
            CreateJunction(link, outside);
            var result = await Provider(root).GetAsync(AssetIdentifier.Create("linked/secret.png"));
            Assert.True(result.IsFailed);
            var error = Assert.Single(result.Errors.OfType<ReportError>());
            Assert.Equal(ReportErrorCodes.AssetOutsideRoot, error.Code);
            Assert.DoesNotContain(outside, error.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            RemoveJunction(link);
            Directory.Delete(root, recursive: true);
            Directory.Delete(outside, recursive: true);
        }
    }
    [Fact]
    public async Task JunctionThatStaysInsideTheRootIsAlsoRejectedBecauseItCannotBeVerified()
    {
        var root = NewDirectory();
        var link = Path.Combine(root, "alias");
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "inner"));
            await File.WriteAllBytesAsync(Path.Combine(root, "inner", "ok.png"), PngHeader);
            CreateJunction(link, Path.Combine(root, "inner"));
            var result = await Provider(root).GetAsync(AssetIdentifier.Create("alias/ok.png"));
            Assert.True(result.IsFailed);
            Assert.Equal(ReportErrorCodes.AssetOutsideRoot, result.Errors.OfType<ReportError>().Single().Code);
        }
        finally
        {
            RemoveJunction(link);
            Directory.Delete(root, recursive: true);
        }
    }
    private static FileSystemAssetProvider Provider(string root) => new(new AssetPolicyOptions
    {
        LocalRoots = [new LocalAssetRoot(root)],
        AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
        MaxAssetBytes = 1024,
    });
    private static string NewDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "iatec-net481-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
    private static void CreateJunction(string link, string target)
    {
        var info = new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(info)!;
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, "mklink /J failed: " + process.StandardError.ReadToEnd());
    }
    // Deleting a junction non-recursively removes only the link, never the target's content.
    private static void RemoveJunction(string link)
    {
        if (Directory.Exists(link))
        {
            Directory.Delete(link, recursive: false);
        }
    }
}
