// ErrorClassification - T101
// Error classification (transient vs permanent) per spec.md FR-021

namespace SSD.GenAI.DocumentIngestion.Infrastructure;

using Azure;
using SSD.GenAI.DocumentIngestion.Services;

/// <summary>
/// Classifies errors as transient or permanent for retry decisions.
/// Per spec.md FR-021: Automatic retry with exponential backoff for transient failures.
/// </summary>
public static class ErrorClassification
{
    /// <summary>
    /// Error classification result.
    /// </summary>
    public enum ErrorType
    {
        /// <summary>
        /// Transient error - can be retried.
        /// </summary>
        Transient,

        /// <summary>
        /// Permanent error - should not be retried.
        /// </summary>
        Permanent,

        /// <summary>
        /// Unknown error - treated as transient with limited retries.
        /// </summary>
        Unknown
    }

    /// <summary>
    /// Error classification details.
    /// </summary>
    public sealed class ClassificationResult
    {
        public required ErrorType Type { get; init; }
        public required string Category { get; init; }
        public required string Description { get; init; }
        public bool ShouldRetry => Type == ErrorType.Transient || (Type == ErrorType.Unknown);
        public int RecommendedMaxRetries => Type switch
        {
            ErrorType.Transient => 3,
            ErrorType.Unknown => 1,
            ErrorType.Permanent => 0,
            _ => 0
        };
    }

    /// <summary>
    /// Classifies an exception for retry decisions.
    /// </summary>
    public static ClassificationResult Classify(Exception exception)
    {
        return exception switch
        {
            // Azure SDK errors
            RequestFailedException azureEx => ClassifyAzureError(azureEx),

            // HTTP errors
            HttpRequestException httpEx => ClassifyHttpError(httpEx),

            // Document extraction errors
            DocumentExtractionException docEx => ClassifyDocumentError(docEx),

            // Timeout errors - always transient
            TimeoutException => new ClassificationResult
            {
                Type = ErrorType.Transient,
                Category = "Timeout",
                Description = "Operation timed out - will retry"
            },
            OperationCanceledException when !IsCancellationRequested(exception) => new ClassificationResult
            {
                Type = ErrorType.Transient,
                Category = "Timeout",
                Description = "Operation was cancelled due to timeout"
            },

            // Task cancelled by user - permanent
            OperationCanceledException => new ClassificationResult
            {
                Type = ErrorType.Permanent,
                Category = "Cancelled",
                Description = "Operation was cancelled by user"
            },

            // Argument/validation errors - permanent
            ArgumentException or ArgumentNullException or InvalidOperationException => new ClassificationResult
            {
                Type = ErrorType.Permanent,
                Category = "ValidationError",
                Description = $"Invalid input: {exception.Message}"
            },

            // Unknown errors - classify based on message patterns
            _ => ClassifyByMessage(exception)
        };
    }

    private static ClassificationResult ClassifyAzureError(RequestFailedException exception)
    {
        // Status code based classification
        return exception.Status switch
        {
            // Client errors (permanent)
            400 => new ClassificationResult
            {
                Type = ErrorType.Permanent,
                Category = "BadRequest",
                Description = "Invalid request format or parameters"
            },
            401 or 403 => new ClassificationResult
            {
                Type = ErrorType.Permanent,
                Category = "AuthenticationError",
                Description = "Authentication or authorization failed"
            },
            404 => new ClassificationResult
            {
                Type = ErrorType.Permanent,
                Category = "NotFound",
                Description = "Resource not found"
            },
            409 => new ClassificationResult
            {
                Type = ErrorType.Transient,
                Category = "Conflict",
                Description = "Resource conflict - may resolve with retry"
            },
            413 => new ClassificationResult
            {
                Type = ErrorType.Permanent,
                Category = "PayloadTooLarge",
                Description = "Request payload exceeds limits"
            },
            422 => new ClassificationResult
            {
                Type = ErrorType.Permanent,
                Category = "UnprocessableEntity",
                Description = "Request was well-formed but cannot be processed"
            },

            // Rate limiting (transient)
            429 => new ClassificationResult
            {
                Type = ErrorType.Transient,
                Category = "RateLimited",
                Description = "Request rate limit exceeded - will retry with backoff"
            },

            // Server errors (transient)
            >= 500 and < 600 => new ClassificationResult
            {
                Type = ErrorType.Transient,
                Category = "ServerError",
                Description = $"Server error (HTTP {exception.Status}) - will retry"
            },

            // Unknown status
            _ => new ClassificationResult
            {
                Type = ErrorType.Unknown,
                Category = "UnknownAzureError",
                Description = $"Unknown Azure error (HTTP {exception.Status})"
            }
        };
    }

    private static ClassificationResult ClassifyHttpError(HttpRequestException exception)
    {
        // Network errors are typically transient
        if (exception.Message.Contains("connection", StringComparison.OrdinalIgnoreCase) ||
            exception.Message.Contains("network", StringComparison.OrdinalIgnoreCase) ||
            exception.Message.Contains("socket", StringComparison.OrdinalIgnoreCase) ||
            exception.Message.Contains("dns", StringComparison.OrdinalIgnoreCase))
        {
            return new ClassificationResult
            {
                Type = ErrorType.Transient,
                Category = "NetworkError",
                Description = "Network connectivity issue - will retry"
            };
        }

        return new ClassificationResult
        {
            Type = ErrorType.Unknown,
            Category = "HttpError",
            Description = exception.Message
        };
    }

    private static ClassificationResult ClassifyDocumentError(DocumentExtractionException exception)
    {
        // Check for specific error patterns
        var message = exception.Message.ToLowerInvariant();

        if (message.Contains("password protected"))
        {
            return new ClassificationResult
            {
                Type = ErrorType.Permanent,
                Category = "PasswordProtected",
                Description = "Document is password protected"
            };
        }

        if (message.Contains("corrupted") || message.Contains("unsupported format"))
        {
            return new ClassificationResult
            {
                Type = ErrorType.Permanent,
                Category = "InvalidDocument",
                Description = "Document format is invalid or corrupted"
            };
        }

        // Other extraction errors may be transient (service issues)
        return new ClassificationResult
        {
            Type = ErrorType.Transient,
            Category = "ExtractionError",
            Description = "Document extraction failed - will retry"
        };
    }

    private static ClassificationResult ClassifyByMessage(Exception exception)
    {
        var message = exception.Message.ToLowerInvariant();

        // Transient patterns
        if (message.Contains("timeout") ||
            message.Contains("temporarily unavailable") ||
            message.Contains("service unavailable") ||
            message.Contains("try again") ||
            message.Contains("rate limit") ||
            message.Contains("throttl"))
        {
            return new ClassificationResult
            {
                Type = ErrorType.Transient,
                Category = "TransientError",
                Description = "Temporary error detected - will retry"
            };
        }

        // Permanent patterns
        if (message.Contains("invalid") ||
            message.Contains("not found") ||
            message.Contains("unauthorized") ||
            message.Contains("forbidden") ||
            message.Contains("not supported"))
        {
            return new ClassificationResult
            {
                Type = ErrorType.Permanent,
                Category = "PermanentError",
                Description = exception.Message
            };
        }

        return new ClassificationResult
        {
            Type = ErrorType.Unknown,
            Category = "UnknownError",
            Description = exception.Message
        };
    }

    private static bool IsCancellationRequested(Exception exception)
    {
        return exception is OperationCanceledException oce &&
               oce.CancellationToken.IsCancellationRequested;
    }
}
