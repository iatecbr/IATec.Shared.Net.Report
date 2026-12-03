namespace IATec.Shared.Net.Report.Tests.NetCore.AspNetCore;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.AspNetCore.HttpResults;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
public sealed class ReportResultHttpMapperStatusTests
{
    [Theory]
    [InlineData(PipelineStage.Validation, "reportid.required", 400)]
    [InlineData(PipelineStage.Definition, ReportErrorCodes.DefinitionNotFound, 404)]
    [InlineData(PipelineStage.Definition, ReportErrorCodes.DefinitionDataTypeMismatch, 400)]
    [InlineData(PipelineStage.Definition, ReportErrorCodes.DefinitionFailed, 500)]
    [InlineData(PipelineStage.Definition, ReportErrorCodes.RegistryConflict, 500)]
    [InlineData(PipelineStage.Definition, ReportErrorCodes.TableNoColumns, 400)]
    [InlineData(PipelineStage.Definition, ReportErrorCodes.ImageSizeInvalid, 400)]
    [InlineData(PipelineStage.Localization, ReportErrorCodes.LocalizationKeyNotFound, 422)]
    [InlineData(PipelineStage.Assets, ReportErrorCodes.AssetNotFound, 422)]
    [InlineData(PipelineStage.Assets, ReportErrorCodes.AssetOutsideRoot, 422)]
    [InlineData(PipelineStage.Assets, ReportErrorCodes.ImageFormatNotSupportedByRenderer, 422)]
    [InlineData(PipelineStage.Assets, ReportErrorCodes.AssetReadFailed, 500)]
    [InlineData(PipelineStage.Assets, ReportErrorCodes.AssetTimeout, 504)]
    [InlineData(PipelineStage.Assets, ReportErrorCodes.AssetRemoteDownloadFailed, 502)]
    [InlineData(PipelineStage.Assets, ReportErrorCodes.AssetRemoteHttpError, 502)]
    [InlineData(PipelineStage.Rendering, ReportErrorCodes.RenderingLayoutNotFound, 400)]
    [InlineData(PipelineStage.Rendering, ReportErrorCodes.RenderingThemeNotFound, 400)]
    [InlineData(PipelineStage.Rendering, ReportErrorCodes.RenderingFailed, 500)]
    [InlineData(PipelineStage.Rendering, ReportErrorCodes.StreamWriteFailed, 500)]
    public void FailuresAreMappedToTheExpectedStatusByCode(PipelineStage stage, string code, int expected)
    {
        var result = Result.Fail<ReportContent>(new ReportError(stage, code, "failure"));
        var http = ReportResultHttpMapper.ToHttpResult(result);
        var problem = Assert.IsType<ProblemHttpResult>(http);
        Assert.Equal(expected, problem.StatusCode);
        Assert.Equal(code, problem.ProblemDetails.Extensions["code"]);
    }
    [Fact]
    public void ErrorWithoutReportErrorDefaultsToBadRequest()
    {
        var http = ReportResultHttpMapper.ToHttpResult(Result.Fail<ReportContent>("plain"));
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ProblemHttpResult>(http).StatusCode);
    }
}
