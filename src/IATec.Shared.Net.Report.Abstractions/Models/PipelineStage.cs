namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Ordered execution stages of the report generation pipeline.
/// </summary>
public enum PipelineStage
{
    /// <summary>Stage 1: deterministic request and option validation.</summary>
    Validation = 0,

    /// <summary>Stage 2: report definition lookup and logical document construction.</summary>
    Definition = 1,

    /// <summary>Stage 3: batch localization resolution with default and fallback cultures.</summary>
    Localization = 2,

    /// <summary>Stage 4: policy-enforced local and/or remote asset resolution.</summary>
    Assets = 3,

    /// <summary>Stage 5: PDF rendering and output stream writing.</summary>
    Rendering = 4,
}
