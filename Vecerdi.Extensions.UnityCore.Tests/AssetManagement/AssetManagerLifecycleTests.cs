using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

namespace Vecerdi.Extensions.UnityCore.Tests.AssetManagement;

/// <summary>
/// Reference counting, the keep-alive and its revival, load sharing and failure, and dependency release. Assets are
/// small in-memory textures; a gated loader controls when a load completes.
/// </summary>
[TestFixture]
public sealed class AssetManagerLifecycleTests {
    private static readonly TimeSpan s_KeepAlive = TimeSpan.FromMilliseconds(50);

    private AssetManager m_Manager = null!;
    private TextureLoader m_Loader = null!;

    [SetUp]
    public void SetUp() {
        m_Manager = new AssetManager(new AssetManagerOptions { KeepAliveOnZeroRefs = s_KeepAlive }, NullLogger<AssetManager>.Instance);
        m_Manager.RegisterDefaultLoaders();
        m_Loader = new TextureLoader();
        m_Manager.RegisterLoader(m_Loader);
    }

    [TearDown]
    public void TearDown() => m_Manager.Dispose();

    // ------------------------------------------------------------------ reference counting

    [Test]
    public void Acquire_TheSameKeyTwice_LoadsOnceAndCountsBothReferences() {
        // Act
        using var first = AcquireNow("shared");
        using var second = AcquireNow("shared");
        // Assert
        Assert.That(m_Loader.Loads, Is.EqualTo(1));
        Assert.That(second.Asset, Is.SameAs(first.Asset));
        Assert.That(ReferenceCount("shared"), Is.EqualTo(2));
    }

    [UnityTest]
    public IEnumerator Acquire_WhileTheFirstLoadIsRunning_SharesThatLoad() => UniTask.ToCoroutine(async () => {
        // Arrange
        var gate = m_Loader.Gate("slow");
        var first = m_Manager.AcquireAsync(new TextureKey("slow"), CancellationToken.None);
        var second = m_Manager.AcquireAsync(new TextureKey("slow"), CancellationToken.None);
        // Act
        gate.TrySetResult();
        using var firstHandle = await first;
        using var secondHandle = await second;
        // Assert
        Assert.That(m_Loader.Loads, Is.EqualTo(1));
        Assert.That(secondHandle.Asset, Is.SameAs(firstHandle.Asset));
        Assert.That(ReferenceCount("slow"), Is.EqualTo(2));
    });

    [Test]
    public void Clone_OutlivesTheOriginal() {
        // Arrange
        var original = AcquireNow("cloned");
        using var clone = original.Clone();
        // Act
        original.Dispose();
        // Assert
        Assert.That(ReferenceCount("cloned"), Is.EqualTo(1));
        Assert.That(clone.Asset != null, Is.True);
    }

    [Test]
    public void Dispose_Twice_ReleasesOnce() {
        // Arrange
        using var kept = AcquireNow("twice");
        var disposed = AcquireNow("twice");
        // Act
        disposed.Dispose();
        disposed.Dispose();
        // Assert
        Assert.That(ReferenceCount("twice"), Is.EqualTo(1));
    }

    [Test]
    public void Asset_AfterDispose_Throws() {
        // Arrange
        var handle = AcquireNow("gone");
        handle.Dispose();
        // Act + Assert
        Assert.Throws<ObjectDisposedException>(() => _ = handle.Asset);
        Assert.Throws<ObjectDisposedException>(() => handle.Clone());
    }

    [Test]
    public void Acquire_UnderAnotherAssetType_Throws() {
        // Arrange
        using var texture = AcquireNow("typed");
        // Act
        var acquire = m_Manager.AcquireAsync(new MaterialKey("typed"), CancellationToken.None);
        // Assert
        Assert.That(acquire.Status, Is.EqualTo(UniTaskStatus.Faulted));
        Assert.Throws<InvalidOperationException>(() => acquire.GetAwaiter().GetResult());
    }

