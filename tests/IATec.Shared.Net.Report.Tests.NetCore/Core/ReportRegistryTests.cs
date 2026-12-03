namespace IATec.Shared.Net.Report.Tests.NetCore.Core;

using System.Collections.Immutable;
using FsCheck;
using FsCheck.Xunit;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Registry;

public sealed class ReportRegistryTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("a", true)]
    [InlineData("report-128", true)]
    public void ReportIdentifierShouldEnforceMinAndMaxLength(string? candidate, bool expectedValid)
    {
        var ok = ReportIdentifier.TryCreate(candidate, out var id, out var error);
        Assert.Equal(expectedValid, ok);
        if (expectedValid)
        {
            Assert.Equal(candidate, id.Value);
            Assert.Null(error);
        }
        else
        {
            Assert.NotNull(error);
        }
    }

    [Fact]
    public void ReportIdentifierBoundary128And129Characters()
    {
        var exact128 = new string('x', 128);
        var tooLong129 = new string('x', 129);

        Assert.True(ReportIdentifier.TryCreate(exact128, out var id, out _));
        Assert.Equal(exact128, id.Value);

        Assert.False(ReportIdentifier.TryCreate(tooLong129, out _, out var err));
        Assert.Equal("identifier.length", err?.Code);
    }

    [Fact]
    public void ConflictShouldPreservePreviouslyRegisteredDefinitionUnchanged()
    {
        var registry = new ReportRegistry();
        var id = ReportIdentifier.Create("sales");
        var first = new StubDefinition<string>("first");
        var second = new StubDefinition<string>("second");

        Assert.True(registry.Register(id, first).IsSuccess);

        var conflict = registry.Register(id, second);
        Assert.True(conflict.IsFailed);
        Assert.Equal("registry.conflict", conflict.Errors.OfType<ReportError>().Single().Code);

        var resolved = registry.Resolve(id, typeof(string));
        Assert.True(resolved.IsSuccess);
        Assert.Same(first, resolved.Value);
    }

    [Fact]
    public void ResolveWithMismatchedDataTypeShouldReturnDataTypeMismatch()
    {
        var registry = new ReportRegistry();
        var id = ReportIdentifier.Create("typed-report");
        Assert.True(registry.Register(id, new StubDefinition<string>("s")).IsSuccess);

        var resolved = registry.Resolve(id, typeof(int));

        Assert.True(resolved.IsFailed);
        var error = resolved.Errors.OfType<ReportError>().Single();
        Assert.Equal("definition.data_type_mismatch", error.Code);
    }

    [Fact]
    public void ReplaceAndRemoveShouldUpdateStateExplicitly()
    {
        var registry = new ReportRegistry();
        var id = ReportIdentifier.Create("mutable");
        var first = new StubDefinition<string>("v1");
        var second = new StubDefinition<string>("v2");

        Assert.True(registry.Replace(id, second).IsFailed);
        Assert.True(registry.Remove(id).IsFailed);

        Assert.True(registry.Register(id, first).IsSuccess);
        Assert.True(registry.Replace(id, second).IsSuccess);
        Assert.Same(second, registry.Resolve(id, typeof(string)).Value);

        Assert.True(registry.Remove(id).IsSuccess);
        Assert.True(registry.Resolve(id, typeof(string)).IsFailed);
    }

    // Feature: iatec-report-library, Property 14: Máquina de estados do Registry
    [Property(MaxTest = 150)]
    public Property RegistryOperationsMatchOrdinalMapStateMachine()
    {
        var idPool = new[] { "a", "A", "report-1", "report-2", new string('k', 128) };
        var opGen = from kind in Gen.Elements(0, 1, 2, 3) // 0=Register, 1=Replace, 2=Remove, 3=Resolve
                    from key in Gen.Elements(idPool)
                    from tag in Gen.Choose(1, 50)
                    select (Kind: kind, Key: key, Tag: tag);

        return Prop.ForAll(Arb.From(Gen.ListOf(opGen)), ops =>
        {
            var registry = new ReportRegistry();
            var model = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (var (kind, key, tag) in ops)
            {
                var id = ReportIdentifier.Create(key);
                var label = $"def-{tag}";

                switch (kind)
                {
                    case 0: // Register
                        var reg = registry.Register(id, new StubDefinition<string>(label));
                        var expectedReg = !model.ContainsKey(key);
                        if (reg.IsSuccess != expectedReg)
                        {
                            return false;
                        }

                        if (expectedReg)
                        {
                            model[key] = label;
                        }

                        break;

                    case 1: // Replace
                        var rep = registry.Replace(id, new StubDefinition<string>(label));
                        var expectedRep = model.ContainsKey(key);
                        if (rep.IsSuccess != expectedRep)
                        {
                            return false;
                        }

                        if (expectedRep)
                        {
                            model[key] = label;
                        }

                        break;

                    case 2: // Remove
                        var rem = registry.Remove(id);
                        var expectedRem = model.Remove(key);
                        if (rem.IsSuccess != expectedRem)
                        {
                            return false;
                        }

                        break;

                    case 3: // Resolve
                        var res = registry.Resolve(id, typeof(string));
                        if (model.TryGetValue(key, out var expectedLabel))
                        {
                            if (!res.IsSuccess || ((StubDefinition<string>)res.Value).Label != expectedLabel)
                            {
                                return false;
                            }
                        }
                        else if (res.IsSuccess)
                        {
                            return false;
                        }

                        break;
                }
            }

            return true;
        });
    }

    private sealed class StubDefinition<TData>(string label) : IReportDefinition<TData>
        where TData : notnull
    {
        public string Label { get; } = label;
        public Type DataType => typeof(TData);
        public ReportDocument Create(object data) => Create((TData)data);
        public ReportDocument Create(TData data) => new(
            new DocumentMetadata(Label),
            [],
            ImmutableHashSet<LocalizationKey>.Empty,
            ImmutableHashSet<AssetIdentifier>.Empty);
    }
}
