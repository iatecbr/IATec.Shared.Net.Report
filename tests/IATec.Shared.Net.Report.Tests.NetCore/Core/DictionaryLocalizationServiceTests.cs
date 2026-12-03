namespace IATec.Shared.Net.Report.Tests.NetCore.Core;

using System.Collections.Immutable;
using System.Globalization;
using FsCheck;
using FsCheck.Xunit;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Localization;

public sealed class DictionaryLocalizationServiceTests
{
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly CultureInfo EsEs = CultureInfo.GetCultureInfo("es-ES");

    [Fact]
    public async Task NullCultureShouldSelectDefaultCulture()
    {
        var service = CreateService();
        var keys = ImmutableHashSet.Create(LocalizationKey.Create("title"));

        var result = await service.ResolveAsync(keys, requestedCulture: null);

        Assert.True(result.IsSuccess);
        Assert.Equal("Título", result.Value[LocalizationKey.Create("title")]);
    }

    [Fact]
    public async Task UnsupportedCultureShouldReturnErrorWithCultureIdentifier()
    {
        var service = CreateService();
        var keys = ImmutableHashSet.Create(LocalizationKey.Create("title"));

        var result = await service.ResolveAsync(keys, EsEs);

        Assert.True(result.IsFailed);
        var error = Assert.Single(result.Errors.OfType<ReportError>());
        Assert.Equal(PipelineStage.Localization, error.Stage);
        Assert.Equal("localization.culture_not_supported", error.Code);
        Assert.Equal("es-ES", error.Metadata["culture"]);
    }

    [Fact]
    public async Task MissingKeyInSelectedCultureShouldFallBackToFallbackCulture()
    {
        var service = CreateService();
        var keys = ImmutableHashSet.Create(
            LocalizationKey.Create("title"),
            LocalizationKey.Create("only_en"));

        var result = await service.ResolveAsync(keys, PtBr);

        Assert.True(result.IsSuccess);
        Assert.Equal("Título", result.Value[LocalizationKey.Create("title")]);
        Assert.Equal("English Fallback", result.Value[LocalizationKey.Create("only_en")]);
    }

    [Fact]
    public async Task MissingKeyInBothCulturesShouldIncludeKeyCultureAndFallbackDetails()
    {
        var service = CreateService();
        var missingKey = LocalizationKey.Create("does.not.exist");
        var keys = ImmutableHashSet.Create(missingKey);

        var result = await service.ResolveAsync(keys, PtBr);

        Assert.True(result.IsFailed);
        var error = Assert.Single(result.Errors.OfType<ReportError>());
        Assert.Equal("localization.key_not_found", error.Code);
        Assert.Equal("does.not.exist", error.Metadata["key"]);
        Assert.Equal("pt-BR", error.Metadata["culture"]);
        Assert.Equal("en-US", error.Metadata["fallback"]);
    }

    // Feature: iatec-report-library, Property 15: Resolução de localização determinística
    [Property(MaxTest = 150)]
    public Property LocalizationResolutionIsDeterministicAndRespectsFallback()
    {
        var allKeys = new[] { "k1", "k2", "k3", "k4" };
        var gen = from usePtBr in Arb.Generate<bool>()
                  from ptMask in Gen.Choose(0, 15)
                  from enMask in Gen.Choose(0, 15)
                  from reqMask in Gen.Choose(1, 15)
                  select (usePtBr, ptMask, enMask, reqMask);

        return Prop.ForAll(Arb.From(gen), tuple =>
        {
            var ptCatalog = new Dictionary<LocalizationKey, string>();
            var enCatalog = new Dictionary<LocalizationKey, string>();
            var requested = ImmutableHashSet.CreateBuilder<LocalizationKey>();

            for (var i = 0; i < allKeys.Length; i++)
            {
                var key = LocalizationKey.Create(allKeys[i]);
                if ((tuple.ptMask & (1 << i)) != 0)
                {
                    ptCatalog[key] = $"pt-{allKeys[i]}";
                }

                if ((tuple.enMask & (1 << i)) != 0)
                {
                    enCatalog[key] = $"en-{allKeys[i]}";
                }

                if ((tuple.reqMask & (1 << i)) != 0)
                {
                    requested.Add(key);
                }
            }

            var service = new DictionaryLocalizationService(
                [PtBr, EnUs],
                PtBr,
                EnUs,
                new Dictionary<string, IReadOnlyDictionary<LocalizationKey, string>>(StringComparer.Ordinal)
                {
                    [PtBr.Name] = ptCatalog,
                    [EnUs.Name] = enCatalog,
                });

            var culture = tuple.usePtBr ? PtBr : EnUs;
            var keySet = requested.ToImmutable();

            var first = service.ResolveAsync(keySet, culture).AsTask().GetAwaiter().GetResult();
            var second = service.ResolveAsync(keySet, culture).AsTask().GetAwaiter().GetResult();

            if (first.IsSuccess != second.IsSuccess)
            {
                return false;
            }

            var shouldSucceed = keySet.All(k =>
                (tuple.usePtBr && ptCatalog.ContainsKey(k)) || enCatalog.ContainsKey(k));

            if (first.IsSuccess != shouldSucceed)
            {
                return false;
            }

            if (first.IsSuccess)
            {
                return keySet.All(k =>
                {
                    var expected = tuple.usePtBr && ptCatalog.TryGetValue(k, out var pt)
                        ? pt
                        : enCatalog[k];
                    return first.Value[k] == expected && second.Value[k] == expected;
                });
            }

            var firstErrors = first.Errors.OfType<ReportError>().Select(e => e.Metadata["key"]).ToList();
            var secondErrors = second.Errors.OfType<ReportError>().Select(e => e.Metadata["key"]).ToList();
            return firstErrors.SequenceEqual(secondErrors);
        });
    }

    private static DictionaryLocalizationService CreateService() => new(
        [PtBr, EnUs],
        defaultCulture: PtBr,
        fallbackCulture: EnUs,
        new Dictionary<string, IReadOnlyDictionary<LocalizationKey, string>>(StringComparer.Ordinal)
        {
            [PtBr.Name] = new Dictionary<LocalizationKey, string>
            {
                [LocalizationKey.Create("title")] = "Título",
            },
            [EnUs.Name] = new Dictionary<LocalizationKey, string>
            {
                [LocalizationKey.Create("title")] = "Title",
                [LocalizationKey.Create("only_en")] = "English Fallback",
            },
        });
}