    [Test]
    public void Acquire_WithoutALoader_ThrowsAndLeavesNoEntry() {
        // Act
        var acquire = m_Manager.AcquireAsync(new MaterialKey("unloadable"), CancellationToken.None);
        // Assert
        Assert.That(acquire.Status, Is.EqualTo(UniTaskStatus.Faulted));
        Assert.Throws<InvalidOperationException>(() => acquire.GetAwaiter().GetResult());
        Assert.That(m_Manager.TryGetReferenceCount("unloadable", out _), Is.False);
    }

    // ------------------------------------------------------------------ keep-alive

    [UnityTest]
    public IEnumerator Release_ToZero_KeepsTheAssetForTheKeepAliveThenDestroysIt() => UniTask.ToCoroutine(async () => {
        // Arrange
        var handle = AcquireNow("released");
        var texture = handle.Asset;
        // Act
        handle.Dispose();
        // Assert
        Assert.That(texture != null, Is.True, "destroyed before the keep-alive ran out");
        await WaitUntil(() => texture == null, "the texture after its keep-alive");
        Assert.That(m_Manager.TryGetReferenceCount("released", out _), Is.False, "the entry should be gone");
    });

    [UnityTest]
    public IEnumerator Acquire_WithinTheKeepAlive_RevivesTheAssetWithoutReloading() => UniTask.ToCoroutine(async () => {
        // Arrange
        var released = AcquireNow("revived");
        var texture = released.Asset;
        released.Dispose();
        // Act
        using var revived = AcquireNow("revived");
        await UniTask.Delay(s_KeepAlive * 4, DelayType.Realtime);
        // Assert
        Assert.That(revived.Asset, Is.SameAs(texture));
        Assert.That(texture != null, Is.True, "a revived asset must not be destroyed");
        Assert.That(m_Loader.Loads, Is.EqualTo(1));
    });

    [UnityTest]
    public IEnumerator Acquire_AfterTheKeepAlive_LoadsAgain() => UniTask.ToCoroutine(async () => {
        // Arrange
        var released = AcquireNow("reloaded");
        var texture = released.Asset;
        released.Dispose();
        await WaitUntil(() => texture == null, "the released texture");
        // Act
        using var reloaded = AcquireNow("reloaded");
        // Assert
        Assert.That(m_Loader.Loads, Is.EqualTo(2));
        Assert.That(reloaded.Asset != null, Is.True);
    });

    // ------------------------------------------------------------------ failed and abandoned loads

    [UnityTest]
    public IEnumerator Acquire_AfterAFailedLoad_LoadsAgainInsteadOfRethrowing() => UniTask.ToCoroutine(async () => {
        // Arrange
        m_Loader.FailNext("flaky");
        try {
            await m_Manager.AcquireAsync(new TextureKey("flaky"), CancellationToken.None);
            Assert.Fail("Expected the first load to fail.");
        } catch (InvalidOperationException) { }

        // Act: within what would have been the failed entry's keep-alive.
        using var retried = await m_Manager.AcquireAsync(new TextureKey("flaky"), CancellationToken.None);
        // Assert
        Assert.That(m_Loader.Loads, Is.EqualTo(2));
        Assert.That(retried.Asset != null, Is.True);
    });

    [UnityTest]
    public IEnumerator Acquire_CancelledWhileLoading_ReleasesItsReference() => UniTask.ToCoroutine(async () => {
        // Arrange
        var gate = m_Loader.Gate("cancelled");
        using var cancellation = new CancellationTokenSource();
        var acquire = m_Manager.AcquireAsync(new TextureKey("cancelled"), cancellation.Token);
        // Act
        cancellation.Cancel();
        try {
            await acquire;
            Assert.Fail("Expected the acquire to be cancelled.");
        } catch (OperationCanceledException) { }

        // Assert
        if (m_Manager.TryGetReferenceCount("cancelled", out var references)) {
            Assert.That(references, Is.EqualTo(0));
        }

        gate.TrySetResult();
        await WaitUntil(() => !m_Manager.TryGetReferenceCount("cancelled", out _), "the abandoned entry");
        await WaitUntil(() => m_Loader.Created("cancelled") is { } texture && texture == null, "the abandoned texture");
    });

