# IATec.Shared.Net.Report.Abstractions

Renderer-neutral public contracts for building and generating reports.
Consumers can model reports without referencing QuestPDF or ASP.NET Core.

## Supported frameworks
`net10.0` and `net481`. See `src/Compat/README.md` for net481 behavior differences.
## Install

```bash
dotnet add package IATec.Shared.Net.Report.Abstractions
```

## Main concepts

- `ReportIdentifier` — validated stable id for a report definition.
- `ReportRequest<TData>` — data, culture, output target and render options.
- `Result<ReportContent>` — FluentResults success/failure returned by generation.
- `IReportDefinition<TData>` — converts application data into a logical
  `ReportDocument`.
- `ReportBlock` — closed logical block hierarchy: text, table, image, vertical
  stack and page break.
- `IReportRegistry`, `ILocalizationService`, `IAssetProvider`,
  `IReportRenderer`, `IReportGenerator` — replaceable ports.
- `ReportError` — typed error containing a stable code, pipeline stage and safe
  metadata. `ReportErrorCodes` lists every stable code.

## Minimal definition

```csharp
public sealed record InvoiceData(string Number, decimal Total);

public sealed class InvoiceDefinition : IReportDefinition<InvoiceData>
{
    public Type DataType => typeof(InvoiceData);

    public ReportDocument Create(object data) => Create((InvoiceData)data);

    public ReportDocument Create(InvoiceData data) => new(
        new DocumentMetadata($"Invoice {data.Number}"),
        [
            new TextBlock(
                LocalizedText.FromString($"Invoice {data.Number}"),
                TextRole.Title),
            new TextBlock(
                LocalizedText.FromString($"Total: {data.Total:N2}"),
                TextRole.Body),
        ],
        ImmutableHashSet<LocalizationKey>.Empty,
        ImmutableHashSet<AssetIdentifier>.Empty);
}
```

## Output targets

```csharp
// Materialize PDF bytes in the successful ReportContentBytes value.
new ReportOutputBytes();

// Write the completed PDF to a caller-owned stream.
new ReportOutputStreamWriter(destination);
```

The generator returns `ValueTask<Result<ReportContent>>`. Cancellation is
propagated through the pipeline and is represented by
`OperationCanceledException`, not a failed success result.

## Rich tables

Tables support typed columns/cells, alignment, grouped/repeated headers,
striping, borders, empty cells, row/cell emphasis and spans:

```csharp
var rows = new[]
{
    new TableRow([
        new TableCell(LocalizedText.FromString("Backend"), RowSpan: 2),
        TableCell.FromString("Alice"),
    ]),
    new TableRow([TableCell.FromString("Bruno")]),
    new TableRow([
        new TableCell(LocalizedText.FromString("Note"), ColumnSpan: 2),
    ]),
};
```

See `samples/IATec.Shared.Net.Report.Samples` for complete runnable definitions, and
[`docs/questpdf-feature-matrix.md`](../../docs/questpdf-feature-matrix.md) for
exact adapter coverage and limitations.
