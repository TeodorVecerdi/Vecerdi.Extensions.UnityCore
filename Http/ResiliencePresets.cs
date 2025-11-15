namespace Vecerdi.Extensions.UnityCore.Http;

public static class ResiliencePresets {
    public static ResilienceConfiguration Default(string clientName) => new() {
        ClientName = clientName,
        Retry = new RetryConfiguration {
            Enabled = true,
            MaxRetries = 3,
            BaseDelay = TimeSpan.FromSeconds(1),
            UseExponentialBackoff = true,
            UseJitter = true,
        },
        CircuitBreaker = new CircuitBreakerConfiguration {
            Enabled = true,
            FailureThreshold = 5,
            BreakDuration = TimeSpan.FromMinutes(1),
        },
        Timeout = new TimeoutConfiguration {
            Enabled = true,
            RequestTimeout = TimeSpan.FromSeconds(30),
        },
    };

    public static ResilienceConfiguration Aggressive(string clientName) => new() {
        ClientName = clientName,
        Retry = new RetryConfiguration {
            Enabled = true,
            MaxRetries = 5,
            BaseDelay = TimeSpan.FromMilliseconds(500),
            UseExponentialBackoff = true,
            UseJitter = true,
        },
        CircuitBreaker = new CircuitBreakerConfiguration {
            Enabled = true,
            FailureThreshold = 3,
            BreakDuration = TimeSpan.FromSeconds(30),
        },
        Timeout = new TimeoutConfiguration {
            Enabled = true,
            RequestTimeout = TimeSpan.FromSeconds(15),
        },
    };

    public static ResilienceConfiguration Conservative(string clientName) => new() {
        ClientName = clientName,
        Retry = new RetryConfiguration {
            Enabled = true,
            MaxRetries = 2,
            BaseDelay = TimeSpan.FromSeconds(2),
            UseExponentialBackoff = false,
            UseJitter = false,
        },
        CircuitBreaker = new CircuitBreakerConfiguration {
            Enabled = true,
            FailureThreshold = 10,
            BreakDuration = TimeSpan.FromMinutes(5),
        },
        Timeout = new TimeoutConfiguration {
            Enabled = true,
            RequestTimeout = TimeSpan.FromMinutes(1),
        },
    };

    public static ResilienceConfiguration NoCircuitBreaker(string clientName) => new() {
        ClientName = clientName,
        Retry = new RetryConfiguration {
            Enabled = true,
            MaxRetries = 3,
            BaseDelay = TimeSpan.FromSeconds(1),
            UseExponentialBackoff = true,
            UseJitter = true,
        },
        CircuitBreaker = new CircuitBreakerConfiguration { Enabled = false },
        Timeout = new TimeoutConfiguration {
            Enabled = true,
            RequestTimeout = TimeSpan.FromSeconds(30),
        },
    };

    public static ResilienceConfiguration FastFail(string clientName) => new() {
        ClientName = clientName,
        Retry = new RetryConfiguration { Enabled = false },
        CircuitBreaker = new CircuitBreakerConfiguration { Enabled = false },
        Timeout = new TimeoutConfiguration {
            Enabled = true,
            RequestTimeout = TimeSpan.FromSeconds(5),
        },
    };
}
