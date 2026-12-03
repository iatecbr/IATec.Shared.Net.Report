namespace IATec.Shared.Net.Report.Samples;
using System.Globalization;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
/// <summary>Sample inputs shared by the endpoints.</summary>
internal static class SampleData
{
    internal static InvoiceData SampleInvoice() =>
        new("2026-001", "ACME Inc.", [("Service A", 1200.50m), ("Service B", 349.90m)]);

    internal static CorporateFinancialReportData CorporateFinancialReport()
    {
        // Detail lines carry the raw figures. Subtotal lines below are NOT typed by
        // hand: each one is a running sum of the detail cells above it (or a signed
        // combination of other subtotals), so the "total" cells always match the
        // numbers they add up — change a detail value and the totals follow.

        // --- Revenue -------------------------------------------------------------
        var productRevenue = new CorporateFinancialLine("Revenue", "Product revenue", 38.0m, 40.0m, 10.8m, 11.0m, 11.2m, 11.8m);
        var subscriptionRevenue = new CorporateFinancialLine("Revenue", "Subscription revenue", 14.0m, 17.0m, 4.8m, 4.9m, 5.0m, 5.3m);
        var professionalServices = new CorporateFinancialLine("Revenue", "Professional services", 12.2m, 13.8m, 3.3m, 3.4m, 3.5m, 3.7m);
        var otherRevenue = new CorporateFinancialLine("Revenue", "Other operating revenue", 2.5m, 2.5m, 0.5m, 0.7m, 0.8m, 0.3m);
        var totalRevenue = CorporateFinancialLine.Subtotal(
            "Revenue", "Total revenue",
            [productRevenue, subscriptionRevenue, professionalServices, otherRevenue]);

        // --- Cost of revenue -----------------------------------------------------
        var productCosts = new CorporateFinancialLine("Cost of revenue", "Product and licensing costs", 18.0m, 18.5m, 4.5m, 4.6m, 4.8m, 5.1m);
        var cloudInfra = new CorporateFinancialLine("Cost of revenue", "Cloud infrastructure", 9.5m, 10.2m, 2.5m, 2.6m, 2.7m, 3.0m);
        var serviceDelivery = new CorporateFinancialLine("Cost of revenue", "Service delivery", 6.0m, 6.1m, 1.5m, 1.5m, 1.6m, 1.6m);
        var totalCostOfRevenue = CorporateFinancialLine.Subtotal(
            "Cost of revenue", "Total cost of revenue",
            [productCosts, cloudInfra, serviceDelivery]);

        // --- Gross profit = revenue - cost of revenue ----------------------------
        var grossProfit = CorporateFinancialLine.Combine(
            "Gross profit", "Gross profit",
            [(totalRevenue, +1), (totalCostOfRevenue, -1)]);

        // --- Operating expenses --------------------------------------------------
        var salesMarketing = new CorporateFinancialLine("Operating expenses", "Sales and marketing", 9.5m, 10.0m, 2.4m, 2.5m, 2.6m, 2.7m);
        var researchDevelopment = new CorporateFinancialLine("Operating expenses", "Research and development", 7.2m, 7.6m, 1.9m, 1.9m, 2.0m, 2.0m);
        var generalAdministrative = new CorporateFinancialLine("Operating expenses", "General and administrative", 4.7m, 5.1m, 1.3m, 1.3m, 1.4m, 1.4m);
        var depreciation = new CorporateFinancialLine("Operating expenses", "Depreciation and amortization", 2.0m, 2.1m, 0.55m, 0.55m, 0.55m, 0.55m);
        var totalOperatingExpenses = CorporateFinancialLine.Subtotal(
            "Operating expenses", "Total operating expenses",
            [salesMarketing, researchDevelopment, generalAdministrative, depreciation]);

        // --- Operating income = gross profit - operating expenses ----------------
        var operatingIncome = CorporateFinancialLine.Combine(
            "Operating income", "Operating income",
            [(grossProfit, +1), (totalOperatingExpenses, -1)]);

        // --- Other and taxes -----------------------------------------------------
        var interestExpense = new CorporateFinancialLine("Other and taxes", "Interest expense", -2.2m, -2.0m, -0.5m, -0.5m, -0.45m, -0.45m);
        var foreignExchange = new CorporateFinancialLine("Other and taxes", "Foreign exchange and other", 0.4m, 0.2m, 0.1m, 0.1m, 0.2m, 0.1m);
        var incomeTax = new CorporateFinancialLine("Other and taxes", "Income tax expense", -2.4m, -3.1m, -1.0m, -1.1m, -1.0m, -1.1m);
        // Net income = operating income + interest + FX + tax (expenses are already negative).
        var netIncome = CorporateFinancialLine.Combine(
            "Other and taxes", "Net income",
            [(operatingIncome, +1), (interestExpense, +1), (foreignExchange, +1), (incomeTax, +1)]);

        return new CorporateFinancialReportData(
            CompanyName: "Northstar Holdings",
            ReportTitle: "Annual Financial Performance Report",
            Period: "Fiscal year ended December 31, 2026",
            PreparedBy: "Corporate Finance & FP&A",
            LogoAsset: "corporate-logo.svg",
            PerformanceChartAsset: "financial-performance.svg",
            Lines:
            [
                productRevenue, subscriptionRevenue, professionalServices, otherRevenue, totalRevenue,
                productCosts, cloudInfra, serviceDelivery, totalCostOfRevenue,
                grossProfit,
                salesMarketing, researchDevelopment, generalAdministrative, depreciation, totalOperatingExpenses,
                operatingIncome,
                interestExpense, foreignExchange, incomeTax, netIncome,
            ]);
    }

    internal static ReportRequest<InvoiceData> InvoiceRequest(
        ReportOutputTarget output,
        CultureInfo culture,
        ReportRenderOptions? options = null) =>
        new(
            ReportIdentifier.Create("invoice"),
            SampleInvoice(),
            culture,
            output,
            options ?? ReportRenderOptions.Standard);

}
