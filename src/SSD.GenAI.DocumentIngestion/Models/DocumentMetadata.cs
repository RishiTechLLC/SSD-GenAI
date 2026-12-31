// DocumentMetadata - T027
// Document entity per data-model.md with validation constraints

namespace SSD.GenAI.DocumentIngestion.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Represents an uploaded document file stored in Azure Blob Storage.
/// Per data-model.md Document entity.
/// </summary>
public sealed class DocumentMetadata
{
    /// <summary>
    /// Unique identifier (GUID). Required, immutable.
    /// </summary>
    [Required]
    public required string DocumentId { get; init; }

    /// <summary>
    /// Full URI to blob in storage. Required.
    /// </summary>
    [Required]
    public required string BlobUri { get; init; }

    /// <summary>
    /// Blob container name. Default: "documents".
    /// </summary>
    public string ContainerName { get; init; } = "documents";

    /// <summary>
    /// Blob path within container. Format: {documentId}/{filename}.
    /// </summary>
    [Required]
    public required string BlobName { get; init; }

    /// <summary>
    /// Original filename. Required, max 255 chars.
    /// </summary>
    [Required]
    [MaxLength(255)]
    public required string Filename { get; init; }

    /// <summary>
    /// MIME type. Must be PDF or DOCX.
    /// </summary>
    [Required]
    [AllowedContentType]
    public required string ContentType { get; init; }

    /// <summary>
    /// File size in bytes. Max 52,428,800 (50MB).
    /// </summary>
    [Range(1, 52_428_800, ErrorMessage = "File size must be between 1 byte and 50MB")]
    public long FileSizeBytes { get; init; }

    /// <summary>
    /// SHA-256 hash of content. 64 hex chars.
    /// </summary>
    [StringLength(64, MinimumLength = 64)]
    public string? ContentHash { get; set; }

    /// <summary>
    /// Roles permitted to access. Required, min 1 role.
    /// </summary>
    [Required]
    [MinLength(1, ErrorMessage = "At least one role must be specified")]
    public required string[] AllowedRoles { get; init; }

    /// <summary>
    /// User ID of uploader. Required.
    /// </summary>
    [Required]
    public required string UploadedBy { get; init; }

    /// <summary>
    /// Upload timestamp. UTC.
    /// </summary>
    public DateTimeOffset UploadedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Validates the document metadata.
    /// </summary>
    public bool IsValid(out List<string> errors)
    {
        errors = [];

        if (string.IsNullOrWhiteSpace(DocumentId))
            errors.Add("DocumentId is required");

        if (string.IsNullOrWhiteSpace(Filename))
            errors.Add("Filename is required");
        else if (Filename.Length > 255)
            errors.Add("Filename must be 255 characters or less");
        else if (Filename.Contains("..") || Filename.Contains('/') || Filename.Contains('\\'))
            errors.Add("Filename contains invalid path characters");

        if (FileSizeBytes <= 0)
            errors.Add("FileSizeBytes must be greater than 0");
        else if (FileSizeBytes > 52_428_800)
            errors.Add("FileSizeBytes exceeds maximum of 50MB (52,428,800 bytes)");

        if (!IsValidContentType(ContentType))
            errors.Add("ContentType must be application/pdf or application/vnd.openxmlformats-officedocument.wordprocessingml.document");

        if (AllowedRoles == null || AllowedRoles.Length == 0)
            errors.Add("At least one role must be specified in AllowedRoles");

        if (string.IsNullOrWhiteSpace(UploadedBy))
            errors.Add("UploadedBy is required");

        return errors.Count == 0;
    }

    private static bool IsValidContentType(string? contentType) =>
        contentType is "application/pdf" or "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
}

/// <summary>
/// Validation attribute for allowed content types.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AllowedContentTypeAttribute : ValidationAttribute
{
    private static readonly string[] AllowedTypes =
    [
        "application/pdf",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    ];

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is string contentType && AllowedTypes.Contains(contentType))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult("ContentType must be PDF or DOCX MIME type");
    }
}
