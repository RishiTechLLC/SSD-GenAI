// RetryPolicies - T037
// Exponential backoff policies per plan.md retry requirements

namespace SSD.GenAI.DocumentIngestion.Infrastructure;

using Azure;
using Azure.Core;

/// <summary>
/// Retry policies for Azure service calls.
/// Per plan.md: 3 retries with exponential backoff.
/// </summary>
public static class RetryPolicies
{
    /// <summary>
    /// Default retry count for transient failures.
    /// </summary>
    public const int DefaultMaxRetries = 3;

    /// <summary>
    /// Initial delay for exponential backoff.
    /// </summary>
    public static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Maximum delay between retries.
    /// </summary>
    public static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets retry configuration for Azure SDK clients.
    /// Returns the max retries, initial delay, and max delay.
    /// </summary>
    public static (int MaxRetries, TimeSpan InitialDelay, TimeSpan MaxDelay) GetAzureRetryConfig() =>
        (DefaultMaxRetries, InitialDelay, MaxDelay);

    /// <summary>
    /// Executes an async operation with exponential backoff retry.
    /// </summary>
    public static async Task<T> ExecuteWithRetryAsync<T>(
        Func<Task<T>> operation,
        Func<Exception, bool>? shouldRetry = null,
        int maxRetries = DefaultMaxRetries,
        CancellationToken cancellationToken = default)
    {
        shouldRetry ??= IsTransientException;
        var delay = InitialDelay;

        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                return await operation().ConfigureAwait(false);
            }
            catch (Exception ex) when (attempt < maxRetries && shouldRetry(ex))
            {
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                delay = TimeSpan.FromTicks(Math.Min(delay.Ticks * 2, MaxDelay.Ticks));
            }
        }

        // This line should never be reached due to the exception handling above
        return await operation().ConfigureAwait(false);
    }

    /// <summary>
    /// Executes an async operation with exponential backoff retry.
    /// </summary>
    public static async Task ExecuteWithRetryAsync(
        Func<Task> operation,
        Func<Exception, bool>? shouldRetry = null,
        int maxRetries = DefaultMaxRetries,
        CancellationToken cancellationToken = default)
    {
        await ExecuteWithRetryAsync(
            async () =>
            {
                await operation().ConfigureAwait(false);
                return true;
            },
            shouldRetry,
            maxRetries,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Determines if an exception is transient and should be retried.
    /// </summary>
    public static bool IsTransientException(Exception ex)
    {
        return ex switch
        {
            RequestFailedException rfe => IsTransientStatusCode(rfe.Status),
            HttpRequestException => true,
            TaskCanceledException => false, // Don't retry cancellations
            TimeoutException => true,
            _ => false
        };
    }

    /// <summary>
    /// Determines if an HTTP status code indicates a transient failure.
    /// </summary>
    public static bool IsTransientStatusCode(int statusCode)
    {
        return statusCode switch
        {
            408 => true, // Request Timeout
            429 => true, // Too Many Requests
            >= 500 and < 600 => true, // Server errors
            _ => false
        };
    }
}
