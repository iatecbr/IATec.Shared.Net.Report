// =============================================================================
// IATec.Shared.Net.Report — end-to-end sample (ASP.NET Core 10)
//
// This file is meant to be READ and COPIED. Each endpoint demonstrates one
// capability of the library using only its public API. If you are new to the
// library, read the sections top to bottom: setup first, then one example per
// feature, then the failure cases.
//
// To build your own report you only need three things (see the "catalog" and
// "invoice" definitions in this project):
//   1. A data record (your input, e.g. InvoiceData).
//   2. A class implementing IReportDefinition<TData> that builds a ReportDocument.
//   3. Register it with .AddDefinition<TDefinition>(ReportIdentifier.Create("id")).
// =============================================================================

using System.Collections.Immutable;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.AspNetCore.DependencyInjection;
using IATec.Shared.Net.Report.Core.Assets;
using IATec.Shared.Net.Report.QuestPdf.Configuration;
using IATec.Shared.Net.Report.QuestPdf.Renderers;
using IATec.Shared.Net.Report.QuestPdf.Themes;
using IATec.Shared.Net.Report.Samples;

var builder = WebApplication.CreateBuilder(args);

var enUs = SampleCultures.EnUs;
var ptBr = SampleCultures.PtBr;

// -----------------------------------------------------------------------------
// STEP 1 (optional) — Register an extra theme.
// A theme controls fonts, colors and spacing. There is a built-in "standard"
// theme; here we add a second one named "contrast". The renderer picks a theme
// by the ThemeIdentifier you pass in the request options.
// The registry is handed to the renderer in STEP 2 below.
// -----------------------------------------------------------------------------
var themeRegistry = new ThemeRegistry(new Dictionary<string, ReportTheme>(StringComparer.Ordinal)
{
    ["contrast"] = new ReportTheme
    {
        FontFamily = "Times New Roman",
        PrimaryTextColor = "#000000",
        AccentColor = "#B00020",
        BorderColor = "#000000",
        FontSizes = new Dictionary<TextRole, float>
        {
            [TextRole.Title] = 24f,
            [TextRole.Subtitle] = 17f,
            [TextRole.Heading] = 15f,
            [TextRole.Body] = 12f,
            [TextRole.Caption] = 10f,
            [TextRole.Footer] = 9f,
            [TextRole.Metadata] = 9f,
        }.ToImmutableDictionary(),
    },
    // Formal theme for contracts: serif font, black text, dark navy accent, wider page margin.
    ["legal"] = new ReportTheme
    {
        FontFamily = "Times New Roman",
        PrimaryTextColor = "#111111",
        AccentColor = "#1F2A44",
        BorderColor = "#8A93A6",
        EmphasisBackgroundColor = "#E9ECF2",
        StripeBackgroundColor = "#F5F6F9",
        PageMargin = 56f,
        FontSizes = new Dictionary<TextRole, float>
        {
            [TextRole.Title] = 17f,
            [TextRole.Subtitle] = 12f,
            [TextRole.Heading] = 11f,
            [TextRole.Body] = 10.5f,
            [TextRole.Caption] = 9f,
            [TextRole.Footer] = 8.5f,
            [TextRole.Metadata] = 8f,
        }.ToImmutableDictionary(),
    },
    ["corporate"] = new ReportTheme
    {
        FontFamily = "Lato",
        PrimaryTextColor = "#0B1F3A",
        AccentColor = "#10B7A5",
        BorderColor = "#CAD3DF",
        FontSizes = new Dictionary<TextRole, float>
        {
            [TextRole.Title] = 25f,
            [TextRole.Subtitle] = 16f,
            [TextRole.Heading] = 14f,
            [TextRole.Body] = 9f,
            [TextRole.Caption] = 8f,
            [TextRole.Footer] = 8f,
            [TextRole.Metadata] = 8f,
        }.ToImmutableDictionary(),
    },
});
builder.Services.AddSingleton(themeRegistry);
// Image to PDF needs no report definition: the converter is a stateless singleton.
builder.Services.AddSingleton(_ => new ImageToPdfConverter(new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community }));

