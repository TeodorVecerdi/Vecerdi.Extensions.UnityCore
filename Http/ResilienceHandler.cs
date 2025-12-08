using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Timeout;
using Vecerdi.Extensions.UnityCore.Random;

namespace Vecerdi.Extensions.UnityCore.Http;

public sealed class ResilienceHandler : DelegatingHandler {
    private readonly ResilienceConfiguration m_Config;
    private readonly ILogger<ResilienceHandler> m_Logger;
    private readonly IAsyncPolicy<HttpResponseMessage> m_Policy;

    public ResilienceHandler(ResilienceConfiguration config, ILogger<ResilienceHandler> logger) {
        m_Config = config;
        m_Logger = logger;
        m_Policy = BuildResiliencePolicy();
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
        return await m_Policy.ExecuteAsync(async () => await base.SendAsync(request, cancellationToken));
    }

    private IAsyncPolicy<HttpResponseMessage> BuildResiliencePolicy() {
        var policies = new List<IAsyncPolicy<HttpResponseMessage>>();

        // Add timeout policy (innermost)
        if (m_Config.Timeout.Enabled) {
            var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(
                m_Config.Timeout.RequestTimeout,
                TimeoutStrategy.Optimistic,
                onTimeoutAsync: (_, timespan, _) => {
                    m_Logger.LogWarning("{ClientName}: Request timeout after {Duration}s", m_Config.ClientName, timespan.TotalSeconds);
                    return Task.CompletedTask;
                }
            );
            policies.Add(timeoutPolicy);
        }

        // Add retry policy
        if (m_Config.Retry.Enabled) {
            var retryPolicy = Policy
                .HandleResult<HttpResponseMessage>(ShouldRetry)
                .Or<HttpRequestException>()
                .Or<TaskCanceledException>()
                .Or<TimeoutRejectedException>()
                .WaitAndRetryAsync(
                    retryCount: m_Config.Retry.MaxRetries,
                    sleepDurationProvider: CalculateRetryDelay,
                    onRetry: (outcome, timespan, retryCount, _) => {
                        var reason = outcome.Exception?.GetType().Name ?? $"HTTP {(int?)outcome.Result?.StatusCode} {outcome.Result?.StatusCode}";
                        m_Logger.LogInformation("{ClientName}: Retry {RetryCount}/{MaxRetries} after {Duration}s due to {Reason}", m_Config.ClientName, retryCount, m_Config.Retry.MaxRetries, timespan.TotalSeconds, reason);
                    }
                );
            policies.Add(retryPolicy);
        }

        // Add circuit breaker policy (outermost)
        if (m_Config.CircuitBreaker.Enabled) {
            var circuitBreakerPolicy = Policy
                .HandleResult<HttpResponseMessage>(ShouldBreakCircuit)
                .Or<HttpRequestException>()
                .Or<TaskCanceledException>()
                .Or<TimeoutRejectedException>()
                .CircuitBreakerAsync(
                    handledEventsAllowedBeforeBreaking: m_Config.CircuitBreaker.FailureThreshold,
                    durationOfBreak: m_Config.CircuitBreaker.BreakDuration,
                    onBreak: (_, duration) => m_Logger.LogWarning("{ClientName}: Circuit Breaker opened for {Duration}s", m_Config.ClientName, duration.TotalSeconds),
                    onReset: () => m_Logger.LogInformation("{ClientName}: Circuit Breaker closed - service recovered", m_Config.ClientName),
                    onHalfOpen: () => m_Logger.LogInformation("{ClientName}: Circuit Breaker half-opened - testing service", m_Config.ClientName));
            policies.Add(circuitBreakerPolicy);
        }

        // If no policies are enabled, return a no-op policy
        if (policies.Count == 0) {
            return Policy.NoOpAsync<HttpResponseMessage>();
        }

        // Wrap policies: outermost to innermost
        return policies.Count == 1
            ? policies[0]
            : Policy.WrapAsync(policies.ToArray());
    }

    private TimeSpan CalculateRetryDelay(int retryAttempt) {
        var delay = m_Config.Retry.UseExponentialBackoff
            ? TimeSpan.FromMilliseconds(m_Config.Retry.BaseDelay.TotalMilliseconds * Math.Pow(2, retryAttempt - 1))
            : m_Config.Retry.BaseDelay;

        // Apply max delay cap
        if (delay > m_Config.Retry.MaxDelay)
            delay = m_Config.Retry.MaxDelay;

        // Apply jitter to prevent thundering herd
        if (m_Config.Retry.UseJitter) {
            var jitterMs = Rand.Range(0, (int)(delay.TotalMilliseconds * 0.1));
            delay = delay.Add(TimeSpan.FromMilliseconds(jitterMs));
        }

        return delay;
    }

    private static bool ShouldRetry(HttpResponseMessage response) {
        // Retry on server errors, timeouts, and rate limiting
        return (int)response.StatusCode >= 500
            || response.StatusCode == HttpStatusCode.RequestTimeout
            || response.StatusCode == HttpStatusCode.TooManyRequests;
    }

    private static bool ShouldBreakCircuit(HttpResponseMessage response) {
        // Break circuit on server errors (but not client errors like 404)
        return (int)response.StatusCode >= 500;
    }
}
