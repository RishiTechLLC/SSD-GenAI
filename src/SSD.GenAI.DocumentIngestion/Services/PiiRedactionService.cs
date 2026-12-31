// PiiRedactionService - T053
// PII redaction with category placeholders per research.md section 4

namespace SSD.GenAI.DocumentIngestion.Services;

using System.Text;
using SSD.GenAI.DocumentIngestion.Models;

/// <summary>
/// Redacts PII by replacing with category placeholders.
/// Per research.md section 4: [PERSON_NAME], [SSN], [EMAIL], etc.
/// </summary>
public sealed class PiiRedactionService : IPiiRedactionService
{
    // Map PII categories to placeholder text
    private static readonly Dictionary<string, string> CategoryPlaceholders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Person"] = "[PERSON_NAME]",
        ["PersonType"] = "[PERSON_TYPE]",
        ["PhoneNumber"] = "[PHONE_NUMBER]",
        ["Organization"] = "[ORGANIZATION]",
        ["Address"] = "[ADDRESS]",
        ["Email"] = "[EMAIL]",
        ["URL"] = "[URL]",
        ["IPAddress"] = "[IP_ADDRESS]",
        ["DateTime"] = "[DATETIME]",
        ["Quantity"] = "[QUANTITY]",
        ["USSocialSecurityNumber"] = "[SSN]",
        ["USDriversLicenseNumber"] = "[DRIVERS_LICENSE]",
        ["USPassportNumber"] = "[PASSPORT]",
        ["USBankAccountNumber"] = "[BANK_ACCOUNT]",
        ["CreditCardNumber"] = "[CREDIT_CARD]",
        ["InternationalBankingAccountNumber"] = "[IBAN]",
        ["SwiftCode"] = "[SWIFT_CODE]",
        ["USIndividualTaxIdentificationNumber"] = "[ITIN]",
        ["UKNationalInsuranceNumber"] = "[NI_NUMBER]",
        ["AUBusinessNumber"] = "[ABN]",
        ["AUCompanyNumber"] = "[ACN]",
        ["AUTaxFileNumber"] = "[TFN]"
    };

    public string RedactPii(PiiDetectionResult detectionResult)
    {
        if (!detectionResult.HasPii || detectionResult.Entities.Length == 0)
        {
            return detectionResult.OriginalText;
        }

        // Sort entities by offset in descending order to avoid offset shifts
        var sortedEntities = detectionResult.Entities
            .OrderByDescending(e => e.Offset)
            .ToList();

        var builder = new StringBuilder(detectionResult.OriginalText);

        foreach (var entity in sortedEntities)
        {
            var placeholder = GetPlaceholder(entity.Category);

            // Ensure we don't go out of bounds
            if (entity.Offset >= 0 && entity.Offset + entity.Length <= builder.Length)
            {
                builder.Remove(entity.Offset, entity.Length);
                builder.Insert(entity.Offset, placeholder);
            }
        }

        return builder.ToString();
    }

    private static string GetPlaceholder(string category)
    {
        return CategoryPlaceholders.TryGetValue(category, out var placeholder)
            ? placeholder
            : $"[{category.ToUpperInvariant()}]";
    }
}
