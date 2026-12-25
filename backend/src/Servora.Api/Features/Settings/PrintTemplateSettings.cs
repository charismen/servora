namespace Servora.Api.Features.Settings;

public sealed record PrintTemplateSettings(
    string TermsAndConditions,
    bool ShowPhysicalCondition,
    bool ShowAccessories,
    bool ShowPhotoNotes,
    bool ShowQrCode,
    bool ShowPhoneNumber,
    bool ShowPaymentSummary = true,
    bool ShowPaymentQrCode = false,
    string DefaultPaperFormat = PrintTemplatePaperFormats.A4Half,
    bool ShowTaxBreakdown = true,
    bool ShowTaxRegistrationNumber = true);

public static class PrintTemplatePaperFormats
{
    public const string A4Half = "a4_half";
    public const string DotMatrixFull = "dotmatrix_full";
    public const string DotMatrixPrs = "dotmatrix_prs";
    public const string Thermal = "thermal";
    public const string Thermal58 = "thermal_58";

    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        A4Half,
        DotMatrixFull,
        DotMatrixPrs,
        Thermal,
        Thermal58
    };

    public static bool IsValidInput(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return true;
        var trimmed = value.Trim().ToLowerInvariant();
        return trimmed is "a4" or "a5" or "thermal80mm" or "thermal58mm"
            || All.Contains(trimmed);
    }

    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return A4Half;
        var trimmed = value.Trim().ToLowerInvariant();
        return trimmed switch
        {
            "a4" or "a5" or "a4_half" => A4Half,
            "thermal80mm" or "thermal" => Thermal,
            "thermal58mm" or "thermal_58" => Thermal58,
            "dotmatrix_full" => DotMatrixFull,
            "dotmatrix_prs" => DotMatrixPrs,
            _ => A4Half
        };
    }
}

public static class PrintTemplateSettingKeys
{
    public const string TermsAndConditions = "PrintTemplate.TermsAndConditions";
    public const string ShowPhysicalCondition = "PrintTemplate.ShowPhysicalCondition";
    public const string ShowAccessories = "PrintTemplate.ShowAccessories";
    public const string ShowPhotoNotes = "PrintTemplate.ShowPhotoNotes";
    public const string ShowQrCode = "PrintTemplate.ShowQrCode";
    public const string ShowPhoneNumber = "PrintTemplate.ShowPhoneNumber";
    public const string ShowPaymentSummary = "PrintTemplate.ShowPaymentSummary";
    public const string ShowPaymentQrCode = "PrintTemplate.ShowPaymentQrCode";
    public const string DefaultPaperFormat = "PrintTemplate.DefaultPaperFormat";
    public const string ShowTaxBreakdown = "PrintTemplate.ShowTaxBreakdown";
    public const string ShowTaxRegistrationNumber = "PrintTemplate.ShowTaxRegistrationNumber";

    public static readonly IReadOnlyDictionary<string, string> Defaults = new Dictionary<string, string>
    {
        [TermsAndConditions] = "Please bring this receipt when collecting your device. Service warranty follows the written warranty terms on the ticket.",
        [ShowPhysicalCondition] = "true",
        [ShowAccessories] = "true",
        [ShowPhotoNotes] = "true",
        [ShowQrCode] = "true",
        [ShowPhoneNumber] = "true",
        [ShowPaymentSummary] = "true",
        [ShowPaymentQrCode] = "false",
        [DefaultPaperFormat] = PrintTemplatePaperFormats.A4Half,
        [ShowTaxBreakdown] = "true",
        [ShowTaxRegistrationNumber] = "true"
    };
}
