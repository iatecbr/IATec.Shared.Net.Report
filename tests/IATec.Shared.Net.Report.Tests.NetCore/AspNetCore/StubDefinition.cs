namespace IATec.Shared.Net.Report.Tests.NetCore.AspNetCore;
using System.Collections.Immutable;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
/// <summary>Report definition test double activated through the DI container.</summary>
public sealed class StubDefinition : IReportDefinition<string>
{
    /// <inheritdoc />
    public Type DataType => typeof(string);
    /// <inheritdoc />
    public ReportDocument Create(object data) => Create((string)data);
    /// <inheritdoc />
    public ReportDocument Create(string data) => new(
        new DocumentMetadata("Stub"),
        [new TextBlock(LocalizedText.FromString(data), TextRole.Body)],
        ImmutableHashSet<LocalizationKey>.Empty,
        ImmutableHashSet<AssetIdentifier>.Empty);
}