// -----------------------------------------------------------------------------
// STEP 2 — Register the library, its options, your definitions and the renderer.
// -----------------------------------------------------------------------------
builder.Services
    .AddIATecReports(options =>
    {
        // Which cultures the localization understands, plus the default and the
        // fallback used when a text key is missing in the chosen culture.
        options.SupportedCultures = [enUs, ptBr];
        options.DefaultCulture = enUs;
        options.FallbackCulture = enUs;

        // Translation catalogs: culture name -> (localization key -> text).
        options.Catalogs = new Dictionary<string, IReadOnlyDictionary<LocalizationKey, string>>(StringComparer.Ordinal)
        {
            [enUs.Name] = new Dictionary<LocalizationKey, string>
            {
                [LocalizationKey.Create("invoice.title")] = "Invoice",
                [LocalizationKey.Create("invoice.column.description")] = "Description",
                [LocalizationKey.Create("invoice.column.amount")] = "Amount",
                [LocalizationKey.Create("ops.title")] = "Annual Operations Report",
                [LocalizationKey.Create("ops.subtitle")] = "Revenue, indicators, delivery and ledger in one document",
                [LocalizationKey.Create("ops.cover.about")] = "This report exercises every block type, text role, table feature and image fit of the library.",
                [LocalizationKey.Create("ops.cover.contents")] = "Contents",
                [LocalizationKey.Create("ops.col.section")] = "Section",
                [LocalizationKey.Create("ops.col.content")] = "Content",
                [LocalizationKey.Create("ops.col.page")] = "Page",
                [LocalizationKey.Create("ops.summary.title")] = "Executive summary",
                [LocalizationKey.Create("ops.summary.chart")] = "Financial performance",
                [LocalizationKey.Create("ops.col.indicator")] = "Indicator",
                [LocalizationKey.Create("ops.col.current")] = "This year",
                [LocalizationKey.Create("ops.col.previous")] = "Last year",
                [LocalizationKey.Create("ops.col.target")] = "Target",
                [LocalizationKey.Create("ops.group.indicator")] = "Indicator",
                [LocalizationKey.Create("ops.group.values")] = "Values",
                [LocalizationKey.Create("ops.group.goal")] = "Goal",
                [LocalizationKey.Create("ops.revenue.title")] = "Revenue by region",
                [LocalizationKey.Create("ops.col.region")] = "Region",
                [LocalizationKey.Create("ops.col.country")] = "Country",
                [LocalizationKey.Create("ops.group.location")] = "Location",
                [LocalizationKey.Create("ops.group.quarters")] = "Revenue by quarter (M USD)",
                [LocalizationKey.Create("ops.group.results")] = "Results",
                [LocalizationKey.Create("ops.schedule.title")] = "Delivery schedule",
                [LocalizationKey.Create("ops.highlights.title")] = "Highlights",
                [LocalizationKey.Create("ops.ledger.title")] = "Appendix: ledger",
            },
            // pt-BR translates the columns but NOT the title, so the title falls
            // back to en-US. This is how you demonstrate the fallback culture.
            [ptBr.Name] = new Dictionary<LocalizationKey, string>
            {
                [LocalizationKey.Create("invoice.column.description")] = "Descrição",
                [LocalizationKey.Create("invoice.column.amount")] = "Valor",
                // The cover title and the ledger title are NOT translated: they fall back to en-US.
                [LocalizationKey.Create("ops.subtitle")] = "Receita, indicadores, entregas e razão em um só documento",
                [LocalizationKey.Create("ops.cover.contents")] = "Sumário",
                [LocalizationKey.Create("ops.col.section")] = "Seção",
                [LocalizationKey.Create("ops.col.content")] = "Conteúdo",
                [LocalizationKey.Create("ops.col.page")] = "Página",
                [LocalizationKey.Create("ops.summary.title")] = "Resumo executivo",
                [LocalizationKey.Create("ops.summary.chart")] = "Desempenho financeiro",
                [LocalizationKey.Create("ops.col.indicator")] = "Indicador",
                [LocalizationKey.Create("ops.col.current")] = "Este ano",
                [LocalizationKey.Create("ops.col.previous")] = "Ano anterior",
                [LocalizationKey.Create("ops.col.target")] = "Meta",
                [LocalizationKey.Create("ops.group.indicator")] = "Indicador",
                [LocalizationKey.Create("ops.group.values")] = "Valores",
                [LocalizationKey.Create("ops.group.goal")] = "Objetivo",
                [LocalizationKey.Create("ops.revenue.title")] = "Receita por região",
                [LocalizationKey.Create("ops.col.region")] = "Região",
                [LocalizationKey.Create("ops.col.country")] = "País",
                [LocalizationKey.Create("ops.group.location")] = "Localização",
                [LocalizationKey.Create("ops.group.quarters")] = "Receita por trimestre (M USD)",
                [LocalizationKey.Create("ops.group.results")] = "Resultados",
                [LocalizationKey.Create("ops.schedule.title")] = "Cronograma de entregas",
                [LocalizationKey.Create("ops.highlights.title")] = "Destaques",
            },
        };

        // Where images/fonts may be loaded from. Only files under these roots,
        // with an allowed format and within the size limit, can be used.
        options.AssetPolicy = new AssetPolicyOptions
        {
            LocalRoots = [new LocalAssetRoot(Path.Combine(AppContext.BaseDirectory, "assets"))],
            AllowedFormats = new[] { AssetFormat.Png, AssetFormat.Jpeg, AssetFormat.Svg }.ToImmutableHashSet(),
            MaxAssetBytes = 5 * 1024 * 1024,

            // --- Remote assets (optional) --------------------------------------
            // Remote assets are DISABLED by default (secure default). To allow
            // downloading images over HTTPS from trusted hosts, you would set:
            //
            // Remote = new RemoteAssetPolicyOptions
            // {
            //     Enabled = true,
            //     AllowedSchemes = new[] { "https" }.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase),
            //     AllowedHosts   = new[] { "cdn.example.com" }.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase),
            //     Timeout = TimeSpan.FromSeconds(30),
            //     MaxDownloadBytes = 5 * 1024 * 1024,
            //     Bases = [new RemoteAssetBase(new Uri("https://cdn.example.com/assets"))],
            // },
            //
            // and register the RemoteAssetProvider (it needs an HttpClient).
        };
    })
    // Register as many definitions as you need; each one has its own id.
    .AddDefinition<InvoiceReportDefinition>(ReportIdentifier.Create("invoice"))
    .AddDefinition<CatalogReportDefinition>(ReportIdentifier.Create("catalog"))
    .AddDefinition<FinancialReportDefinition>(ReportIdentifier.Create("financial"))
    .AddDefinition<TeamScheduleDefinition>(ReportIdentifier.Create("schedule"))
    .AddDefinition<CorporateFinancialReportDefinition>(ReportIdentifier.Create("corporate-financial"))
    .AddDefinition<OperationsReportDefinition>(ReportIdentifier.Create("operations"))
    .AddDefinition<ServiceContractDefinition>(ReportIdentifier.Create("contract"))
    // Exactly one renderer. QuestPDF is the built-in one. QuestPDF requires you to pick a license
    // explicitly (Community is the right choice for most internal tools); the renderer cannot be
    // created without it, so a missing or conflicting license fails at startup validation.
    .UseRenderer(_ => new QuestPdfReportRenderer(
        new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community },
        themeRegistry));

