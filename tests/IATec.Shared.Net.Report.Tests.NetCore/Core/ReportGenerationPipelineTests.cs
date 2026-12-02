namespace IATec.Shared.Net.Report.Tests.NetCore.Core;
using IATec.Shared.Net.Report.Abstractions.Rendering;

using System.Collections.Immutable;
using System.Globalization;
using FluentResults;
using FsCheck;
using FsCheck.Xunit;
using Result = FluentResults.Result;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.Core.Registry;

public sealed class ReportGenerationPipelineTests
{
    private static readonly byte[] FakePdf = "%PDF-1.7\n%IATec\n%%EOF\n"u8.ToArray();
    private static readonly byte[] MinimalPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];

    // Feature: iatec-report-library, Property 3: Renderer substituível
    [Fact]
    public async Task PipelineShouldWorkWithDeterministicAlternativeRendererWithoutQuestPdf()
    {
        var registry = new ReportRegistry();
        var reportId = ReportIdentifier.Create("custom-renderer-report");
        registry.Register(reportId, new SimpleDefinition());

        var expectedPayload = "%PDF-1.7\nALTERNATIVE-RENDERER\n%%EOF"u8.ToArray();
        var renderer = new SpyRenderer((_, dest) =>
        {
            dest.Write(expectedPayload);
            return Result.Ok(new RenderReceipt(expectedPayload.Length));
        });

        var pipeline = new ReportGenerationPipeline(
            registry,
            new SpyLocalization((_, _) => Result.Ok(ImmutableDictionary<LocalizationKey, string>.Empty)),
            new SpyAssetProvider(_ => Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, "unused", "unused"))),
            renderer);

        var result = await pipeline.GenerateAsync(new ReportRequest<string>(reportId, "hello", new ReportOutputBytes()));

        Assert.True(result.IsSuccess);
        var bytes = Assert.IsType<ReportContentBytes>(result.Value);
        Assert.Equal("application/pdf", bytes.MediaType);
        Assert.False(string.IsNullOrWhiteSpace(bytes.FileName));
        Assert.Equal(expectedPayload, bytes.Value.ToArray());
    }

    // Feature: iatec-report-library, Property 4: Ordem e curto-circuito do pipeline
    [Property(MaxTest = 100)]
    public Property PipelineExecutesStagesInStrictOrderAndShortCircuitsOnFirstFailure()
    {
        var stageGen = Gen.Elements(
            PipelineStage.Validation,
            PipelineStage.Definition,
            PipelineStage.Localization,
            PipelineStage.Assets,
            PipelineStage.Rendering);

        return Prop.ForAll(Arb.From(stageGen), failStage =>
        {
            var trace = new List<PipelineStage>();
            var reportId = ReportIdentifier.Create("ordered-report");
            var registry = new SpyRegistry(
                failStage == PipelineStage.Definition,
                trace,
                new DefinitionWithKeyAndAsset());

            var localization = new SpyLocalization((keys, _) =>
            {
                trace.Add(PipelineStage.Localization);
                if (failStage == PipelineStage.Localization)
                {
                    return Result.Fail<ImmutableDictionary<LocalizationKey, string>>(
                        new ReportError(PipelineStage.Localization, "loc.fail", "loc fail"));
                }

                var map = keys.ToImmutableDictionary(k => k, k => $"val:{k.Value}");
                return Result.Ok(map);
            });

            var assets = new SpyAssetProvider(id =>
            {
                trace.Add(PipelineStage.Assets);
                if (failStage == PipelineStage.Assets)
                {
                    return Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, "asset.fail", "asset fail"));
                }

                return Result.Ok(new AssetContent(id, AssetFormat.Png, "image/png", MinimalPng));
            });

            var renderer = new SpyRenderer((_, dest) =>
            {
                trace.Add(PipelineStage.Rendering);
                if (failStage == PipelineStage.Rendering)
                {
                    return Result.Fail<RenderReceipt>(new ReportError(PipelineStage.Rendering, "render.fail", "render fail"));
                }

                dest.Write(FakePdf);
                return Result.Ok(new RenderReceipt(FakePdf.Length));
            });

            var pipeline = new ReportGenerationPipeline(registry, localization, assets, renderer);

            var options = failStage == PipelineStage.Validation
                ? new ReportRenderOptions(default, default)
                : new ReportRenderOptions(LayoutIdentifier.Create("standard"), ThemeIdentifier.Create("standard"));

            var request = new ReportRequest<string>(reportId, "data", new ReportOutputBytes(), options);
            var result = pipeline.GenerateAsync(request).AsTask().GetAwaiter().GetResult();

            if (!result.IsFailed)
            {
                return false;
            }

            var expectedTrace = failStage switch
            {
                PipelineStage.Validation => Array.Empty<PipelineStage>(),
                PipelineStage.Definition => [PipelineStage.Definition],
                PipelineStage.Localization => [PipelineStage.Definition, PipelineStage.Localization],
                PipelineStage.Assets => [PipelineStage.Definition, PipelineStage.Localization, PipelineStage.Assets],
                PipelineStage.Rendering => [PipelineStage.Definition, PipelineStage.Localization, PipelineStage.Assets, PipelineStage.Rendering],
                _ => [],
            };

            return trace.SequenceEqual(expectedTrace)
                && result.Errors.OfType<ReportError>().First().Stage == failStage;
        });
    }

    // Feature: iatec-report-library, Property 6: Validação completa, estável e sem efeitos
    [Property(MaxTest = 100)]
    public Property InvalidRequestsProduceDeterministicOrderedErrorsAndZeroDownstreamCalls()
    {
        var gen = from badLayout in Arb.Generate<bool>()
                  from badTheme in Arb.Generate<bool>()
                  from badCustomPage in Arb.Generate<bool>()
                  where badLayout || badTheme || badCustomPage
                  select (badLayout, badTheme, badCustomPage);

        return Prop.ForAll(Arb.From(gen), flags =>
        {
            var downstreamCalls = 0;
            var registry = new SpyRegistry(false, [], new SimpleDefinition(), () => downstreamCalls++);
            var pipeline = new ReportGenerationPipeline(
                registry,
                new SpyLocalization((_, _) => { downstreamCalls++; return Result.Ok(ImmutableDictionary<LocalizationKey, string>.Empty); }),
                new SpyAssetProvider(_ => { downstreamCalls++; return Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, "x", "x")); }),
                new SpyRenderer((_, _) => { downstreamCalls++; return Result.Ok(new RenderReceipt(0)); }));

            var options = new ReportRenderOptions(
                flags.badLayout ? default : LayoutIdentifier.Create("standard"),
                flags.badTheme ? default : ThemeIdentifier.Create("standard"),
                flags.badCustomPage ? PageSize.Custom : PageSize.A4);

            var request = new ReportRequest<string>(ReportIdentifier.Create("valid-id"), "data", new ReportOutputBytes(), options);

            var r1 = pipeline.GenerateAsync(request).AsTask().GetAwaiter().GetResult();
            var r2 = pipeline.GenerateAsync(request).AsTask().GetAwaiter().GetResult();

            var codes1 = r1.Errors.OfType<ReportError>().Select(e => e.Code).ToList();
            var codes2 = r2.Errors.OfType<ReportError>().Select(e => e.Code).ToList();

            return r1.IsFailed
                && r2.IsFailed
                && downstreamCalls == 0
                && codes1.Count > 0
                && codes1.SequenceEqual(codes2);
        });
    }

    // Feature: iatec-report-library, Property 5 & Property 7: Cardinalidade e invariantes de sucesso
    [Property(MaxTest = 100)]
    public Property SuccessfulGenerationSatisfiesInvariantsForBytesAndStream()
    {
        var gen = from useBytes in Arb.Generate<bool>()
                  from idSuffix in Gen.Choose(1, 999)
                  select (useBytes, idSuffix);

        return Prop.ForAll(Arb.From(gen), c =>
        {
            var reportId = ReportIdentifier.Create($"report-{c.idSuffix}");
            var registry = new ReportRegistry();
            registry.Register(reportId, new SimpleDefinition());

            var pipeline = new ReportGenerationPipeline(
                registry,
                new SpyLocalization((_, _) => Result.Ok(ImmutableDictionary<LocalizationKey, string>.Empty)),
                new SpyAssetProvider(_ => Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, "unused", "unused"))),
                new SpyRenderer((_, dest) =>
                {
                    dest.Write(FakePdf);
                    return Result.Ok(new RenderReceipt(FakePdf.Length));
                }));

            using var ms = new MemoryStream();
            ReportOutputTarget target = c.useBytes ? new ReportOutputBytes() : new ReportOutputStreamWriter(ms);
            var result = pipeline.GenerateAsync(new ReportRequest<string>(reportId, "ok", target)).AsTask().GetAwaiter().GetResult();

            if (!result.IsSuccess)
            {
                return false;
            }

            var content = result.Value;
            var baseOk = content.MediaType == "application/pdf" && !string.IsNullOrWhiteSpace(content.FileName);
            return c.useBytes
                ? baseOk && content is ReportContentBytes b && b.Value.ToArray().SequenceEqual(FakePdf)
                : baseOk && content is ReportContentStreamWriter s && s.BytesWritten == FakePdf.Length && ms.ToArray().SequenceEqual(FakePdf);
        });
    }

    // Feature: iatec-report-library, Property 12: Posição e prefixo de stream
    [Property(MaxTest = 100)]
    public Property StreamOutputPreservesExistingPrefixBytesAndWritesAtCurrentPosition()
    {
        var prefixGen = Gen.ArrayOf(Arb.Generate<byte>()).Select(a => a.Take(64).ToArray());

        return Prop.ForAll(Arb.From(prefixGen), prefix =>
        {
            var reportId = ReportIdentifier.Create("prefix-test");
            var registry = new ReportRegistry();
            registry.Register(reportId, new SimpleDefinition());

            var pipeline = new ReportGenerationPipeline(
                registry,
                new SpyLocalization((_, _) => Result.Ok(ImmutableDictionary<LocalizationKey, string>.Empty)),
                new SpyAssetProvider(_ => Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, "unused", "unused"))),
                new SpyRenderer((_, dest) =>
                {
                    dest.Write(FakePdf);
                    return Result.Ok(new RenderReceipt(FakePdf.Length));
                }));

            using var stream = new MemoryStream();
            stream.Write(prefix);

            var result = pipeline.GenerateAsync(
                new ReportRequest<string>(reportId, "ok", new ReportOutputStreamWriter(stream))).AsTask().GetAwaiter().GetResult();

            var actual = stream.ToArray();
            return result.IsSuccess
                && actual.Length == prefix.Length + FakePdf.Length
                && actual.AsSpan(0, prefix.Length).SequenceEqual(prefix)
                && actual.AsSpan(prefix.Length).SequenceEqual(FakePdf);
        });
    }

    // Feature: iatec-report-library, Property 13: Ownership do stream
    [Property(MaxTest = 100)]
    public Property PipelineNeverSeeksDisposesOrClosesCallerStreamOnSuccessOrFailure()
    {
        return Prop.ForAll(Arb.From<bool>(), shouldFailRender =>
        {
            var reportId = ReportIdentifier.Create("ownership-test");
            var registry = new ReportRegistry();
            registry.Register(reportId, new SimpleDefinition());

            var pipeline = new ReportGenerationPipeline(
                registry,
                new SpyLocalization((_, _) => Result.Ok(ImmutableDictionary<LocalizationKey, string>.Empty)),
                new SpyAssetProvider(_ => Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, "unused", "unused"))),
                new SpyRenderer((_, dest) =>
                {
                    if (shouldFailRender)
                    {
                        return Result.Fail<RenderReceipt>(new ReportError(PipelineStage.Rendering, "rendering.failed", "fail"));
                    }

                    dest.Write(FakePdf);
                    return Result.Ok(new RenderReceipt(FakePdf.Length));
                }));

            using var spyStream = new OwnershipSpyStream();
            _ = pipeline.GenerateAsync(
                new ReportRequest<string>(reportId, "ok", new ReportOutputStreamWriter(spyStream))).AsTask().GetAwaiter().GetResult();

            return !spyStream.WasDisposed
                && !spyStream.WasClosed
                && !spyStream.WasSeeked
                && !spyStream.WasFlushed
                && spyStream.CanWrite;
        });
    }

    [Fact]
    public async Task PipelineShouldAutoDiscoverLocalizationKeysAndAssetIdentifiersFromBody()
    {
        var reportId = ReportIdentifier.Create("autodiscover");
        var registry = new ReportRegistry();
        registry.Register(reportId, new AutoDiscoverDefinition());

        ImmutableHashSet<LocalizationKey>? observedKeys = null;
        var observedAssets = new List<AssetIdentifier>();
        ResolvedReportDocument? renderedDoc = null;

        var pipeline = new ReportGenerationPipeline(
            registry,
            new SpyLocalization((keys, _) =>
            {
                observedKeys = keys;
                return Result.Ok(keys.ToImmutableDictionary(k => k, k => $"LOC:{k.Value}"));
            }),
            new SpyAssetProvider(id =>
            {
                observedAssets.Add(id);
                return Result.Ok(new AssetContent(id, AssetFormat.Png, "image/png", MinimalPng));
            }),
            new SpyRenderer((doc, dest) =>
            {
                renderedDoc = doc;
                dest.Write(FakePdf);
                return Result.Ok(new RenderReceipt(FakePdf.Length));
            }));

        var result = await pipeline.GenerateAsync(new ReportRequest<string>(reportId, "x", new ReportOutputBytes()));

        Assert.True(result.IsSuccess);
        Assert.NotNull(observedKeys);
        Assert.Contains(LocalizationKey.Create("body.title"), observedKeys);
        Assert.Single(observedAssets);
        Assert.Equal("auto/logo.png", observedAssets[0].Value);
        Assert.NotNull(renderedDoc);
        var stack = Assert.IsType<ResolvedStackBlock>(renderedDoc.Body[0]);
        var text = Assert.IsType<ResolvedTextBlock>(stack.Children[0]);
        Assert.Equal("LOC:body.title", text.Text);
    }

    [Fact]
    public async Task PipelineShouldPropagateCancellationWithoutProducingSuccess()
    {
        var reportId = ReportIdentifier.Create("cancel-test");
        var registry = new ReportRegistry();
        registry.Register(reportId, new SimpleDefinition());

        var pipeline = new ReportGenerationPipeline(
            registry,
            new SpyLocalization((_, _) => Result.Ok(ImmutableDictionary<LocalizationKey, string>.Empty)),
            new SpyAssetProvider(_ => Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, "unused", "unused"))),
            new SpyRenderer((_, dest) => { dest.Write(FakePdf); return Result.Ok(new RenderReceipt(FakePdf.Length)); }));

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await pipeline.GenerateAsync(new ReportRequest<string>(reportId, "data", new ReportOutputBytes()), cts.Token));
    }

    private sealed class SimpleDefinition : IReportDefinition<string>
    {
        public Type DataType => typeof(string);
        public ReportDocument Create(object data) => Create((string)data);
        public ReportDocument Create(string data) => new(
            new DocumentMetadata("Simple"),
            [new TextBlock(LocalizedText.FromString(data), TextRole.Body)]);
    }

    private sealed class DefinitionWithKeyAndAsset : IReportDefinition<string>
    {
        public Type DataType => typeof(string);
        public ReportDocument Create(object data) => Create((string)data);
        public ReportDocument Create(string data) => new(
            new DocumentMetadata("Full"),
            [
                new TextBlock(LocalizedText.FromKey(LocalizationKey.Create("k1")), TextRole.Title),
                new ImageBlock(AssetIdentifier.Create("logo.png"), ImageFit.Contain, OptionalSize.Points(40, 40)),
            ]);
    }

    private sealed class AutoDiscoverDefinition : IReportDefinition<string>
    {
        public Type DataType => typeof(string);
        public ReportDocument Create(object data) => Create((string)data);
        public ReportDocument Create(string data) => new(
            new DocumentMetadata("Auto"),
            [
                new StackBlock(
                    [
                        new TextBlock(LocalizedText.FromKey(LocalizationKey.Create("body.title")), TextRole.Title),
                        new ImageBlock(AssetIdentifier.Create("auto/logo.png"), ImageFit.Contain, OptionalSize.Points(40, 40)),
                    ],
                    SpacingToken.Small),
            ]);
    }

    [Fact]
    public async Task InvalidTableIsRejectedBeforeLocalizationAndAssets()
    {
        var calls = new List<string>();
        var result = await RunAsync(
            [new TableBlock([], [], new TableOptions()), new ImageBlock(AssetIdentifier.Create("a.png"), ImageFit.Contain, OptionalSize.Auto())],
            calls,
            AssetFormat.Png);
        var error = Assert.Single(result.Errors.OfType<ReportError>());
        Assert.Equal(ReportErrorCodes.TableNoColumns, error.Code);
        Assert.Equal(PipelineStage.Definition, error.Stage);
        Assert.Empty(calls);
    }
    [Fact]
    public async Task InvalidImageLayoutIsRejectedBeforeAssetsAreLoaded()
    {
        var calls = new List<string>();
        var result = await RunAsync(
            [new ImageBlock(AssetIdentifier.Create("a.png"), ImageFit.Contain, OptionalSize.Percent(width: 50))],
            calls,
            AssetFormat.Png);
        var error = Assert.Single(result.Errors.OfType<ReportError>());
        Assert.Equal(ReportErrorCodes.ImagePercentSizeUnsupported, error.Code);
        Assert.Equal(PipelineStage.Definition, error.Stage);
        Assert.Empty(calls);
    }
    [Fact]
    public async Task UnsupportedAssetFormatIsReportedInTheAssetsStageAfterTheAssetIsLoaded()
    {
        var calls = new List<string>();
        var result = await RunAsync(
            [new ImageBlock(AssetIdentifier.Create("a.gif"), ImageFit.Contain, OptionalSize.Auto())],
            calls,
            AssetFormat.Gif);
        var error = Assert.Single(result.Errors.OfType<ReportError>());
        Assert.Equal(ReportErrorCodes.ImageFormatNotSupportedByRenderer, error.Code);
        Assert.Equal(PipelineStage.Assets, error.Stage);
        Assert.Equal(["localization", "asset"], calls);
    }
    [Fact]
    public async Task FileNameIsStampedWithTheInjectedTimeProvider()
    {
        var registry = new ReportRegistry();
        var reportId = ReportIdentifier.Create("stamp/report");
        registry.Register(reportId, new BodyDefinition([]));
        var pipeline = new ReportGenerationPipeline(
            registry,
            new SpyLocalization((_, _) => Result.Ok(ImmutableDictionary<LocalizationKey, string>.Empty)),
            new SpyAssetProvider(_ => Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, "unused", "unused"))),
            new SpyRenderer((_, _) => Result.Ok(new RenderReceipt(0))),
            new FixedTimeProvider(new DateTimeOffset(2025, 1, 2, 3, 4, 5, TimeSpan.Zero)));
        var result = await pipeline.GenerateAsync(new ReportRequest<string>(reportId, "x", new ReportOutputBytes()));
        Assert.True(result.IsSuccess);
        Assert.Equal("stamp_report_20250102_030405.pdf", result.Value.FileName);
    }
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
    private static async Task<Result<ReportContent>> RunAsync(IReadOnlyList<ReportBlock> body, List<string> calls, AssetFormat format)
    {
        var registry = new ReportRegistry();
        var reportId = ReportIdentifier.Create("ordering");
        registry.Register(reportId, new BodyDefinition(body));
        var pipeline = new ReportGenerationPipeline(
            registry,
            new SpyLocalization((_, _) =>
            {
                calls.Add("localization");
                return Result.Ok(ImmutableDictionary<LocalizationKey, string>.Empty);
            }),
            new SpyAssetProvider(id =>
            {
                calls.Add("asset");
                return Result.Ok(new AssetContent(id, format, "application/octet-stream", new byte[] { 1 }));
            }),
            new SpyRenderer((_, _) =>
            {
                calls.Add("renderer");
                return Result.Ok(new RenderReceipt(0));
            }));
        return await pipeline.GenerateAsync(new ReportRequest<string>(reportId, "x", new ReportOutputBytes()));
    }
    private sealed class BodyDefinition(IReadOnlyList<ReportBlock> body) : IReportDefinition<string>
    {
        public Type DataType => typeof(string);
        public ReportDocument Create(object data) => Create((string)data);
        public ReportDocument Create(string data) => new(new DocumentMetadata("Ordering"), body);
    }
    private sealed class SpyRegistry(bool fail, List<PipelineStage> trace, IReportDefinition def, Action? onCall = null) : IReportRegistry
    {
        public Result Register<TData>(ReportIdentifier id, IReportDefinition<TData> definition) where TData : notnull => Result.Ok();
        public Result Register(ReportIdentifier id, IReportDefinition definition) => Result.Ok();
        public Result Remove(ReportIdentifier id) => Result.Ok();
        public Result Replace<TData>(ReportIdentifier id, IReportDefinition<TData> definition) where TData : notnull => Result.Ok();

        public Result<IReportDefinition> Resolve(ReportIdentifier id, Type suppliedDataType)
        {
            onCall?.Invoke();
            trace.Add(PipelineStage.Definition);
            return fail
                ? Result.Fail<IReportDefinition>(new ReportError(PipelineStage.Definition, "definition.not_found", "not found"))
                : Result.Ok(def);
        }
    }

    private sealed class SpyLocalization(Func<ImmutableHashSet<LocalizationKey>, CultureInfo?, Result<ImmutableDictionary<LocalizationKey, string>>> fn) : ILocalizationService
    {
        public ValueTask<Result<ImmutableDictionary<LocalizationKey, string>>> ResolveAsync(
            ImmutableHashSet<LocalizationKey> keys,
            CultureInfo? requestedCulture,
            CancellationToken cancellationToken = default) => new(fn(keys, requestedCulture));
    }

    private sealed class SpyAssetProvider(Func<AssetIdentifier, Result<AssetContent>> fn) : IAssetProvider
    {
        public ValueTask<Result<AssetContent>> GetAsync(AssetIdentifier identifier, CancellationToken cancellationToken = default) =>
            new(fn(identifier));
    }

    private sealed class SpyRenderer(Func<ResolvedReportDocument, Stream, Result<RenderReceipt>> fn) : IReportRenderer
    {
        public ValueTask<Result<RenderReceipt>> RenderAsync(
            ResolvedReportDocument document,
            Stream destination,
            CancellationToken cancellationToken = default) => new(fn(document, destination));
    }

    private sealed class OwnershipSpyStream : Stream
    {
        private readonly MemoryStream _inner = new();

        public bool WasDisposed { get; private set; }
        public bool WasClosed { get; private set; }
        public bool WasSeeked { get; private set; }
        public bool WasFlushed { get; private set; }

        public override bool CanRead => false;
        public override bool CanSeek => true;
        public override bool CanWrite => !WasDisposed && !WasClosed;
        public override long Length => _inner.Length;
        public override long Position { get => _inner.Position; set { WasSeeked = true; _inner.Position = value; } }

        public override void Flush() => WasFlushed = true;
        public override Task FlushAsync(CancellationToken cancellationToken) { WasFlushed = true; return Task.CompletedTask; }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) { WasSeeked = true; return _inner.Seek(offset, origin); }
        public override void SetLength(long value) => _inner.SetLength(value);
        public override void Write(byte[] buffer, int offset, int count) => _inner.Write(buffer, offset, count);
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            _inner.WriteAsync(buffer, offset, count, cancellationToken);
#if NET
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) => _inner.WriteAsync(buffer, cancellationToken);
#endif
        public override void Close() { WasClosed = true; base.Close(); }
        protected override void Dispose(bool disposing) { WasDisposed = true; _inner.Dispose(); base.Dispose(disposing); }
    }
}
