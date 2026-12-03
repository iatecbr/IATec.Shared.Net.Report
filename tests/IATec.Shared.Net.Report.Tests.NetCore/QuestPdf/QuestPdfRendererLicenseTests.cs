namespace IATec.Shared.Net.Report.Tests.NetCore.QuestPdf;
using IATec.Shared.Net.Report.QuestPdf.Configuration;
using IATec.Shared.Net.Report.QuestPdf.Renderers;
public sealed class QuestPdfRendererLicenseTests
{
    [Fact]
    public void RendererCannotBeCreatedWithoutAnExplicitLicense()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => new QuestPdfReportRenderer(new QuestPdfRendererOptions()));
        Assert.Contains(QuestPdfLicenseValidator.LicenseMissingCode, ex.Message, StringComparison.Ordinal);
    }
    [Fact]
    public void RendererRejectsNullOptions() =>
        Assert.Throws<ArgumentNullException>(() => new QuestPdfReportRenderer((QuestPdfRendererOptions)null!));
    [Fact]
    public void RendererConfiguresTheLicenseWhenCreated()
    {
        _ = new QuestPdfReportRenderer(new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community });
        Assert.Equal(QuestPdfLicenseKind.Community, QuestPdfLicenseValidator.ConfiguredLicense);
    }
}
