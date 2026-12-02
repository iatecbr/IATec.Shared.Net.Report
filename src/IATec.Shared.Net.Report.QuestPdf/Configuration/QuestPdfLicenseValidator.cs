namespace IATec.Shared.Net.Report.QuestPdf.Configuration;

using global::QuestPDF.Infrastructure;

/// <summary>
/// Validates <see cref="QuestPdfRendererOptions"/> and configures the QuestPDF
/// engine once per process. Repeated calls with the same license are idempotent;
/// conflicting license selections after initialization are rejected with
/// <see cref="LicenseConflictCode"/>.
/// </summary>
public static class QuestPdfLicenseValidator
{
    private static readonly object SyncRoot = new();
    private static QuestPdfLicenseKind? _configuredKind;

    /// <summary>Error code returned when the license is missing (unspecified).</summary>
    public const string LicenseMissingCode = "questpdf.license.missing";

    /// <summary>Error code returned when the license contains an unsupported value.</summary>
    public const string LicenseUnsupportedCode = "questpdf.license.unsupported";

    /// <summary>Error code returned when a different license is requested after QuestPDF was already configured.</summary>
    public const string LicenseConflictCode = "questpdf.license.conflict";

    /// <summary>Gets the license kind currently configured for this process, or <c>null</c> if not yet configured.</summary>
    public static QuestPdfLicenseKind? ConfiguredLicense
    {
        get
        {
            lock (SyncRoot)
            {
                return _configuredKind;
            }
        }
    }

    /// <summary>
    /// Validates the adapter options. Returns <c>null</c> when valid or an
    /// identifiable <see cref="QuestPdfConfigurationError"/> otherwise.
    /// </summary>
    /// <param name="options">Adapter options to validate.</param>
    /// <returns>The configuration error, or <c>null</c> if the configuration is valid.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <c>null</c>.</exception>
    public static QuestPdfConfigurationError? Validate(QuestPdfRendererOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.License == QuestPdfLicenseKind.Unspecified)
        {
            return new QuestPdfConfigurationError(
                LicenseMissingCode,
                "The QuestPDF license kind is required and must be set explicitly.");
        }

        if (!Enum.IsDefined(options.License) || !TryMapLicense(options.License, out _))
        {
            return new QuestPdfConfigurationError(
                LicenseUnsupportedCode,
                $"The QuestPDF license kind '{options.License}' is not supported by the adapter.");
        }

        return null;
    }

    /// <summary>
    /// Validates and applies the QuestPDF configuration in the current process.
    /// Re-applying the same license kind is idempotent; attempting to change to
    /// a different license kind returns <see cref="LicenseConflictCode"/>.
    /// </summary>
    /// <param name="options">Adapter options.</param>
    /// <returns>The configuration error, or <c>null</c> on success.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <c>null</c>.</exception>
    public static QuestPdfConfigurationError? Configure(QuestPdfRendererOptions options)
    {
        var error = Validate(options);
        if (error is not null)
        {
            return error;
        }

        if (!TryMapLicense(options.License, out var licenseType))
        {
            return new QuestPdfConfigurationError(
                LicenseUnsupportedCode,
                $"The QuestPDF license kind '{options.License}' is not supported by the adapter.");
        }

        lock (SyncRoot)
        {
            if (_configuredKind is { } existing)
            {
                if (existing != options.License)
                {
                    return new QuestPdfConfigurationError(
                        LicenseConflictCode,
                        $"QuestPDF license is already configured as '{existing}' and cannot be changed to '{options.License}'.");
                }

                return null;
            }

            global::QuestPDF.Settings.License = licenseType;
            _configuredKind = options.License;
        }

        return null;
    }

    private static bool TryMapLicense(QuestPdfLicenseKind kind, out LicenseType licenseType)
    {
        switch (kind)
        {
            case QuestPdfLicenseKind.Community:
                licenseType = LicenseType.Community;
                return true;
            case QuestPdfLicenseKind.Professional:
                licenseType = LicenseType.Professional;
                return true;
            case QuestPdfLicenseKind.Enterprise:
                licenseType = LicenseType.Enterprise;
                return true;
            default:
                licenseType = default;
                return false;
        }
    }
}
