namespace IATec.Shared.Net.Report.Tests.NetCore.Abstractions;
using IATec.Shared.Net.Report.Abstractions.Models;
public sealed class TableOptionsTests
{
    [Fact]
    public void DefaultOptionsHaveNoStriping()
    {
        var options = new TableOptions();
        Assert.Equal(TableStripeMode.None, options.StripeMode);
        Assert.True(options.HasHeader);
        Assert.True(options.Bordered);
        Assert.Equal(TableHeaderRepeat.AllPages, options.HeaderRepeat);
    }
    [Theory]
    [InlineData(TableStripeMode.None)]
    [InlineData(TableStripeMode.PerRow)]
    [InlineData(TableStripeMode.PerRowSpanGroup)]
    public void ExplicitStripeModeIsPreserved(TableStripeMode mode)
    {
        var options = new TableOptions(StripeMode: mode);
        Assert.Equal(mode, options.StripeMode);
    }
}
