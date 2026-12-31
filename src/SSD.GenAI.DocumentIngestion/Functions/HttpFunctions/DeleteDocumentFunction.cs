// DeleteDocumentFunction - T079
// HTTP function for DELETE /api/documents/{id} per contracts/api-endpoints.md

namespace SSD.GenAI.DocumentIngestion.Functions.HttpFunctions;

using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;
using SSD.GenAI.DocumentIngestion.Contracts.ApiContracts;
using SSD.GenAI.DocumentIngestion.Orchestrations;

/// <summary>
/// HTTP function for document deletion endpoint.
/// Per contracts/api-endpoints.md DELETE /documents/{documentId}.
/// </summary>
public sealed class DeleteDocumentFunction
{
    private readonly BlobServiceClient _blobClient;
    private readonly ILogger<DeleteDocumentFunction> _logger;

    public DeleteDocumentFunction(BlobServiceClient blobClient, ILogger<DeleteDocumentFunction> logger)
    {
        _blobClient = blobClient ?? throw new ArgumentNullException(nameof(blobClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [Function("DeleteDocument")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "documents/{documentId}")] HttpRequest req,
        [DurableClient] DurableTaskClient durableClient,
        string documentId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Delete request for document {DocumentId}", documentId);

        if (string.IsNullOrEmpty(documentId))
        {
            return new BadRequestObjectResult(ErrorResponse.ValidationError("Document ID is required"));
        }

        try
        {
            // Find the blob to get metadata
            var containerClient = _blobClient.GetBlobContainerClient("documents");
            var blobName = await FindBlobAsync(containerClient, documentId, cancellationToken);

            if (blobName == null)
            {
                return new NotFoundObjectResult(ErrorResponse.NotFound("Document", documentId));
            }

            // Get content hash from blob metadata for idempotency cleanup
            var blobClient = containerClient.GetBlobClient(blobName);
            var properties = await blobClient.GetPropertiesAsync(cancellationToken: cancellationToken);
            properties.Value.Metadata.TryGetValue("contentHash", out var contentHash);

            // Start deletion orchestration
            var input = new DeletionInput
            {
                DocumentId = documentId,
                ContainerName = "documents",
                BlobName = blobName,
                ContentHash = contentHash,
                ChunkCount = 0 // Will be determined during deletion
            };

            var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
                nameof(DocumentDeletionOrchestration),
                input);

            _logger.LogInformation(
                "Started deletion orchestration {InstanceId} for document {DocumentId}",
                instanceId,
                documentId);

            var response = new DeleteDocumentResponse
            {
                JobId = instanceId,
                DocumentId = documentId,
                Status = "Accepted",
                Message = "Document deletion initiated"
            };

            return new AcceptedResult($"/api/jobs/{instanceId}", response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting document {DocumentId}", documentId);
            return new ObjectResult(ErrorResponse.InternalError(req.HttpContext.TraceIdentifier))
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };
        }
    }

    private static async Task<string?> FindBlobAsync(
        Azure.Storage.Blobs.BlobContainerClient containerClient,
        string documentId,
        CancellationToken cancellationToken)
    {
        // Blobs are stored as {documentId}/{filename}
        var prefix = $"{documentId}/";

        await foreach (var blobItem in containerClient.GetBlobsAsync(prefix: prefix, cancellationToken: cancellationToken))
        {
            return blobItem.Name;
        }

        return null;
    }
}
