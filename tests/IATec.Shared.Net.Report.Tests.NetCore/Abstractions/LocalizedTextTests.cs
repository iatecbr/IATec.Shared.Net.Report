namespace IATec.Shared.Net.Report.Tests.NetCore.Abstractions;

using IATec.Shared.Net.Report.Abstractions.Models;

public sealed class LocalizedTextTests
{
    [Fact]
    public void EmptyStringShouldCreateEmptyLiteralWithoutThrowing()
    {
        var text = LocalizedText.FromString(string.Empty);

        Assert.Same(LocalizedText.Empty, text);
        Assert.True(text.Key.IsNone);
        Assert.Equal(string.Empty, text.DefaultText);
    }
}
