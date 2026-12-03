namespace IATec.Shared.Net.Report.Tests.NetCore.Architecture;

using System.Reflection;
using System.Xml.Linq;
using FsCheck;
using FsCheck.Xunit;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.AspNetCore.DependencyInjection;
using IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.QuestPdf.Renderers;

public sealed class PublicApiPurityTests
{
    private static readonly HashSet<string> MultiTargetedPackages = new(StringComparer.Ordinal)
    {
        "IATec.Shared.Net.Report.Abstractions",
        "IATec.Shared.Net.Report.Core",
        "IATec.Shared.Net.Report.QuestPdf",
    };
    private static readonly string SolutionRoot = FindSolutionRoot();

    private static readonly Dictionary<string, HashSet<string>> AllowedProjectEdges = new(StringComparer.Ordinal)
    {
        ["IATec.Shared.Net.Report.Abstractions"] = new(StringComparer.Ordinal),
        ["IATec.Shared.Net.Report.Core"] = new(["IATec.Shared.Net.Report.Abstractions"], StringComparer.Ordinal),
        ["IATec.Shared.Net.Report.QuestPdf"] = new(["IATec.Shared.Net.Report.Abstractions", "IATec.Shared.Net.Report.Core"], StringComparer.Ordinal),
        ["IATec.Shared.Net.Report.AspNetCore"] = new(["IATec.Shared.Net.Report.Abstractions", "IATec.Shared.Net.Report.Core"], StringComparer.Ordinal),
        ["IATec.Shared.Net.Report.Tests.NetCore"] = new(["IATec.Shared.Net.Report.Abstractions", "IATec.Shared.Net.Report.Core", "IATec.Shared.Net.Report.QuestPdf", "IATec.Shared.Net.Report.AspNetCore", "IATec.Shared.Net.Report.Samples"], StringComparer.Ordinal),
        ["IATec.Shared.Net.Report.Samples"] = new(["IATec.Shared.Net.Report.Abstractions", "IATec.Shared.Net.Report.Core", "IATec.Shared.Net.Report.QuestPdf", "IATec.Shared.Net.Report.AspNetCore"], StringComparer.Ordinal),
    };

    // Feature: iatec-report-library, Property 1: Grafo de projetos permitido
    [Property(MaxTest = 150)]
    public Property ProjectGraphValidatorAcceptsOnlyAllowlistEdges()
    {
        var projects = AllowedProjectEdges.Keys.ToArray();
        var edgeGen = from fromProj in Gen.Elements(projects)
                      from toProj in Gen.Elements(projects)
                      where fromProj != toProj
                      select (From: fromProj, To: toProj);

        var graphGen = Gen.ListOf(edgeGen).Select(edges => edges.Distinct().ToList());

        return Prop.ForAll(Arb.From(graphGen), edges =>
        {
            var expectedValid = edges.All(e => AllowedProjectEdges[e.From].Contains(e.To));
            var actualValid = ValidateGraph(edges);
            return expectedValid == actualValid;
        });
    }

    // Feature: iatec-report-library, Property 2: Pureza recursiva da API pública
    [Theory]
    [InlineData(typeof(IReportGenerator), "Abstractions")]
    [InlineData(typeof(ReportGenerationPipeline), "Core")]
    [InlineData(typeof(ReportStartupValidator), "AspNetCore")]
    [InlineData(typeof(QuestPdfReportRenderer), "QuestPdf")]
    public void PublicApiShouldNeverExposeQuestPdfTypesRecursively(Type anchorType, string packageLabel)
    {
        ArgumentNullException.ThrowIfNull(anchorType);
        var assembly = anchorType.Assembly;
        var visited = new HashSet<Type>();
        var violations = new List<string>();

        foreach (var publicType in assembly.GetExportedTypes())
        {
            InspectTypeRecursively(publicType, $"{packageLabel}:{publicType.FullName}", visited, violations);
        }

        Assert.Empty(violations);
    }