var app = builder.Build();

// -----------------------------------------------------------------------------
// STEP 3 — Validate the configuration at startup.
// This checks that there is exactly one renderer, the cultures are set and the
// asset policy is valid, and it registers the definitions. Do this once, before
// serving requests. It returns a Result instead of throwing, so you decide what
// to do on failure (here we fail fast).
// -----------------------------------------------------------------------------
var startup = app.Services.ValidateIATecReports();
if (startup.IsFailed)
{
    throw new InvalidOperationException(
        "IATec.Shared.Net.Report startup validation failed: " + string.Join("; ", startup.Errors.Select(e => e.Message)));
}

// -----------------------------------------------------------------------------
// STEP 4 — Map the example endpoints. Each file under this folder shows one group
// of features (invoice, catalog, tables, corporate report, failure cases).
// -----------------------------------------------------------------------------
app.MapInvoiceEndpoints()
    .MapCatalogEndpoints()
    .MapFinancialEndpoints()
    .MapCorporateFinancialEndpoints()
    .MapOperationsEndpoints()
    .MapContractEndpoints()
    .MapImageToPdfEndpoints()
    .MapFailureEndpoints()
    .MapIndex();
await app.RunAsync();

/// <summary>Partial entry point for integration tests.</summary>
public partial class Program;
