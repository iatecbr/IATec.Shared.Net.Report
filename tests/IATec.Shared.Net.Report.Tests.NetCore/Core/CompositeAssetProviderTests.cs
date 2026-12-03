namespace IATec.Shared.Net.Report.Tests.NetCore.Core;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Assets;
public sealed class CompositeAssetProviderTests
{
    private static readonly AssetIdentifier Id = AssetIdentifier.Create("logo.png");
    [Fact]
    public async Task FallsThroughOnNotFoundAndReturnsTheFirstSuccess()
    {
        using var first = new StubProvider(Fail(ReportErrorCodes.AssetNotFound));
        using var second = new StubProvider(Fail(ReportErrorCodes.AssetRemoteNotFound));
        using var third = new StubProvider(Ok());
        using var composite = new CompositeAssetProvider([first, second, third]);
        var result = await composite.GetAsync(Id);
        Assert.True(result.IsSuccess);
        Assert.Equal([1, 1, 1], new[] { first.Calls, second.Calls, third.Calls });
    }
    [Theory]
    [InlineData(ReportErrorCodes.AssetOutsideRoot)]
    [InlineData(ReportErrorCodes.AssetTooLarge)]
    [InlineData(ReportErrorCodes.AssetFormatNotAllowed)]
    [InlineData(ReportErrorCodes.AssetTimeout)]
    [InlineData(ReportErrorCodes.AssetRedirectNotAllowed)]
    [InlineData(ReportErrorCodes.AssetReadFailed)]
    public async Task FailsClosedOnAnyErrorThatIsNotNotFound(string code)
    {
        using var first = new StubProvider(Fail(code));
        using var second = new StubProvider(Ok());
        using var composite = new CompositeAssetProvider([first, second]);
        var result = await composite.GetAsync(Id);
        Assert.True(result.IsFailed);
        Assert.Equal(code, result.Errors.OfType<ReportError>().Single().Code);
        Assert.Equal(0, second.Calls);
    }
    [Fact]
    public async Task MultipleErrorsIncludingSecurityFailureDoNotFallThrough()
    {
        var mixedFailure = Result.Fail<AssetContent>(
        [
            new ReportError(PipelineStage.Assets, ReportErrorCodes.AssetNotFound, "not found"),
            new ReportError(PipelineStage.Assets, ReportErrorCodes.AssetOutsideRoot, "outside root"),
        ]);
        using var first = new StubProvider(mixedFailure);
        using var second = new StubProvider(Ok());
        using var composite = new CompositeAssetProvider([first, second]);

        var result = await composite.GetAsync(Id);

        Assert.True(result.IsFailed);
        Assert.Equal(0, second.Calls);
    }

    [Fact]
    public async Task ReturnsTheLastNotFoundWhenNoProviderHasTheAsset()
    {
        using var notFound = new StubProvider(Fail(ReportErrorCodes.AssetNotFound));
        using var remoteNotFound = new StubProvider(Fail(ReportErrorCodes.AssetRemoteNotFound));
        using var composite = new CompositeAssetProvider([notFound, remoteNotFound]);
        var result = await composite.GetAsync(Id);
        Assert.Equal(ReportErrorCodes.AssetRemoteNotFound, result.Errors.OfType<ReportError>().Single().Code);
    }
    [Fact]
    public async Task EmptyCompositeReportsNoProviders()
    {
        using var composite = new CompositeAssetProvider([]);
        var result = await composite.GetAsync(Id);
        Assert.Equal(ReportErrorCodes.AssetNoProviders, result.Errors.OfType<ReportError>().Single().Code);
    }
    [Fact]
    public async Task PreCancelledTokenThrows()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        using var only = new StubProvider(Ok());
        using var composite = new CompositeAssetProvider([only]);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await composite.GetAsync(Id, cts.Token));
    }
    [Fact]
    public void DisposeOwnsChildrenOnlyWhenRequested()
    {
        using var owned = new StubProvider(Ok());
        using var borrowed = new StubProvider(Ok());
        using var ownerComposite = new CompositeAssetProvider([owned], disposeProviders: true);
        using var borrowerComposite = new CompositeAssetProvider([borrowed], disposeProviders: false);
        ownerComposite.Dispose();
        borrowerComposite.Dispose();
        Assert.True(owned.Disposed);
        Assert.False(borrowed.Disposed);
    }
    [Fact]
    public void DisposeIsIdempotent()
    {
        using var child = new StubProvider(Ok());
        using var composite = new CompositeAssetProvider([child], disposeProviders: true);
        composite.Dispose();
        composite.Dispose();
        Assert.Equal(1, child.DisposeCalls);
    }
    private static Result<AssetContent> Ok() =>
        Result.Ok(new AssetContent(Id, AssetFormat.Png, "image/png", new byte[] { 1 }));
    private static Result<AssetContent> Fail(string code) =>
        Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, code, "failure"));
    private sealed class StubProvider(Result<AssetContent> result) : IAssetProvider, IDisposable
    {
        public int Calls { get; private set; }
        public int DisposeCalls { get; private set; }
        public bool Disposed => DisposeCalls > 0;
        public ValueTask<Result<AssetContent>> GetAsync(AssetIdentifier identifier, CancellationToken cancellationToken = default)
        {
            Calls++;
            return new ValueTask<Result<AssetContent>>(result);
        }
        public void Dispose() => DisposeCalls++;
    }
}
