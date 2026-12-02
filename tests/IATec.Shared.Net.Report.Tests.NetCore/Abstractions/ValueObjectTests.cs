namespace IATec.Shared.Net.Report.Tests.NetCore.Abstractions;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
public sealed class ValueObjectTests
{
    [Fact]
    public void LayoutAndThemeIdentifiersEnforceRequiredAndMaxLength()
    {
        Assert.False(LayoutIdentifier.TryCreate(null, out _, out var layoutMissing));
        Assert.Equal("layout.identifier.required", layoutMissing!.Code);
        Assert.Equal("LayoutIdentifier", layoutMissing.FieldPath);
        Assert.False(LayoutIdentifier.TryCreate(new string('x', 65), out _, out var layoutLong));
        Assert.Equal("layout.identifier.length", layoutLong!.Code);
        Assert.True(LayoutIdentifier.TryCreate(new string('x', 64), out var layout, out _));
        Assert.Equal(64, layout.Value.Length);
        Assert.False(ThemeIdentifier.TryCreate("", out _, out var themeMissing));
        Assert.Equal("theme.identifier.required", themeMissing!.Code);
        Assert.False(ThemeIdentifier.TryCreate(new string('x', 65), out _, out var themeLong));
        Assert.Equal("theme.identifier.length", themeLong!.Code);
    }
    [Fact]
    public void CreateThrowsArgumentExceptionWithTheValidationMessage()
    {
        var layout = Assert.Throws<ArgumentException>(() => LayoutIdentifier.Create(string.Empty));
        Assert.Contains("required", layout.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<ArgumentException>(() => ThemeIdentifier.Create(string.Empty));
        Assert.Throws<ArgumentException>(() => LocalizationKey.Create(string.Empty));
        Assert.Throws<ArgumentException>(() => ReportIdentifier.Create(string.Empty));
        Assert.Throws<ArgumentException>(() => AssetIdentifier.Create("../etc/passwd"));
    }
    [Fact]
    public void IdentifiersConvertImplicitlyToStringAndPrintTheirValue()
    {
        string layout = LayoutIdentifier.Create("standard");
        string theme = ThemeIdentifier.Create("contrast");
        Assert.Equal("standard", layout);
        Assert.Equal("contrast", theme);
        Assert.Equal("standard", LayoutIdentifier.Create("standard").ToString());
    }
    [Fact]
    public void SpacingTokensExposeFixedScalesAndCustomValues()
    {
        Assert.Equal(0, SpacingToken.None.Value);
        Assert.Equal(2, SpacingToken.ExtraSmall.Value);
        Assert.Equal(4, SpacingToken.Small.Value);
        Assert.Equal(8, SpacingToken.Medium.Value);
        Assert.Equal(16, SpacingToken.Large.Value);
        Assert.Equal(24, SpacingToken.ExtraLarge.Value);
        Assert.Equal(SpacingScale.Custom, SpacingToken.Custom(12).Scale);
        Assert.Equal(12, SpacingToken.Custom(12).Value);
    }
    [Fact]
    public void CustomPageSizeFactoriesSetTheUnit()
    {
        Assert.Equal(SizeUnit.Point, CustomPageSize.Points(1, 2).Unit);
        Assert.Equal(SizeUnit.Centimeter, CustomPageSize.Centimeters(1, 2).Unit);
        Assert.Equal(SizeUnit.Millimeter, CustomPageSize.Millimeters(1, 2).Unit);
        Assert.Equal(SizeUnit.Inch, CustomPageSize.Inches(1, 2).Unit);
    }
    [Fact]
    public void ReportErrorExposesFieldPathStageCodeAndMetadata()
    {
        var error = ReportError.ForField(PipelineStage.Assets, "Assets.MaxAssetBytes", "asset.policy.max_size", "too big");
        Assert.Equal("Assets.MaxAssetBytes", error.FieldPath);
        Assert.Equal(PipelineStage.Assets, error.Stage);
        Assert.Equal("asset.policy.max_size", error.Code);
        Assert.Null(new ReportError(PipelineStage.Rendering, "rendering.failed", "x").FieldPath);
        Assert.Equal(PipelineStage.Validation, ReportError.Validation("f", "c", "m").Stage);
    }
}
