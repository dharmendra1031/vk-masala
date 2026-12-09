using System.ComponentModel.DataAnnotations;

namespace VKMasale.Core;

public sealed class CompanySettings
{
    [Required, StringLength(150)]
    public string CompanyName { get; set; } = "VK Masale";
    [StringLength(500)]
    public string? Address { get; set; }
    [RegularExpression(@"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][0-9A-Z]Z[0-9A-Z]$", ErrorMessage = "Enter a 15-character GSTIN in uppercase.")]
    public string? GstNumber { get; set; }
    [StringLength(25), RegularExpression(@"^[0-9+() -]{6,25}$", ErrorMessage = "Enter a valid contact number.")]
    public string? ContactNumber { get; set; }
    [StringLength(254), EmailAddress]
    public string? Email { get; set; }
    [Required, RegularExpression("^(en|hi)$")]
    public string DefaultLanguage { get; set; } = "en";
    [Required, RegularExpression("^(dd-MM-yyyy|dd/MM/yyyy|yyyy-MM-dd)$")]
    public string DateFormat { get; set; } = "dd-MM-yyyy";
    [Range(1,12)]
    public int FinancialYearStartMonth { get; set; } = 4;
}