    // Feature: iatec-report-library, Property 2: Pureza recursiva da API pública
    [Theory]
    [InlineData(typeof(IReportGenerator), new[] { "System", "FluentResults", "IATec.Shared.Net.Report.Abstractions" })]
    [InlineData(typeof(ReportGenerationPipeline), new[] { "System", "FluentResults", "IATec.Shared.Net.Report.Abstractions", "IATec.Shared.Net.Report.Core" })]
    [InlineData(typeof(ReportStartupValidator), new[] { "System", "FluentResults", "Microsoft.AspNetCore", "Microsoft.Extensions", "IATec.Shared.Net.Report.Abstractions", "IATec.Shared.Net.Report.Core", "IATec.Shared.Net.Report.AspNetCore" })]
    public void PublicApiReachableTypesShouldBelongToPackageAllowlist(Type anchorType, string[] allowedPrefixes)
    {
        ArgumentNullException.ThrowIfNull(anchorType);
        var assembly = anchorType.Assembly;
        var visited = new HashSet<Type>();
        var violations = new List<string>();

        foreach (var publicType in assembly.GetExportedTypes())
        {
            InspectTypeAllowlist(publicType, allowedPrefixes, visited, violations);
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void AllProjectsShouldHaveTheExpectedTargetFrameworksAndAspNetCoreUsesSingleFrameworkReference()
    {
        var projectFiles = Directory.GetFiles(SolutionRoot, "*.csproj", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(8, projectFiles.Count);

        foreach (var file in projectFiles)
        {
            var doc = XDocument.Load(file);
            var projectName = Path.GetFileNameWithoutExtension(file);
            var tfms = doc.Descendants("TargetFramework").Select(e => e.Value.Trim()).ToList();
            var multiTfms = doc.Descendants("TargetFrameworks").Select(e => e.Value.Trim()).ToList();
            if (MultiTargetedPackages.Contains(projectName))
            {
                // Abstractions, Core and QuestPdf also target .NET Framework (see src/Compat/README.md).
                Assert.Empty(tfms);
                Assert.Equal(["net10.0;net481"], multiTfms);
            }
            else if (string.Equals(projectName, "IATec.Shared.Net.Report.Tests.NetFramework", StringComparison.Ordinal)
                || string.Equals(projectName, "IATec.Shared.Net.Report.PackageSmoke", StringComparison.Ordinal))
            {
                // Run against the net481 assemblies (Windows only): shared tests and the package consumption smoke test.
                Assert.Empty(multiTfms);
                Assert.Equal(["net481"], tfms);
            }
            else
            {
                Assert.Empty(multiTfms);
                Assert.Equal(["net10.0"], tfms);
            }
            if (string.Equals(projectName, "IATec.Shared.Net.Report.AspNetCore", StringComparison.Ordinal))
            {
                var frameworkRefs = doc.Descendants("FrameworkReference")
                    .Select(e => e.Attribute("Include")?.Value)
                    .ToList();

                Assert.Single(frameworkRefs);
                Assert.Equal("Microsoft.AspNetCore.App", frameworkRefs[0]);

                var aspNetPackageRefs = doc.Descendants("PackageReference")
                    .Select(e => e.Attribute("Include")?.Value ?? string.Empty)
                    .Where(n => n.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                Assert.Empty(aspNetPackageRefs);
            }
        }
    }

    // Feature: iatec-report-library, Property 25: Cobertura da XML Documentation
    [Theory]
    [InlineData(typeof(IReportGenerator))]
    [InlineData(typeof(ReportGenerationPipeline))]
    [InlineData(typeof(QuestPdfReportRenderer))]
    [InlineData(typeof(ReportStartupValidator))]
    public void PublishablePackagesShouldHaveXmlSummaryForEveryPublicType(Type anchorType)
    {
        ArgumentNullException.ThrowIfNull(anchorType);
        var assembly = anchorType.Assembly;
        var xmlPath = Path.ChangeExtension(assembly.Location, ".xml");

        Assert.True(File.Exists(xmlPath), $"Expected XML documentation file at '{xmlPath}'.");

        var xml = XDocument.Load(xmlPath);
        var documentedTypes = xml.Descendants("member")
            .Where(m => m.Attribute("name")?.Value.StartsWith("T:", StringComparison.Ordinal) == true
                        && !string.IsNullOrWhiteSpace(m.Element("summary")?.Value))
            .Select(m => m.Attribute("name")!.Value[2..])
            .ToHashSet(StringComparer.Ordinal);

        var missing = new List<string>();
        foreach (var type in assembly.GetExportedTypes())
        {
            var xmlName = (type.FullName ?? type.Name).Replace('+', '.');
            if (!documentedTypes.Contains(xmlName))
            {
                missing.Add(xmlName);
            }
        }

        Assert.Empty(missing);
    }

    private static bool ValidateGraph(IEnumerable<(string From, string To)> edges) =>
        edges.All(edge => AllowedProjectEdges.TryGetValue(edge.From, out var allowed) && allowed.Contains(edge.To));

    private static void InspectTypeRecursively(Type? type, string path, HashSet<Type> visited, List<string> violations)
    {
        if (type is null)
        {
            return;
        }

        if (IsQuestPdfType(type))
        {
            violations.Add($"{path} exposes QuestPDF type '{type.FullName}'.");
            return;
        }

        if (type.IsByRef || type.IsArray || type.IsPointer)
        {
            InspectTypeRecursively(type.GetElementType(), path, visited, violations);
            return;
        }

        if (type.IsGenericType)
        {
            foreach (var arg in type.GetGenericArguments())
            {
                InspectTypeRecursively(arg, $"{path}<{arg.Name}>", visited, violations);
            }
        }

        if (type.IsGenericParameter)
        {
            foreach (var constraint in type.GetGenericParameterConstraints())
            {
                InspectTypeRecursively(constraint, $"{path}:constraint", visited, violations);
            }

            return;
        }

        if (!visited.Add(type))
        {
            return;
        }

        // Only traverse members of IATec.Shared.Net.Report.* types to keep reflection focused and fast.
        if (type.Namespace?.StartsWith("IATec.Shared.Net.Report", StringComparison.Ordinal) != true)
        {
            return;
        }

        InspectTypeRecursively(type.BaseType, $"{path}:base", visited, violations);

        foreach (var iface in type.GetInterfaces())
        {
            InspectTypeRecursively(iface, $"{path}:iface", visited, violations);
        }

        foreach (var attr in type.CustomAttributes)
        {
            InspectTypeRecursively(attr.AttributeType, $"{path}:attr", visited, violations);
        }

        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        foreach (var field in type.GetFields(flags))
        {
            InspectTypeRecursively(field.FieldType, $"{path}.{field.Name}", visited, violations);
        }

        foreach (var prop in type.GetProperties(flags))
        {
            InspectTypeRecursively(prop.PropertyType, $"{path}.{prop.Name}", visited, violations);
        }

        foreach (var evt in type.GetEvents(flags))
        {
            InspectTypeRecursively(evt.EventHandlerType, $"{path}.{evt.Name}", visited, violations);
        }

        foreach (var ctor in type.GetConstructors(flags))
        {
            foreach (var p in ctor.GetParameters())
            {
                InspectTypeRecursively(p.ParameterType, $"{path}..ctor({p.Name})", visited, violations);
            }
        }

        foreach (var method in type.GetMethods(flags))
        {
            InspectTypeRecursively(method.ReturnType, $"{path}.{method.Name}:return", visited, violations);
            foreach (var arg in method.GetGenericArguments())
            {
                InspectTypeRecursively(arg, $"{path}.{method.Name}<{arg.Name}>", visited, violations);
            }

            foreach (var p in method.GetParameters())
            {
                InspectTypeRecursively(p.ParameterType, $"{path}.{method.Name}({p.Name})", visited, violations);
            }
        }
    }

    private static void InspectTypeAllowlist(Type? type, string[] allowedPrefixes, HashSet<Type> visited, List<string> violations)
    {
        if (type is null || type.IsGenericParameter)
        {
            return;
        }

        if (type.IsByRef || type.IsArray || type.IsPointer)
        {
            InspectTypeAllowlist(type.GetElementType(), allowedPrefixes, visited, violations);
            return;
        }

        if (type.IsGenericType)
        {
            foreach (var arg in type.GetGenericArguments())
            {
                InspectTypeAllowlist(arg, allowedPrefixes, visited, violations);
            }
        }

        if (!visited.Add(type))
        {
            return;
        }

        var ns = type.Namespace ?? string.Empty;
        if (!string.IsNullOrEmpty(ns) && !allowedPrefixes.Any(prefix =>
                ns.Equals(prefix, StringComparison.Ordinal)
                || ns.StartsWith(prefix + ".", StringComparison.Ordinal)))
        {
            violations.Add($"Type '{type.FullName}' (namespace '{ns}') is outside package allowlist.");
        }

        if (!ns.StartsWith("IATec.Shared.Net.Report", StringComparison.Ordinal))
        {
            return;
        }

        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        InspectTypeAllowlist(type.BaseType, allowedPrefixes, visited, violations);
        foreach (var iface in type.GetInterfaces())
        {
            InspectTypeAllowlist(iface, allowedPrefixes, visited, violations);
        }

        foreach (var prop in type.GetProperties(flags))
        {
            InspectTypeAllowlist(prop.PropertyType, allowedPrefixes, visited, violations);
        }

        foreach (var method in type.GetMethods(flags))
        {
            InspectTypeAllowlist(method.ReturnType, allowedPrefixes, visited, violations);
            foreach (var p in method.GetParameters())
            {
                InspectTypeAllowlist(p.ParameterType, allowedPrefixes, visited, violations);
            }
        }
    }

    private static bool IsQuestPdfType(Type type)
    {
        var assemblyName = type.Assembly.GetName().Name ?? string.Empty;
        var ns = type.Namespace ?? string.Empty;
        return assemblyName.Equals("QuestPDF", StringComparison.OrdinalIgnoreCase)
            || ns.StartsWith("QuestPDF", StringComparison.OrdinalIgnoreCase);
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
