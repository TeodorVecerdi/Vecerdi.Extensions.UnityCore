using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

namespace Vecerdi.Extensions.UnityCore.Tests.AssetManagement;

[TestFixture]
public sealed class AssetManagerConstructionTests {
    [Test]
    public void Constructor_WithoutDependencies_LoadsAndReleases() {
        // Arrange
        using var manager = new AssetManager();
        manager.RegisterDefaultLoaders();
        manager.RegisterLoader(new TextureLoader());
        // Act
        var acquire = manager.AcquireAsync(new TextureKey("standalone"), CancellationToken.None);
        // Assert
        Assert.That(acquire.Status, Is.EqualTo(UniTaskStatus.Succeeded));
        using var handle = acquire.GetAwaiter().GetResult();
        Assert.That(handle.Asset.name, Is.EqualTo("standalone"));
        Assert.That(manager.TryGetReferenceCount("standalone", out var references) && references == 1, Is.True);
    }

    [Test]
    public void AddAssetManager_WithoutLogging_RegistersOneSingletonWithOptionsApplied() {
        // Arrange
        var configured = TimeSpan.Zero;
        var services = new ServiceCollection();
        services.AddAssetManager(options => {
            options.KeepAliveOnZeroRefs = TimeSpan.FromMilliseconds(5);
            configured = options.KeepAliveOnZeroRefs.Value;
        }, assetManager => assetManager.RegisterLoader(new TextureLoader()));
        // Act - the registered factories are run directly, the first against a provider that has no logging
        using var assetManager = (AssetManager)CreateSingleton<IAssetManager>(services, new StubServiceProvider(null));
        var diagnostics = CreateSingleton<IAssetManagerDiagnostics>(services, new StubServiceProvider(assetManager));
        var acquire = assetManager.AcquireAsync(new TextureKey("registered"), CancellationToken.None);
        // Assert
        Assert.That(configured, Is.EqualTo(TimeSpan.FromMilliseconds(5)));
        Assert.That(diagnostics, Is.SameAs(assetManager));
        Assert.That(acquire.Status, Is.EqualTo(UniTaskStatus.Succeeded), "the configure callback's loader was registered");
        acquire.GetAwaiter().GetResult().Dispose();
    }

    [Test]
    public void AddAssetManager_CalledTwice_RegistersOneManager() {
        var services = new ServiceCollection();

        services.AddAssetManager();
        services.AddAssetManager();

        Assert.That(services.Count(descriptor => descriptor.ServiceType == typeof(IAssetManager)), Is.EqualTo(1));
        Assert.That(services.Count(descriptor => descriptor.ServiceType == typeof(IAssetManagerDiagnostics)), Is.EqualTo(1));
    }

    [Test]
    public void AcquireAsync_AfterDispose_ThrowsObjectDisposedException() {
        var manager = new AssetManager();
        manager.RegisterLoader(new TextureLoader());
        manager.Dispose();

        var acquire = manager.AcquireAsync(new TextureKey("late"), CancellationToken.None);

        Assert.That(acquire.Status, Is.EqualTo(UniTaskStatus.Faulted));
        Assert.Throws<ObjectDisposedException>(() => acquire.GetAwaiter().GetResult());
    }

    /// <summary>Runs the factory registered for <typeparamref name="T"/>, so the test needs no container.</summary>
    private static T CreateSingleton<T>(IServiceCollection services, IServiceProvider provider) where T : class {
        var descriptor = services.Single(candidate => candidate.ServiceType == typeof(T));
        Assert.That(descriptor.Lifetime, Is.EqualTo(ServiceLifetime.Singleton));
        Assert.That(descriptor.ImplementationFactory, Is.Not.Null);
        return (T)descriptor.ImplementationFactory!(provider);
    }

    /// <summary>Knows the asset manager it is given and no other service, logging included.</summary>
    private sealed class StubServiceProvider(IAssetManager? assetManager) : IServiceProvider {
        public object? GetService(Type serviceType) {
            return serviceType == typeof(IAssetManager) ? assetManager : null;
        }
    }

    private sealed record TextureKey(string Id) : IAssetKey<Texture2D>;

    private sealed class TextureLoader : IAssetLoader<Texture2D, TextureKey> {
        public UniTask<LoadResult<Texture2D>> LoadAsync(IAssetManager assetManager, TextureKey key, CancellationToken cancellationToken) {
            return UniTask.FromResult(LoadResult<Texture2D>.From(new Texture2D(2, 2) { name = key.Id }));
        }
    }
}
