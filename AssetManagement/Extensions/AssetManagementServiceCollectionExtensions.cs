using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

public static class AssetManagementServiceCollectionExtensions {
    public static IServiceCollection AddAssetManager(this IServiceCollection services, IConfiguration configuration, Action<IAssetManager>? configure = null) {
        services.Configure<AssetManagerOptions>(configuration.GetSection("AssetManager"));
        services.AddSingleton<IAssetManager>(sp => {
            var options = sp.GetRequiredService<IOptions<AssetManagerOptions>>().Value;
            var logger = sp.GetRequiredService<ILogger<AssetManager>>();

            var assetManager = new AssetManager(options, logger);
            assetManager.RegisterLoaders();
            configure?.Invoke(assetManager);

            return assetManager;
        });

        services.AddSingleton<IAssetManagerDiagnostics>(sp => {
            var assetManager = sp.GetRequiredService<IAssetManager>();
            if (assetManager is IAssetManagerDiagnostics diagnostics)
                return diagnostics;
            throw new InvalidCastException("The registered IAssetManager does not implement IAssetManagerDiagnostics.");
        });

        return services;
    }
}
