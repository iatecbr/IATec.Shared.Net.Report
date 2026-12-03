namespace IATec.Shared.Net.Report.Tests.NetCore.Core;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Rendering;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.Core.Localization;
using IATec.Shared.Net.Report.Core.Registry;
using Microsoft.Extensions.Logging;
public sealed class LoggingTests
{
    private const string Secret = "SECRET-CONNECTION-STRING";
    [Fact]
    public async Task DefinitionExceptionIsLoggedWithTheExceptionButReturnedSanitized()
    {
        var logger = new CapturingLogger<ReportGenerationPipeline>();
        var result = await CreatePipeline(new ThrowingDefinition(), logger)
            .GenerateAsync(new ReportRequest<string>(ReportIdentifier.Create("boom"), "x", new ReportOutputBytes()));
        var error = Assert.Single(result.Errors.OfType<ReportError>());
        Assert.Equal(ReportErrorCodes.DefinitionFailed, error.Code);
        Assert.DoesNotContain(Secret, error.Message, StringComparison.Ordinal);
        var logged = Assert.Single(logger.Entries, e => e.EventId == 1001);
        Assert.Equal(LogLevel.Error, logged.Level);
        Assert.Contains(Secret, logged.Exception!.Message, StringComparison.Ordinal);
        Assert.Contains("boom", logged.Message, StringComparison.Ordinal);
    }
    [Fact]
    public async Task EveryFailedGenerationLogsTheStageAndCode()
    {
        var logger = new CapturingLogger<ReportGenerationPipeline>();
        var result = await CreatePipeline(new ThrowingDefinition(), logger)
            .GenerateAsync(new ReportRequest<string>(ReportIdentifier.Create("missing"), "x", new ReportOutputBytes()));
        Assert.True(result.IsFailed);
        var logged = Assert.Single(logger.Entries, e => e.EventId == 1002);
        Assert.Equal(LogLevel.Warning, logged.Level);
        Assert.Contains(ReportErrorCodes.DefinitionNotFound, logged.Message, StringComparison.Ordinal);
        Assert.Contains("Definition", logged.Message, StringComparison.Ordinal);
    }
    [Fact]
    public async Task SuccessfulGenerationLogsNothing()
    {
        var logger = new CapturingLogger<ReportGenerationPipeline>();
        var result = await CreatePipeline(new EmptyDefinition(), logger)
            .GenerateAsync(new ReportRequest<string>(ReportIdentifier.Create("boom"), "x", new ReportOutputBytes()));
        Assert.True(result.IsSuccess);
        Assert.Empty(logger.Entries);
    }
    private static ReportGenerationPipeline CreatePipeline(IReportDefinition<string> definition, ILogger<ReportGenerationPipeline> logger)
    {
        var registry = new ReportRegistry();
        registry.Register(ReportIdentifier.Create("boom"), definition);
        return new ReportGenerationPipeline(
            registry,
            new DictionaryLocalizationService(
                [System.Globalization.CultureInfo.InvariantCulture],
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.CultureInfo.InvariantCulture,
                new Dictionary<string, IReadOnlyDictionary<LocalizationKey, string>>()),
            new NoAssets(),
            new NoRender(),
            logger: logger);
    }
    private sealed class ThrowingDefinition : IReportDefinition<string>
    {
        public Type DataType => typeof(string);
        public ReportDocument Create(object data) => Create((string)data);
        public ReportDocument Create(string data) => throw new InvalidOperationException(Secret);
    }
    private sealed class EmptyDefinition : IReportDefinition<string>
    {
        public Type DataType => typeof(string);
        public ReportDocument Create(object data) => Create((string)data);
        public ReportDocument Create(string data) => new(new DocumentMetadata("Empty"), []);
    }
    private sealed class NoAssets : IAssetProvider
    {
        public ValueTask<Result<AssetContent>> GetAsync(AssetIdentifier identifier, CancellationToken cancellationToken = default) =>
            new(Result.Fail<AssetContent>("no assets"));
    }
    private sealed class NoRender : IReportRenderer
    {
        public ValueTask<Result<RenderReceipt>> RenderAsync(ResolvedReportDocument document, Stream destination, CancellationToken cancellationToken = default) =>
            new(Result.Ok(new RenderReceipt(0)));
    }
}