    [UnityTest]
    public IEnumerator Load_ThatOutlivesItsAbandonedEntry_IsCancelled() => UniTask.ToCoroutine(async () => {
        // Arrange: the only acquire is cancelled, and the entry's keep-alive runs out while the load is still going.
        m_Loader.Gate("abandoned");
        using var cancellation = new CancellationTokenSource();
        var acquire = m_Manager.AcquireAsync(new TextureKey("abandoned"), cancellation.Token);
        // Act
        cancellation.Cancel();
        try {
            await acquire;
        } catch (OperationCanceledException) { }

        // Assert
        await WaitUntil(() => m_Loader.Cancelled.Contains("abandoned"), "the loader to see its token cancelled");
        Assert.That(m_Manager.TryGetReferenceCount("abandoned", out _), Is.False);
        Assert.That(m_Loader.Created("abandoned"), Is.Null, "a cancelled load should not have created anything");
    });

    [UnityTest]
    public IEnumerator Acquire_CancelledByOneCaller_LeavesTheSharedLoadRunning() => UniTask.ToCoroutine(async () => {
        // Arrange
        var gate = m_Loader.Gate("shared-load");
        using var cancellation = new CancellationTokenSource();
        var cancelled = m_Manager.AcquireAsync(new TextureKey("shared-load"), cancellation.Token);
        var kept = m_Manager.AcquireAsync(new TextureKey("shared-load"), CancellationToken.None);
        // Act
        cancellation.Cancel();
        try {
            await cancelled;
        } catch (OperationCanceledException) { }

        await UniTask.Delay(s_KeepAlive * 4, DelayType.Realtime);
        gate.TrySetResult();
        // Assert
        using var handle = await kept;
        Assert.That(handle.Asset != null, Is.True);
        Assert.That(m_Loader.Cancelled, Is.Empty);
    });

    [UnityTest]
    public IEnumerator Load_ThatIgnoresCancellationAndOutlivesItsEntry_DestroysWhatItLoaded() => UniTask.ToCoroutine(async () => {
        // Arrange: as above, with a loader that finishes anyway.
        var gate = m_Loader.Gate("orphan", honourCancellation: false);
        using var cancellation = new CancellationTokenSource();
        var acquire = m_Manager.AcquireAsync(new TextureKey("orphan"), cancellation.Token);
        cancellation.Cancel();
        try {
            await acquire;
        } catch (OperationCanceledException) { }

        await WaitUntil(() => !m_Manager.TryGetReferenceCount("orphan", out _), "the abandoned entry");
        // Act
        gate.TrySetResult();
        // Assert
        await WaitUntil(() => m_Loader.Created("orphan") is { } texture && texture == null, "the late texture");
    });

    // ------------------------------------------------------------------ dependencies

    [UnityTest]
    public IEnumerator Sprite_Released_FreesItsTextureWithIt() => UniTask.ToCoroutine(async () => {
        // Arrange
        Sprite sprite;
        Texture2D texture;
        using (var textureHandle = AcquireNow("sprite-only")) {
            texture = textureHandle.Asset;
            var spriteHandle = await textureHandle.CreateSpriteAsync(m_Manager, CancellationToken.None);
            sprite = spriteHandle.Asset;
            // Act: the sprite's dependency is now the texture's only reference.
            spriteHandle.Dispose();
        }

        // Assert
        await WaitUntil(() => sprite == null, "the sprite");
        Assert.That(texture == null, Is.True, "the texture should go with its sprite, not after a second keep-alive");
        Assert.That(m_Manager.TryGetReferenceCount("sprite-only", out _), Is.False);
    });

    [UnityTest]
    public IEnumerator Sprite_Released_KeepsATextureSomethingElseHolds() => UniTask.ToCoroutine(async () => {
        // Arrange
        using var textureHandle = AcquireNow("shared-texture");
        var spriteHandle = await textureHandle.CreateSpriteAsync(m_Manager, CancellationToken.None);
        var sprite = spriteHandle.Asset;
        // Act
        spriteHandle.Dispose();
        await WaitUntil(() => sprite == null, "the sprite");
        // Assert
        Assert.That(textureHandle.Asset != null, Is.True);
        Assert.That(ReferenceCount("shared-texture"), Is.EqualTo(1));
    });

