// BlobTriggerFunction - T066, T103 (input validation)
// Triggers orchestration on blob upload per data-model.md Document blob metadata

namespace SSD.GenAI.DocumentIngestion.Functions;

using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Infrastructure;
using SSD.GenAI.DocumentIngestion.Models;
using SSD.GenAI.DocumentIngestion.Orchestrations;

/// <summary>
/// Blob trigger function for document uploads.
/// Per data-model.md Document blob metadata.
/// </summary>
public sealed class BlobTriggerFunction
{
    // T103: Maximum file size per data-model.md Document Upload validation (50MB)
    private const long MaxFileSizeBytes = 52_428_800;

    // T103: Allowed content types per data-model.md
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    };

    private readonly IConfiguration _configuration;
    private readonly ILogger<BlobTriggerFunction> _logger;

    public BlobTriggerFunction(IConfiguration configuration, ILogger<BlobTriggerFunction> logger)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function(nameof(BlobTriggerFunction))]
    public async Task Run(
        [BlobTrigger("documents/{name}", Connection = "AzureWebJobsStorage")] Stream blob,
        string name,
        IDictionary<string, string> metadata,
        [DurableClient] DurableTaskClient durableClient,
        CancellationToken cancellationToken)
    {
        using var logScope = TelemetryConfiguration.CreateLoggingScope(_logger, name);

        _logger.LogInformation("Processing blob upload: {BlobName}", name);

        // T103: Validate file size
        if (blob.Length > MaxFileSizeBytes)
        {
            _logger.LogWarning(
                "File size {FileSize} exceeds maximum allowed size {MaxSize} for blob {BlobName}",
                blob.Length,
                MaxFileSizeBytes,
                name);
            return;
        }

        // T103: Validate file extension before extracting metadata
        var extension = Path.GetExtension(name).ToLowerInvariant();
        if (extension != ".pdf" && extension != ".docx")
        {
            _logger.LogWarning(
                "Unsupported file extension {Extension} for blob {BlobName}",
                extension,
                name);
            return;
        }

        // Extract metadata per data-model.md
        if (!TryExtractMetadata(name, metadata, out var documentMetadata))
        {
            _logger.LogWarning(
                "Invalid or missing metadata for blob {BlobName}, skipping",
                name);
            return;
        }

        // T103: Validate content type
        if (!AllowedContentTypes.Contains(documentMetadata.ContentType))
        {
            _logger.LogWarning(
                "Invalid content type {ContentType} for blob {BlobName}",
                documentMetadata.ContentType,
                name);
            return;
        }

        // Validate metadata using IsValid method
        if (!documentMetadata.IsValid(out var validationErrors))
        {
            _logger.LogWarning(
                "Validation failed for blob {BlobName}: {Errors}",
                name,
                string.Join(", ", validationErrors));
            return;
        }

        // Get index version from configuration
        var indexVersion = _configuration["Search:IndexVersion"] ?? "v1";

        // Start orchestration
        var input = new OrchestrationInput
        {
            DocumentId = documentMetadata.DocumentId,
            ContainerName = "documents",
            BlobName = name,
            Filename = documentMetadata.Filename,
            IndexVersion = indexVersion,
            Metadata = documentMetadata
        };

        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(DocumentProcessingOrchestration),
            input);

        _logger.LogInformation(
            "Started orchestration {InstanceId} for document {DocumentId}",
            instanceId,
            documentMetadata.DocumentId);
    }

    private bool TryExtractMetadata(
        string blobName,
        IDictionary<string, string> blobMetadata,
        out DocumentMetadata metadata)
    {
        metadata = null!;

        // Required metadata fields per data-model.md
        if (!blobMetadata.TryGetValue("documentId", out var documentId) || string.IsNullOrEmpty(documentId))
        {
            _logger.LogWarning("Missing documentId metadata for blob {BlobName}", blobName);
            return false;
        }

        if (!blobMetadata.TryGetValue("allowedRoles", out var allowedRolesStr) || string.IsNullOrEmpty(allowedRolesStr))
        {
            _logger.LogWarning("Missing allowedRoles metadata for blob {BlobName}", blobName);
            return false;
        }

        if (!blobMetadata.TryGetValue("uploadedBy", out var uploadedBy) || string.IsNullOrEmpty(uploadedBy))
        {
            _logger.LogWarning("Missing uploadedBy metadata for blob {BlobName}", blobName);
            return false;
        }

        // Parse allowed roles (comma-separated)
        var allowedRoles = allowedRolesStr.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        // Extract filename from blob name (format: {documentId}/{filename})
        var filename = blobName.Contains('/') ? blobName[(blobName.LastIndexOf('/') + 1)..] : blobName;

        // Determine content type from extension
        var contentType = GetContentType(filename);
        if (contentType == null)
        {
            _logger.LogWarning("Unsupported file type for blob {BlobName}", blobName);
            return false;
        }

        // Get file size from metadata if available, or estimate
        var fileSizeBytes = 0L;
        if (blobMetadata.TryGetValue("fileSizeBytes", out var sizeStr) && long.TryParse(sizeStr, out var size))
        {
            fileSizeBytes = size;
        }

        metadata = new DocumentMetadata
        {
            DocumentId = documentId,
            BlobUri = $"documents/{blobName}",
            BlobName = blobName,
            Filename = filename,
            ContentType = contentType,
            FileSizeBytes = fileSizeBytes,
            AllowedRoles = allowedRoles,
            UploadedBy = uploadedBy
        };

        return true;
    }

    private static string? GetContentType(string filename)
    {
        var extension = Path.GetExtension(filename).ToLowerInvariant();
        return extension switch
        {
            ".pdf" => "application/pdf",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            _ => null
        };
    }
}
