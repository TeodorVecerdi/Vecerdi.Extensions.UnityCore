namespace Vecerdi.Extensions.UnityCore.Http;

public sealed class ResilienceConfiguration {
    public RetryConfiguration Retry { get; set; } = new();
    public CircuitBreakerConfiguration CircuitBreaker { get; set; } = new();
    public TimeoutConfiguration Timeout { get; set; } = new();
    public required string ClientName { get; set; }
}

public sealed class RetryConfiguration {
    public bool Enabled { get; set; } = true;
    public int MaxRetries { get; set; } = 3;
    public TimeSpan BaseDelay { get; set; } = TimeSpan.FromSeconds(1);
    public TimeSpan MaxDelay { get; set; } = TimeSpan.FromSeconds(30);
    public bool UseExponentialBackoff { get; set; } = true;
    public bool UseJitter { get; set; } = true;
}

public sealed class CircuitBreakerConfiguration {
    public bool Enabled { get; set; } = true;
    public int FailureThreshold { get; set; } = 5;
    public TimeSpan BreakDuration { get; set; } = TimeSpan.FromMinutes(1);
}

public sealed class TimeoutConfiguration {
    public bool Enabled { get; set; } = true;
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(30);
}
