namespace IATec.Shared.Net.Report.Samples;

using System.Collections.Immutable;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Invoice report definition. This is the simplest example of the pattern:
/// take your data, build a <see cref="ReportDocument"/> (a tree of blocks), and
/// return it. The definition never touches QuestPDF — it only describes WHAT to
/// render; the renderer decides HOW.
/// </summary>
public sealed class InvoiceReportDefinition : IReportDefinition<InvoiceData>
{
    private static readonly System.Globalization.CultureInfo Money =
        System.Globalization.CultureInfo.GetCultureInfo("en-US");

    /// <inheritdoc />
    public Type DataType => typeof(InvoiceData);

    // Non-generic entry point used by the registry; just forwards to the typed one.
    /// <inheritdoc />
    public ReportDocument Create(object data) => Create((InvoiceData)data);

    /// <inheritdoc />
    public ReportDocument Create(InvoiceData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var titleKey = LocalizationKey.Create("invoice.title");

        var columns = new List<TableColumn>
        {
            new(new LocalizedText(LocalizationKey.Create("invoice.column.description"), "Description")),
            new(new LocalizedText(LocalizationKey.Create("invoice.column.amount"), "Amount"), TableColumnAlignment.Right),
        };

        var rows = data.Lines
            .Select(line => new TableRow(
            [
                new LocalizedText(LocalizationKey.Create($"line.{line.Description}"), line.Description),
                new LocalizedText(LocalizationKey.Create($"amount.{line.Amount}"), line.Amount.ToString("C", Money)),
            ]))
            .ToList();

        var body = new List<ReportBlock>
        {
            new TextBlock(new LocalizedText(titleKey, $"Invoice {data.Number} — {data.Customer}"), TextRole.Title),
            new TableBlock(columns, rows, new TableOptions()),
        };

        var localizationKeys = ImmutableHashSet.Create(
            titleKey,
            LocalizationKey.Create("invoice.column.description"),
            LocalizationKey.Create("invoice.column.amount"));

        return new ReportDocument(
            new DocumentMetadata($"Invoice {data.Number}", Author: data.Customer),
            body,
            localizationKeys,
            ImmutableHashSet<AssetIdentifier>.Empty);
    }
}