    [UnityTest]
    public IEnumerator Texture_Released_StaysWhileItsSpriteLives() => UniTask.ToCoroutine(async () => {
        // Arrange
        var textureHandle = AcquireNow("held-by-sprite");
        var texture = textureHandle.Asset;
        using var spriteHandle = await textureHandle.CreateSpriteAsync(m_Manager, CancellationToken.None);
        // Act
        textureHandle.Dispose();
        await UniTask.Delay(s_KeepAlive * 4, DelayType.Realtime);
        // Assert
        Assert.That(texture != null, Is.True, "the sprite's dependency keeps the texture");
        Assert.That(spriteHandle.Asset.texture, Is.SameAs(texture));
    });

    // ------------------------------------------------------------------ helpers

    // The loader completes synchronously unless the id is gated, so the acquire does too.
    private AssetHandle<Texture2D> AcquireNow(string id) {
        var acquire = m_Manager.AcquireAsync(new TextureKey(id), CancellationToken.None);
        Assert.That(acquire.Status, Is.EqualTo(UniTaskStatus.Succeeded), $"acquiring '{id}' should complete at once");
        return acquire.GetAwaiter().GetResult();
    }

    private int ReferenceCount(string id) {
        Assert.That(m_Manager.TryGetReferenceCount(id, out var count), Is.True, $"no entry for '{id}'");
        return count;
    }

    private static async UniTask WaitUntil(Func<bool> condition, string what) {
        var deadline = Time.realtimeSinceStartup + 2f;
        while (!condition()) {
            if (Time.realtimeSinceStartup > deadline) Assert.Fail($"Timed out waiting for {what}.");
            await UniTask.Yield();
        }
    }

    private sealed record TextureKey(string Id) : IAssetKey<Texture2D>;

    private sealed record MaterialKey(string Id) : IAssetKey<Material>;

    private sealed class TextureLoader : IAssetLoader<Texture2D, TextureKey> {
        private readonly Dictionary<string, UniTaskCompletionSource> m_Gates = new();
        private readonly Dictionary<string, Texture2D> m_Created = new();
        private readonly HashSet<string> m_FailNext = new();

        public int Loads { get; private set; }

        public HashSet<string> Cancelled { get; } = new();

        /// <summary>Holds the id's next load until the returned source completes; with <paramref name="honourCancellation"/>
        /// the load stops when its token is cancelled, as the built-in loaders do.</summary>
        public UniTaskCompletionSource Gate(string id, bool honourCancellation = true) {
            if (!honourCancellation) m_IgnoresCancellation.Add(id);
            return m_Gates[id] = new UniTaskCompletionSource();
        }

        private readonly HashSet<string> m_IgnoresCancellation = new();

        public void FailNext(string id) => m_FailNext.Add(id);

        /// <summary>The last texture loaded for the id; Unity-null once destroyed.</summary>
        public Texture2D? Created(string id) => m_Created.GetValueOrDefault(id);

        public async UniTask<LoadResult<Texture2D>> LoadAsync(IAssetManager assetManager, TextureKey key, CancellationToken cancellationToken) {
            Loads++;
            if (m_FailNext.Remove(key.Id)) throw new InvalidOperationException($"Load of '{key.Id}' failed.");
            if (m_Gates.Remove(key.Id, out var gate)) {
                if (m_IgnoresCancellation.Remove(key.Id)) {
                    await gate.Task;
                } else {
                    try {
                        await gate.Task.AttachExternalCancellation(cancellationToken);
                    } catch (OperationCanceledException) {
                        Cancelled.Add(key.Id);
                        throw;
                    }
                }
            }

            var texture = new Texture2D(2, 2) { name = key.Id };
            m_Created[key.Id] = texture;
            return LoadResult<Texture2D>.From(texture);
        }
    }
}
