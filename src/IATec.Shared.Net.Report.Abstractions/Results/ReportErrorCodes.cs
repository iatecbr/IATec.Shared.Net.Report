namespace IATec.Shared.Net.Report.Abstractions.Results;
/// <summary>
/// Stable error codes (part of the public contract) carried by <see cref="ReportError.Code"/>.
/// Use these constants instead of string literals when producing or matching errors.
/// </summary>
public static class ReportErrorCodes
{
    /// <summary>Error code <c>asset.format_not_allowed</c>.</summary>
    public const string AssetFormatNotAllowed = "asset.format_not_allowed";
    /// <summary>Error code <c>asset.identifier.absolute</c>.</summary>
    public const string AssetIdentifierAbsolute = "asset.identifier.absolute";
    /// <summary>Error code <c>asset.identifier.format</c>.</summary>
    public const string AssetIdentifierFormat = "asset.identifier.format";
    /// <summary>Error code <c>asset.identifier.invalid</c>.</summary>
    public const string AssetIdentifierInvalid = "asset.identifier.invalid";
    /// <summary>Error code <c>asset.identifier.invalid_char</c>.</summary>
    public const string AssetIdentifierInvalidChar = "asset.identifier.invalid_char";
    /// <summary>Error code <c>asset.identifier.length</c>.</summary>
    public const string AssetIdentifierLength = "asset.identifier.length";
    /// <summary>Error code <c>asset.identifier.required</c>.</summary>
    public const string AssetIdentifierRequired = "asset.identifier.required";
    /// <summary>Error code <c>asset.identifier.traversal</c>.</summary>
    public const string AssetIdentifierTraversal = "asset.identifier.traversal";
    /// <summary>Error code <c>asset.no_local_roots</c>.</summary>
    public const string AssetNoLocalRoots = "asset.no_local_roots";
    /// <summary>Error code <c>asset.no_providers</c>.</summary>
    public const string AssetNoProviders = "asset.no_providers";
    /// <summary>Error code <c>asset.not_found</c>.</summary>
    public const string AssetNotFound = "asset.not_found";
    /// <summary>Error code <c>asset.outside_root</c>.</summary>
    public const string AssetOutsideRoot = "asset.outside_root";
    /// <summary>Error code <c>asset.policy.max_size</c>.</summary>
    public const string AssetPolicyMaxSize = "asset.policy.max_size";
    /// <summary>Error code <c>asset.policy.no_formats</c>.</summary>
    public const string AssetPolicyNoFormats = "asset.policy.no_formats";
    /// <summary>Error code <c>asset.policy.no_source</c>.</summary>
    public const string AssetPolicyNoSource = "asset.policy.no_source";
    /// <summary>Error code <c>asset.policy.remote.max_size</c>.</summary>
    public const string AssetPolicyRemoteMaxSize = "asset.policy.remote.max_size";
    /// <summary>Error code <c>asset.policy.remote.no_hosts</c>.</summary>
    public const string AssetPolicyRemoteNoHosts = "asset.policy.remote.no_hosts";
    /// <summary>Error code <c>asset.policy.remote.no_schemes</c>.</summary>
    public const string AssetPolicyRemoteNoSchemes = "asset.policy.remote.no_schemes";
    /// <summary>Error code <c>asset.policy.remote.timeout</c>.</summary>
    public const string AssetPolicyRemoteTimeout = "asset.policy.remote.timeout";
    /// <summary>Error code <c>asset.read_failed</c>.</summary>
    public const string AssetReadFailed = "asset.read_failed";
    /// <summary>Error code <c>asset.redirect_invalid</c>.</summary>
    public const string AssetRedirectInvalid = "asset.redirect_invalid";
    /// <summary>Error code <c>asset.redirect_limit</c>.</summary>
    public const string AssetRedirectLimit = "asset.redirect_limit";
    /// <summary>Error code <c>asset.redirect_not_allowed</c>.</summary>
    public const string AssetRedirectNotAllowed = "asset.redirect_not_allowed";
    /// <summary>Error code <c>asset.remote.disabled</c>.</summary>
    public const string AssetRemoteDisabled = "asset.remote.disabled";
    /// <summary>Error code <c>asset.remote.download_failed</c>.</summary>
    public const string AssetRemoteDownloadFailed = "asset.remote.download_failed";
    /// <summary>Error code <c>asset.remote.http_error</c>.</summary>
    public const string AssetRemoteHttpError = "asset.remote.http_error";
    /// <summary>Error code <c>asset.remote.no_bases</c>.</summary>
    public const string AssetRemoteNoBases = "asset.remote.no_bases";
    /// <summary>Error code <c>asset.remote.network_protection_unavailable</c>.</summary>
    public const string AssetRemoteNetworkProtectionUnavailable = "asset.remote.network_protection_unavailable";
    /// <summary>Error code <c>asset.remote.not_found</c>.</summary>
    public const string AssetRemoteNotFound = "asset.remote.not_found";
    /// <summary>Error code <c>asset.timeout</c>.</summary>
    public const string AssetTimeout = "asset.timeout";
    /// <summary>Error code <c>asset.too_large</c>.</summary>
    public const string AssetTooLarge = "asset.too_large";
    /// <summary>Error code <c>definition.data_type_mismatch</c>.</summary>
    public const string DefinitionDataTypeMismatch = "definition.data_type_mismatch";
    /// <summary>Error code <c>definition.failed</c>.</summary>
    public const string DefinitionFailed = "definition.failed";
    /// <summary>Error code <c>definition.not_found</c>.</summary>
    public const string DefinitionNotFound = "definition.not_found";
    /// <summary>Error code <c>image.fit_invalid</c>.</summary>
    public const string ImageFitInvalid = "image.fit_invalid";
    /// <summary>Error code <c>image.format_not_supported_by_renderer</c>.</summary>
    public const string ImageFormatNotSupportedByRenderer = "image.format_not_supported_by_renderer";
    /// <summary>Error code <c>image.percent_size_unsupported</c>.</summary>
    public const string ImagePercentSizeUnsupported = "image.percent_size_unsupported";
    /// <summary>Error code <c>image.size_invalid</c>.</summary>
    public const string ImageSizeInvalid = "image.size_invalid";
    /// <summary>Error code <c>image.size_unit_invalid</c>.</summary>
    public const string ImageSizeUnitInvalid = "image.size_unit_invalid";
    /// <summary>Error code <c>image.svg_unproportional_fit_unsupported</c>.</summary>
    public const string ImageSvgUnproportionalFitUnsupported = "image.svg_unproportional_fit_unsupported";
    /// <summary>Error code <c>image_to_pdf.dpi_invalid</c>.</summary>
    public const string ImageToPdfDpiInvalid = "image_to_pdf.dpi_invalid";
    /// <summary>Error code <c>image_to_pdf.fit_invalid</c>.</summary>
    public const string ImageToPdfFitInvalid = "image_to_pdf.fit_invalid";
    /// <summary>Error code <c>image_to_pdf.format_unsupported</c>.</summary>
    public const string ImageToPdfFormatUnsupported = "image_to_pdf.format_unsupported";
    /// <summary>Error code <c>image_to_pdf.image_empty</c>.</summary>
    public const string ImageToPdfImageEmpty = "image_to_pdf.image_empty";
    /// <summary>Error code <c>image_to_pdf.image_too_large</c>.</summary>
    public const string ImageToPdfImageTooLarge = "image_to_pdf.image_too_large";
    /// <summary>Error code <c>image_to_pdf.image_unreadable</c>.</summary>
    public const string ImageToPdfImageUnreadable = "image_to_pdf.image_unreadable";
    /// <summary>Error code <c>image_to_pdf.margin_invalid</c>.</summary>
    public const string ImageToPdfMarginInvalid = "image_to_pdf.margin_invalid";
    /// <summary>Error code <c>image_to_pdf.no_images</c>.</summary>
    public const string ImageToPdfNoImages = "image_to_pdf.no_images";
    /// <summary>Error code <c>image_to_pdf.page_size_invalid</c>.</summary>
    public const string ImageToPdfPageSizeInvalid = "image_to_pdf.page_size_invalid";
    /// <summary>Error code <c>image_to_pdf.page_sizing_invalid</c>.</summary>
    public const string ImageToPdfPageSizingInvalid = "image_to_pdf.page_sizing_invalid";
    /// <summary>Error code <c>image_to_pdf.svg_page_sizing_unsupported</c>.</summary>
    public const string ImageToPdfSvgPageSizingUnsupported = "image_to_pdf.svg_page_sizing_unsupported";
    /// <summary>Error code <c>localization.culture_not_supported</c>.</summary>
    public const string LocalizationCultureNotSupported = "localization.culture_not_supported";
    /// <summary>Error code <c>localization.key.length</c>.</summary>
    public const string LocalizationKeyLength = "localization.key.length";
    /// <summary>Error code <c>localization.key.required</c>.</summary>
    public const string LocalizationKeyRequired = "localization.key.required";
    /// <summary>Error code <c>localization.key_not_found</c>.</summary>
    public const string LocalizationKeyNotFound = "localization.key_not_found";
    /// <summary>Error code <c>output.unsupported</c>.</summary>
    public const string OutputUnsupported = "output.unsupported";
    /// <summary>Error code <c>registry.conflict</c>.</summary>
    public const string RegistryConflict = "registry.conflict";
    /// <summary>Error code <c>rendering.failed</c>.</summary>
    public const string RenderingFailed = "rendering.failed";
    /// <summary>Error code <c>rendering.layout_not_found</c>.</summary>
    public const string RenderingLayoutNotFound = "rendering.layout_not_found";
    /// <summary>Error code <c>rendering.theme_not_found</c>.</summary>
    public const string RenderingThemeNotFound = "rendering.theme_not_found";
    /// <summary>Error code <c>startup.cultures.empty</c>.</summary>
    public const string StartupCulturesEmpty = "startup.cultures.empty";
    /// <summary>Error code <c>startup.default_culture.missing</c>.</summary>
    public const string StartupDefaultCultureMissing = "startup.default_culture.missing";
    /// <summary>Error code <c>startup.default_culture.not_supported</c>.</summary>
    public const string StartupDefaultCultureNotSupported = "startup.default_culture.not_supported";
    /// <summary>Error code <c>startup.fallback_culture.missing</c>.</summary>
    public const string StartupFallbackCultureMissing = "startup.fallback_culture.missing";
    /// <summary>Error code <c>startup.fallback_culture.not_supported</c>.</summary>
    public const string StartupFallbackCultureNotSupported = "startup.fallback_culture.not_supported";
    /// <summary>Error code <c>startup.renderer.failed</c>.</summary>
    public const string StartupRendererFailed = "startup.renderer.failed";
    /// <summary>Error code <c>startup.renderer.missing</c>.</summary>
    public const string StartupRendererMissing = "startup.renderer.missing";
    /// <summary>Error code <c>startup.renderer.multiple</c>.</summary>
    public const string StartupRendererMultiple = "startup.renderer.multiple";
    /// <summary>Error code <c>stream.write_failed</c>.</summary>
    public const string StreamWriteFailed = "stream.write_failed";
    /// <summary>Error code <c>table.cell_span_collision</c>.</summary>
    public const string TableCellSpanCollision = "table.cell_span_collision";
    /// <summary>Error code <c>table.cell_span_invalid</c>.</summary>
    public const string TableCellSpanInvalid = "table.cell_span_invalid";
    /// <summary>Error code <c>table.column_groups_invalid</c>.</summary>
    public const string TableColumnGroupsInvalid = "table.column_groups_invalid";
    /// <summary>Error code <c>table.column_width_invalid</c>.</summary>
    public const string TableColumnWidthInvalid = "table.column_width_invalid";
    /// <summary>Error code <c>table.no_columns</c>.</summary>
    public const string TableNoColumns = "table.no_columns";
    /// <summary>Error code <c>table.row_span_overflow</c>.</summary>
    public const string TableRowSpanOverflow = "table.row_span_overflow";
}
