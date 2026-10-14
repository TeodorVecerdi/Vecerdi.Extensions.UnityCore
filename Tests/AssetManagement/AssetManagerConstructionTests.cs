using System;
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
    public void AddAssetManager_WithoutLogging_ResolvesOneInstanceWithOptionsApplied() {
        // Arrange
        var configured = TimeSpan.Zero;
        var services = new ServiceCollection();
        services.AddAssetManager(options => {
            options.KeepAliveOnZeroRefs = TimeSpan.FromMilliseconds(5);
            configured = options.KeepAliveOnZeroRefs.Value;
        }, assetManager => assetManager.RegisterLoader(new TextureLoader()));
        using var provider = services.BuildServiceProvider();
        // Act
        var assetManager = provider.GetRequiredService<IAssetManager>();
        var diagnostics = provider.GetRequiredService<IAssetManagerDiagnostics>();
        var acquire = assetManager.AcquireAsync(new TextureKey("registered"), CancellationToken.None);
        // Assert
        Assert.That(configured, Is.EqualTo(TimeSpan.FromMilliseconds(5)));
        Assert.That(diagnostics, Is.SameAs(assetManager));
        Assert.That(acquire.Status, Is.EqualTo(UniTaskStatus.Succeeded), "the configure callback's loader was registered");
        acquire.GetAwaiter().GetResult().Dispose();
    }

    private sealed record TextureKey(string Id) : IAssetKey<Texture2D>;

    private sealed class TextureLoader : IAssetLoader<Texture2D, TextureKey> {
        public UniTask<LoadResult<Texture2D>> LoadAsync(IAssetManager assetManager, TextureKey key, CancellationToken cancellationToken) {
            return UniTask.FromResult(LoadResult<Texture2D>.From(new Texture2D(2, 2) { name = key.Id }));
        }
    }
}
