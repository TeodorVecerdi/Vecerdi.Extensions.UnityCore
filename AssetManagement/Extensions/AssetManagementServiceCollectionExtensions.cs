using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

// Uses only Microsoft.Extensions.DependencyInjection.Abstractions and Logging.Abstractions, which Unity ships in its
// BCL extensions (6000.6+): registering the asset manager needs no NuGet package.
public static class AssetManagementServiceCollectionExtensions {
    /// <summary>
    /// Registers a singleton <see cref="IAssetManager"/> (also resolvable as <see cref="IAssetManagerDiagnostics"/>)
    /// with the built-in loaders. <paramref name="configureOptions"/> sets <see cref="AssetManagerOptions"/>, e.g. by
    /// binding a configuration section; <paramref name="configure"/> registers further loaders. An
    /// <c>ILogger&lt;AssetManager&gt;</c> is used if the container has logging, and the container disposes the manager.
    /// Does nothing for a service that is already registered, so a second call adds no second manager.
    /// </summary>
    public static IServiceCollection AddAssetManager(this IServiceCollection services, Action<AssetManagerOptions>? configureOptions = null, Action<IAssetManager>? configure = null) {
        services.TryAddSingleton<IAssetManager>(sp => {
            var options = new AssetManagerOptions();
            configureOptions?.Invoke(options);

            var assetManager = new AssetManager(options, sp.GetService<ILogger<AssetManager>>());
            assetManager.RegisterDefaultLoaders();
            configure?.Invoke(assetManager);

            return assetManager;
        });

        services.TryAddSingleton<IAssetManagerDiagnostics>(sp => {
            var assetManager = sp.GetRequiredService<IAssetManager>();
            if (assetManager is IAssetManagerDiagnostics diagnostics)
                return diagnostics;
            throw new InvalidCastException("The registered IAssetManager does not implement IAssetManagerDiagnostics.");
        });

        return services;
    }
}
