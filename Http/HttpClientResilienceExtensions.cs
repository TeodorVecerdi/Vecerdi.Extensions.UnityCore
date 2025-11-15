using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Vecerdi.Extensions.UnityCore.Http;

public static class HttpClientResilienceExtensions {
    public static IHttpClientBuilder AddResilience(this IHttpClientBuilder builder, string clientName, Action<ResilienceConfiguration> configureResilience) {
        return builder.AddResilience(clientName, null, configureResilience);
    }

    public static IHttpClientBuilder AddResilience(this IHttpClientBuilder builder, string clientName, ResilienceConfiguration? config = null, Action<ResilienceConfiguration>? configureResilience = null) {
        config ??= ResiliencePresets.Default(clientName);
        configureResilience?.Invoke(config);
        return builder.AddHttpMessageHandler(services => {
            var logger = services.GetRequiredService<ILogger<ResilienceHandler>>();
            return new ResilienceHandler(config, logger);
        });
    }
}
