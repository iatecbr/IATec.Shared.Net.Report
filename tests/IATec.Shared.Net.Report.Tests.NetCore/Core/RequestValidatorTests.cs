namespace IATec.Shared.Net.Report.Tests.NetCore.Core;

using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Validation;

public sealed class RequestValidatorTests
{
    [Fact]
    public void CustomPageSizeWithoutDimensionsShouldFailInsteadOfFallingBackToA4()
    {
        var request = new ReportRequest<string>(
            ReportIdentifier.Create("report"),
            "data",
            new ReportOutputBytes(),
            new ReportRenderOptions(
                LayoutIdentifier.Create("standard"),
                ThemeIdentifier.Create("standard"),
                PageSize.Custom));

        var result = RequestValidator.Validate(request);

        Assert.True(result.IsFailed);
        var error = Assert.Single(result.Errors.OfType<ReportError>());
        Assert.Equal("page_size.custom_dimensions_required", error.Code);
    }

    [Fact]
    public void CustomPageSizeWithValidPhysicalDimensionsShouldPass()
    {
        var request = new ReportRequest<string>(
            ReportIdentifier.Create("report"),
            "data",
            new ReportOutputBytes(),
            new ReportRenderOptions(
                LayoutIdentifier.Create("standard"),
                ThemeIdentifier.Create("standard"),
                PageSize.Custom,
                PageOrientation.Portrait,
                Metadata: null,
                CustomPageSize: CustomPageSize.Millimeters(150, 210)));

        var result = RequestValidator.Validate(request);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(-10, 100)]
    [InlineData(100, 0)]
    [InlineData(double.NaN, 100)]
    [InlineData(100, double.PositiveInfinity)]
    public void CustomPageSizeWithNonPositiveOrNonFiniteDimensionsShouldFail(double width, double height)
    {
        var request = new ReportRequest<string>(
            ReportIdentifier.Create("report"),
            "data",
            new ReportOutputBytes(),
            new ReportRenderOptions(
                LayoutIdentifier.Create("standard"),
                ThemeIdentifier.Create("standard"),
                PageSize.Custom,
                PageOrientation.Portrait,
                Metadata: null,
                CustomPageSize: CustomPageSize.Points(width, height)));

        var result = RequestValidator.Validate(request);

        Assert.True(result.IsFailed);
        Assert.Contains(result.Errors.OfType<ReportError>(), e => e.Code == "page_size.custom_dimensions_invalid");
    }

    [Fact]
    public void CustomPageSizeWithPercentUnitShouldFail()
    {
        var request = new ReportRequest<string>(
            ReportIdentifier.Create("report"),
            "data",
            new ReportOutputBytes(),
            new ReportRenderOptions(
                LayoutIdentifier.Create("standard"),
                ThemeIdentifier.Create("standard"),
                PageSize.Custom,
                PageOrientation.Portrait,
                Metadata: null,
                CustomPageSize: new CustomPageSize(100, 100, SizeUnit.Percent)));

        var result = RequestValidator.Validate(request);

        Assert.True(result.IsFailed);
        Assert.Contains(result.Errors.OfType<ReportError>(), e => e.Code == "page_size.custom_unit_unsupported");
    }

    [Fact]
    public void CustomPageSizeSuppliedWithStandardPresetShouldFail()
    {
        var request = new ReportRequest<string>(
            ReportIdentifier.Create("report"),
            "data",
            new ReportOutputBytes(),
            new ReportRenderOptions(
                LayoutIdentifier.Create("standard"),
                ThemeIdentifier.Create("standard"),
                PageSize.A4,
                PageOrientation.Portrait,
                Metadata: null,
                CustomPageSize: CustomPageSize.Points(500, 700)));

        var result = RequestValidator.Validate(request);

        Assert.True(result.IsFailed);
        Assert.Contains(result.Errors.OfType<ReportError>(), e => e.Code == "page_size.custom_dimensions_unexpected");
    }

    [Fact]
    public void ReadOnlyStreamOutputShouldFailValidationBeforeRendering()
    {
        using var readOnlyStream = new MemoryStream([1, 2, 3], writable: false);
        var request = new ReportRequest<string>(
            ReportIdentifier.Create("report"),
            "data",
            new ReportOutputStreamWriter(readOnlyStream));

        var result = RequestValidator.Validate(request);

        Assert.True(result.IsFailed);
        Assert.Contains(result.Errors.OfType<ReportError>(), e => e.Code == "stream.not_writable");
    }
}
