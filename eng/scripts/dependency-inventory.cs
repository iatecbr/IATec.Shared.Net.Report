#:property IsPackable=false
#:property PublishAot=false
#:property TreatWarningsAsErrors=false
#:property AnalysisMode=Default
#:property EnforceCodeStyleInBuild=false
#:property GenerateDocumentationFile=false
#:property ManagePackageVersionsCentrally=false
#:property RestorePackagesWithLockFile=false
// Generates and verifies eng/dependency-inventory.json for the publishable packages.
//
//   dotnet run eng/scripts/dependency-inventory.cs            # rewrite the inventory
//   dotnet run eng/scripts/dependency-inventory.cs -- --check # fail if it is stale or a license is not allowed
//
// Run after a restore/build. Licenses come from each package's .nuspec in the global packages folder
// and are checked against eng/allowed-licenses.json (allowed SPDX ids + per-package decisions).
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;

var check = args.Contains("--check");
var root = FindRoot();
var allowedFile = Path.Combine(root, "eng", "allowed-licenses.json");
var inventoryFile = Path.Combine(root, "eng", "dependency-inventory.json");
var allowed = JsonNode.Parse(File.ReadAllText(allowedFile))!;
var allowedIds = allowed["allowed"]!.AsArray().Select(n => n!.GetValue<string>()).ToHashSet(StringComparer.OrdinalIgnoreCase);
var decisions = allowed["decisions"]?.AsObject() ?? [];

var packagesFolder = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");

var projects = new[] { "Abstractions", "Core", "QuestPdf", "AspNetCore" }
    .Select(n => Path.Combine(root, "src", $"IATec.Shared.Net.Report.{n}", $"IATec.Shared.Net.Report.{n}.csproj"));

var direct = new SortedDictionary<string, JsonNode?>(StringComparer.Ordinal);
var transitive = new SortedDictionary<string, JsonNode?>(StringComparer.Ordinal);
foreach (var project in projects)
{
    var json = JsonNode.Parse(Run("dotnet", $"list \"{project}\" package --include-transitive --format json"))!;
    foreach (var p in json["projects"]!.AsArray())
    {
        foreach (var framework in p!["frameworks"]?.AsArray() ?? [])
        {
            Collect(framework!["topLevelPackages"], direct, framework["framework"]!.GetValue<string>());
            Collect(framework["transitivePackages"], transitive, framework["framework"]!.GetValue<string>());
        }
    }
}
foreach (var id in direct.Keys) transitive.Remove(id);

var failures = new List<string>();
foreach (var (key, node) in direct.Concat(transitive))
{
    var license = node!["license"]!.GetValue<string>();
    var id = key.Split('@')[0];
    var effective = decisions[id]?["license"]?.GetValue<string>() ?? license;
    if (!allowedIds.Contains(effective) && decisions[id] is null)
    {
        failures.Add($"{key}: license '{license}' is not in eng/allowed-licenses.json (add it to 'allowed' or record a decision).");
    }
}

var inventory = new JsonObject
{
    ["direct"] = new JsonObject(direct),
    ["transitive"] = new JsonObject(transitive),
    ["generated"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
};

if (check)
{
    var current = JsonNode.Parse(File.ReadAllText(inventoryFile))!;
    foreach (var section in new[] { "direct", "transitive" })
    {
        if (current[section]!.ToJsonString() != inventory[section]!.ToJsonString())
        {
            failures.Add($"eng/dependency-inventory.json '{section}' is stale. Run: dotnet run eng/scripts/dependency-inventory.cs");
        }
    }
}
else
{
    File.WriteAllText(inventoryFile, inventory.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    Console.WriteLine($"Wrote {Path.GetRelativePath(root, inventoryFile)}: {direct.Count} direct, {transitive.Count} transitive packages.");
}

foreach (var failure in failures) Console.Error.WriteLine(failure);
return failures.Count == 0 ? 0 : 1;

void Collect(JsonNode? packages, SortedDictionary<string, JsonNode?> target, string framework)
{
    foreach (var package in packages?.AsArray() ?? [])
    {
        var id = package!["id"]!.GetValue<string>();
        var version = package["resolvedVersion"]!.GetValue<string>();
        var key = $"{id}@{version}";
        if (target.ContainsKey(key))
        {
            var frameworks = target[key]!["frameworks"]!.AsArray();
            if (!frameworks.Any(f => f!.GetValue<string>() == framework)) frameworks.Add(framework);
            continue;
        }
        target[key] = new JsonObject
        {
            ["license"] = ReadLicense(id, version),
            ["frameworks"] = new JsonArray(framework),
        };
    }
}

string ReadLicense(string id, string version)
{
    var nuspec = Path.Combine(packagesFolder, id.ToLowerInvariant(), version.ToLowerInvariant(), $"{id.ToLowerInvariant()}.nuspec");
    if (!File.Exists(nuspec)) return "UNKNOWN";
    var doc = XDocument.Load(nuspec);
    var license = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "license");
    if (license is not null && (string?)license.Attribute("type") == "expression") return license.Value.Trim();
    return "UNKNOWN";
}

string Run(string file, string arguments)
{
    var info = new ProcessStartInfo(file, arguments) { RedirectStandardOutput = true, RedirectStandardError = true };
    using var process = Process.Start(info)!;
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    if (process.ExitCode != 0) throw new InvalidOperationException($"{file} {arguments} failed: {process.StandardError.ReadToEnd()}");
    return output;
}

static string FindRoot()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "global.json"))) dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Run from inside the repository.");
}
