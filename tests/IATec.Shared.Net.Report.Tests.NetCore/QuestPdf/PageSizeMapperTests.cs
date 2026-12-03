namespace IATec.Shared.Net.Report.Tests.NetCore.QuestPdf;
using global::QuestPDF.Helpers;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.QuestPdf.Components;
using PageSize = IATec.Shared.Net.Report.Abstractions.Models.PageSize;
public sealed class PageSizeMapperTests
{
    [Theory]
    [InlineData(PageSize.A0)]
    [InlineData(PageSize.A3)]
    [InlineData(PageSize.A4)]
    [InlineData(PageSize.A6)]
    [InlineData(PageSize.B2)]
    [InlineData(PageSize.B6)]
    [InlineData(PageSize.Letter)]
    [InlineData(PageSize.Legal)]
    [InlineData(PageSize.Executive)]
    public void EveryPresetHasAPortraitAndLandscapeSize(PageSize size)
    {
        var portrait = PageSizeMapper.Map(size, PageOrientation.Portrait, null);
        var landscape = PageSizeMapper.Map(size, PageOrientation.Landscape, null);
        Assert.True(portrait.Height >= portrait.Width);
        Assert.Equal(portrait.Width, landscape.Height, 3);
        Assert.Equal(portrait.Height, landscape.Width, 3);
    }
    [Fact]
    public void A4MatchesTheQuestPdfPreset()
    {
        var mapped = PageSizeMapper.Map(PageSize.A4, PageOrientation.Portrait, null);
        Assert.Equal(PageSizes.A4.Width, mapped.Width, 3);
        Assert.Equal(PageSizes.A4.Height, mapped.Height, 3);
    }
    [Fact]
    public void CustomSizeUsesTheRequestedPhysicalDimensions()
    {
        var mapped = PageSizeMapper.Map(PageSize.Custom, PageOrientation.Portrait, new CustomPageSize(10, 20, SizeUnit.Centimeter));
        Assert.Equal(10 * 28.3465, mapped.Width, 1);
        Assert.Equal(20 * 28.3465, mapped.Height, 1);
    }
}
