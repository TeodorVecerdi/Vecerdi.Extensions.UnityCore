using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Vecerdi.Extensions.UnityCore.AssetManagement;

namespace Vecerdi.Extensions.UnityCore.Tests.AssetManagement;

[TestFixture]
public sealed class AssetManagerDisposeTests {
    [Test]
    public void Dispose_OnTheMainThread_DestroysLiveAssets() {
        // Arrange
        var manager = CreateManager();
        var texture = Acquire(manager, "live").Asset;
        // Act
        manager.Dispose();
        // Assert
        Assert.That(texture == null, Is.True, "the texture should have been destroyed");
    }

    [Test]
    public void DisposeAsync_OnTheMainThread_DestroysLiveAssets() {
        // Arrange
        var manager = CreateManager();
        var texture = Acquire(manager, "live").Asset;
        // Act
        var pending = manager.DisposeAsync();
        // Assert
        Assert.That(pending.IsCompleted, Is.True, "disposal must not wait for anything");
        Assert.That(texture == null, Is.True, "the texture should have been destroyed");
    }

    [UnityTest]
    public IEnumerator Dispose_OffTheMainThread_ReturnsWhileTheMainThreadIsBlocked_ThenDestroys() {
        // Arrange
        var manager = CreateManager();
        var texture = Acquire(manager, "posted").Asset;

        // Act: the main thread blocks on the disposal, as the DI container's teardown does.
        var returned = Task.Run(manager.Dispose).Wait(TimeSpan.FromSeconds(5));

        // Assert
        Assert.That(returned, Is.True, "Dispose waited for the blocked main thread");
        for (var frame = 0; frame < 10 && texture != null; frame++) {
            yield return null;
        }

        Assert.That(texture == null, Is.True, "the posted destroy should have run on the main thread");
    }

    private static AssetManager CreateManager() {
        var manager = new AssetManager(new AssetManagerOptions(), NullLogger<AssetManager>.Instance);
        manager.RegisterLoader(new TextureLoader());
        return manager;
    }

    // The loader completes synchronously, so the acquire does too.
    private static AssetHandle<Texture2D> Acquire(AssetManager manager, string id) {
        var acquire = manager.AcquireAsync(new TextureKey(id), CancellationToken.None);
        Assert.That(acquire.Status, Is.EqualTo(UniTaskStatus.Succeeded));
        return acquire.GetAwaiter().GetResult();
    }

    private sealed record TextureKey(string Id) : IAssetKey<Texture2D>;

    private sealed class TextureLoader : IAssetLoader<Texture2D, TextureKey> {
        public UniTask<LoadResult<Texture2D>> LoadAsync(IAssetManager assetManager, TextureKey key, CancellationToken cancellationToken) {
            return UniTask.FromResult(LoadResult<Texture2D>.From(new Texture2D(2, 2) { name = key.Id }));
        }
    }
}
