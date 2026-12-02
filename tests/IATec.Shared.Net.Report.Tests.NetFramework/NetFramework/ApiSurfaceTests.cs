namespace IATec.Shared.Net.Report.Tests.NetFramework;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.QuestPdf.Renderers;
/// <summary>The net481 assemblies must expose the same public API as net10.0 and none of the Compat internals.</summary>
public sealed class ApiSurfaceTests
{
    public static IEnumerable<object[]> PackageAssemblies =>
    [
        [typeof(ReportDocument).Assembly],
        [typeof(ReportGenerationPipeline).Assembly],
        [typeof(QuestPdfReportRenderer).Assembly],
    ];
    [Theory]
    [MemberData(nameof(PackageAssemblies))]
    public void PublicTypesLiveOnlyUnderTheIatecReportNamespace(System.Reflection.Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var leaked = assembly.GetExportedTypes()
            .Where(t => t.Namespace is null || !t.Namespace.StartsWith("IATec.Shared.Net.Report", StringComparison.Ordinal))
            .Select(t => t.FullName)
            .ToList();
        Assert.True(leaked.Count == 0, "Compat types must stay internal: " + string.Join(", ", leaked));
    }
    [Theory]
    [MemberData(nameof(PackageAssemblies))]
    public void NoPublicTypeIsNamedLikeAShimOrPolyfill(System.Reflection.Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var names = new[] { "Shims", "IsExternalInit", "RequiredMemberAttribute", "CompilerFeatureRequiredAttribute", "NotNullWhenAttribute" };
        var offenders = assembly.GetExportedTypes()
            .Where(t => names.Any(n => t.Name.EndsWith(n, StringComparison.Ordinal)))
            .Select(t => t.FullName)
            .ToList();
        Assert.Empty(offenders);
    }
    [Fact]
    public void RecordsWithInitAndRequiredMembersWorkOnNet481()
    {
        var a = new TableOptions(HasHeader: false, StripeMode: TableStripeMode.PerRow);
        var b = new TableOptions(HasHeader: false, StripeMode: TableStripeMode.PerRow);
        Assert.Equal(a, b);
        Assert.NotEqual(a, a with { Bordered = false });
        Assert.Equal(ReportRenderOptions.Standard, ReportRenderOptions.Standard with { });
        var theme = new IATec.Shared.Net.Report.QuestPdf.Themes.ReportTheme
        {
            FontFamily = "Helvetica",
            PrimaryTextColor = "#000000",
            AccentColor = "#111111",
            BorderColor = "#222222",
            FontSizes = new Dictionary<TextRole, float> { [TextRole.Body] = 10f },
        };
        Assert.Equal(36f, theme.PageMargin);
        Assert.Equal(10f, theme.FontSizeFor(TextRole.Body));
    }
    [Fact]
    public void ConstructorsRejectNullWithTheParameterName()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ReportGenerationPipeline(null!, null!, null!, null!));
        Assert.Equal("registry", ex.ParamName);
    }
}
