using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Vecerdi.Extensions.UnityCore.AssetManagement;

/// <summary>
/// Reference-counted cache of loaded Unity objects. Construct one directly, or register it with
/// <c>AddAssetManager</c>; either way, call <c>RegisterDefaultLoaders()</c> (the registration does) to get the built-in
/// texture and sprite loaders. Whoever creates it owns it: dispose it to destroy every live asset, from any thread.
/// </summary>
public sealed class AssetManager : IAssetManager, IAssetManagerDiagnostics, IDisposable, IAsyncDisposable {
    private readonly object m_Gate = new();
    private bool m_Disposed;
    private readonly Dictionary<string, AssetEntry> m_Entries;
    private readonly Dictionary<(Type, Type), ILoaderAdapter> m_Loaders = new();
    private readonly ILogger<AssetManager> m_Logger;
    // Optional small delay before destroying zero-ref assets to avoid thrash.
    private readonly TimeSpan m_KeepAliveOnZeroRefs;

    /// <param name="options">Defaults when null.</param>
    /// <param name="logger">Logs nowhere when null. <c>Microsoft.Extensions.Logging.Abstractions</c> ships with Unity.</param>
    public AssetManager(AssetManagerOptions? options = null, ILogger<AssetManager>? logger = null) {
        options ??= new AssetManagerOptions();
        m_Entries = new Dictionary<string, AssetEntry>(options.InitialCapacity);
        m_KeepAliveOnZeroRefs = options.KeepAliveOnZeroRefs ?? TimeSpan.FromSeconds(1);
        m_Logger = logger ?? NullLogger<AssetManager>.Instance;
    }

    public void RegisterLoader<T, TKey>(IAssetLoader<T, TKey> loader) where T : Object where TKey : IAssetKey<T> {
        var key = (typeof(T), typeof(TKey));
        bool replaced;
        lock (m_Gate) {
            replaced = m_Loaders.ContainsKey(key);
            m_Loaders[key] = new LoaderAdapter<T, TKey>(loader);
        }

        if (replaced) {
            m_Logger.LogDebug("Replaced existing loader for result={ResultType} key={KeyType} with {LoaderType}", typeof(T).Name, typeof(TKey).Name, loader.GetType().Name);
        } else {
            m_Logger.LogDebug("Registered loader for result={ResultType} key={KeyType} loader={LoaderType}", typeof(T).Name, typeof(TKey).Name, loader.GetType().Name);
        }
    }

    public async UniTask<AssetHandle<T>> AcquireAsync<T>(IAssetKey<T> assetKey, CancellationToken cancellationToken = default) where T : Object {
        ArgumentNullException.ThrowIfNull(assetKey);
        ArgumentNullException.ThrowIfNull(assetKey.Id);

        var id = assetKey.Id;
        m_Logger.LogTrace("Acquire requested id={AssetId} resultType={ResultType} keyType={KeyType}", id, typeof(T).Name, assetKey.GetType().Name);
        AssetEntry entry;
        var startLoad = false;
        ILoaderAdapter? adapter = null;

        lock (m_Gate) {
            ObjectDisposedException.ThrowIf(m_Disposed, this);
            if (m_Entries.TryGetValue(id, out entry!)) {
                if (entry.AssetType != typeof(T)) {
                    throw new InvalidOperationException($"Asset id '{id}' is already registered as {entry.AssetType.Name}, not {typeof(T).Name}.");
                }

                // Cancel pending disposal if any.
                var hadPendingDispose = entry.DisposeCts != null;
                entry.DisposeCts?.Cancel();
                entry.DisposeCts?.Dispose();
                entry.DisposeCts = null;

                // Retain one user ref for this Acquire.
                Interlocked.Increment(ref entry.ReferenceCount);
                m_Logger.LogDebug("Acquire hit id={AssetId} refCount={RefCount} revivedPendingDispose={Revived}", id, entry.ReferenceCount, hadPendingDispose);
            } else {
                entry = new AssetEntry(id, typeof(T));
                m_Entries[id] = entry;

                // Retain user ref
                Interlocked.Increment(ref entry.ReferenceCount);

                // Lookup loader adapter
                if (!m_Loaders.TryGetValue((typeof(T), assetKey.GetType()), out adapter!)) {
                    Interlocked.Decrement(ref entry.ReferenceCount);
                    m_Entries.Remove(id);
                    m_Logger.LogWarning("No loader registered for result={ResultType} key={KeyType} id={AssetId}", typeof(T).Name, assetKey.GetType().Name, id);
                    throw new InvalidOperationException($"No loader registered for result={typeof(T).Name} key={assetKey.GetType().Name}.");
                }

                entry.LoadCts = new CancellationTokenSource();
                startLoad = true;
                m_Logger.LogDebug("Acquire miss id={AssetId} resultType={ResultType} keyType={KeyType} -> scheduling load", id, typeof(T).Name, assetKey.GetType().Name);
            }
        }

        if (startLoad) {
            // Kick loading outside lock.
            m_Logger.LogTrace("Load kick id={AssetId} adapter={Adapter}", id, adapter!.GetType().Name);
            LoadCoreAsync(entry, adapter, assetKey, entry.LoadCts!.Token).Forget();
        }

        // Await load completion (deduped) or react to cancellation.
        try {
            await entry.LoadTcs.Task.AttachExternalCancellation(cancellationToken);
        } catch (OperationCanceledException) {
            m_Logger.LogDebug("Acquire canceled id={AssetId}", id);
            // Balance our early RefCount++ if caller cancels or load fails.
            Release(entry);
            throw;
        } catch (Exception ex) {
            m_Logger.LogError(ex, "Acquire failed id={AssetId}", id);
            // Balance our early RefCount++ if caller cancels or load fails.
            Release(entry);
            throw;
        }

        // Success -> return handle tied to this entry.
        m_Logger.LogTrace("Acquire completed id={AssetId} refCount={RefCount}", id, entry.ReferenceCount);
        return new AssetHandle<T>(this, entry);
    }

    internal void Retain(AssetEntry entry) {
        // Called by handle.Clone/Retain. Also cancels pending disposal.
        lock (m_Gate) {
            ObjectDisposedException.ThrowIf(entry.Removed, entry);
            var hadPendingDispose = entry.DisposeCts != null;
            entry.DisposeCts?.Cancel();
            entry.DisposeCts?.Dispose();
            entry.DisposeCts = null;
            Interlocked.Increment(ref entry.ReferenceCount);
            m_Logger.LogTrace("Retain id={AssetId} refCount={RefCount} revivedPendingDispose={Revived}", entry.Id, entry.ReferenceCount, hadPendingDispose);
        }
    }

    /// <param name="keepAlive">False when the last reference was a disposed asset's dependency: nothing can revive
    /// the asset through it any more, so waiting out the keep-alive again would only hold its memory longer.</param>
    internal void Release(AssetEntry entry, bool keepAlive = true) {
        var newCount = Interlocked.Decrement(ref entry.ReferenceCount);
        m_Logger.LogTrace("Release id={AssetId} refCount={RefCount}", entry.Id, newCount);
        if (newCount < 0) {
            // Should never happen; debug aid.
            Interlocked.Exchange(ref entry.ReferenceCount, 0);
            m_Logger.LogError("Asset '{EntryId}' reference count went negative.", entry.Id);
            return;
        }

        if (newCount == 0) {
            ScheduleDelayedDispose(entry, keepAlive);
        }
    }

    private void ScheduleDelayedDispose(AssetEntry entry, bool keepAlive = true) {
        CancellationTokenSource? cts;
        lock (m_Gate) {
            if (entry.Removed) {
                m_Logger.LogTrace("ScheduleDispose skipped (removed) id={AssetId}", entry.Id);
                return; // already removed or disposing
            }

            if (entry.DisposeCts != null) {
                m_Logger.LogTrace("ScheduleDispose skipped (already scheduled) id={AssetId}", entry.Id);
                return; // already scheduled
            }

            cts = new CancellationTokenSource();
            entry.DisposeCts = cts;
        }

        m_Logger.LogDebug("Dispose scheduled id={AssetId} delayMs={Delay}", entry.Id, keepAlive ? (int)m_KeepAliveOnZeroRefs.TotalMilliseconds : 0);
        DelayedDisposeAsync(entry, cts, keepAlive).Forget();
    }

    private async UniTaskVoid DelayedDisposeAsync(AssetEntry assetEntry, CancellationTokenSource cts, bool keepAlive) {
        try {
            if (keepAlive) {
                await UniTask.Delay(m_KeepAliveOnZeroRefs, cancellationToken: cts.Token);
            }
        } catch (OperationCanceledException) {
            m_Logger.LogTrace("Dispose delay canceled (revived) id={AssetId}", assetEntry.Id);
            return; // revived
        } catch (Exception ex) {
            m_Logger.LogError(ex, "Unexpected error during delay before disposing asset '{EntryId}'.", assetEntry.Id);
            // If delay failed unexpectedly, proceed to dispose.
        }

        await DisposeEntryAsync(assetEntry, cts.Token);
    }

    private async UniTask DisposeEntryAsync(AssetEntry assetEntry, CancellationToken cancellationToken) {
        // Remove from dictionary first (so re-acquire makes a new entry). The asset and its dependencies are taken
        // under the same lock a finishing load stores them under: a load that completes after this point finds the
        // entry removed and destroys what it loaded itself (LoadCoreAsync).
        Object? obj;
        List<IAssetHandle>? dependencies;
        CancellationTokenSource? loadCts;
        lock (m_Gate) {
            if (assetEntry.Removed) {
                m_Logger.LogTrace("DisposeEntry: already removed id={AssetId}", assetEntry.Id);
                return;
            }

            if (assetEntry.ReferenceCount != 0) {
                // Revived.
                assetEntry.DisposeCts?.Dispose();
                assetEntry.DisposeCts = null;
                m_Logger.LogTrace("DisposeEntry: revived id={AssetId} refCount={RefCount}", assetEntry.Id, assetEntry.ReferenceCount);
                return;
            }

            assetEntry.Removed = true;
            m_Entries.Remove(assetEntry.Id);
            loadCts = assetEntry.LoadCts;
            obj = assetEntry.Asset;
            assetEntry.Asset = null;
            dependencies = assetEntry.Dependencies;
            assetEntry.Dependencies = null;
        }

        m_Logger.LogDebug("Disposing asset id={AssetId}", assetEntry.Id);
        CancelLoad(assetEntry.Id, loadCts);

        // The asset goes before its dependencies: a sprite never outlives its texture.
        if (obj != null) {
            try {
                await UniTask.SwitchToMainThread(cancellationToken);
                m_Logger.LogTrace("Destroying Unity object for id={AssetId} type={Type}", assetEntry.Id, obj.GetType().Name);
                obj.DestroyObject();
                m_Logger.LogTrace("Destroyed Unity object for id={AssetId}", assetEntry.Id);
            } catch (Exception ex) {
                m_Logger.LogError(ex, "Error destroying asset object for '{EntryId}'.", assetEntry.Id);
            }
        }

        DisposeDependencies(assetEntry.Id, dependencies, keepAlive: false);

        assetEntry.DisposeCts?.Dispose();
        assetEntry.DisposeCts = null;
        m_Logger.LogDebug("Disposed asset entry id={AssetId}", assetEntry.Id);
    }

    /// <param name="keepAlive">Whether a dependency of this manager whose last reference this was waits out the
    /// keep-alive. False for an asset disposed after its own keep-alive: it was the dependency's only way back.</param>
    private void DisposeDependencies(string id, List<IAssetHandle>? dependencies, bool keepAlive) {
        if (dependencies == null || dependencies.Count == 0) return;

        m_Logger.LogTrace("Disposing {DepCount} dependencies for id={AssetId}", dependencies.Count, id);
        for (var i = dependencies.Count - 1; i >= 0; i--) {
            try {
                if (!keepAlive && dependencies[i] is AssetHandle handle && ReferenceEquals(handle.AssetManager, this)) {
                    handle.DisposeWithoutKeepAlive();
                } else {
                    dependencies[i].Dispose();
                }
            } catch (Exception ex) {
                m_Logger.LogError(ex, "Error disposing dependency of asset '{EntryId}'.", id);
            }
        }

        dependencies.Clear();
    }

    private async UniTaskVoid LoadCoreAsync(AssetEntry assetEntry, ILoaderAdapter loaderAdapter, object key, CancellationToken cancellationToken) {
        var sw = Stopwatch.StartNew();
        m_Logger.LogDebug("Load start id={AssetId} resultType={ResultType} keyType={KeyType} loader={Loader}", assetEntry.Id, assetEntry.AssetType.Name, key.GetType().Name, loaderAdapter.GetType().Name);
        try {
            var (asset, dependencies) = await loaderAdapter.LoadUntypedAsync(this, key, cancellationToken);
            if (asset == null) {
                throw new InvalidOperationException($"Loader returned null asset for '{assetEntry.Id}'.");
            }

            bool orphaned;
            lock (m_Gate) {
                // Every reference was released and the keep-alive ran out while this was loading: the entry is gone
                // and nothing will ever dispose what it loaded, so it goes now.
                orphaned = assetEntry.Removed;
                if (!orphaned) {
                    assetEntry.Asset = asset;
                    assetEntry.Dependencies = dependencies;
                }
            }

            assetEntry.LoadTcs.TrySetResult(true);

            if (orphaned) {
                m_Logger.LogDebug("Load completed after its entry was disposed; destroying it id={AssetId}", assetEntry.Id);
                // Not cancellationToken: disposing the entry cancels it, and this cleanup has to run regardless.
                await UniTask.SwitchToMainThread(CancellationToken.None);
                asset.DestroyObject();
                DisposeDependencies(assetEntry.Id, dependencies, keepAlive: false);
                return;
            }

            // If we were released back to zero while loading, schedule disposal.
            lock (m_Gate) {
                if (assetEntry.ReferenceCount == 0) {
                    m_Logger.LogTrace("Load completed with zero refs; scheduling dispose id={AssetId}", assetEntry.Id);
                    ScheduleDelayedDispose(assetEntry);
                }
            }

            sw.Stop();
            m_Logger.LogDebug("Load success id={AssetId} elapsedMs={Elapsed} deps={DepCount} assetType={AssetType}", assetEntry.Id, (int)sw.Elapsed.TotalMilliseconds, dependencies.Count, asset.GetType().Name);
        } catch (OperationCanceledException oce) {
            Forget(assetEntry);
            assetEntry.LoadTcs.TrySetCanceled(oce.CancellationToken);
            sw.Stop();
            m_Logger.LogDebug("Load canceled id={AssetId} elapsedMs={Elapsed}", assetEntry.Id, (int)sw.Elapsed.TotalMilliseconds);
        } catch (Exception ex) {
            Forget(assetEntry);
            assetEntry.LoadTcs.TrySetException(ex);
            sw.Stop();
            m_Logger.LogError(ex, "Load failed id={AssetId} elapsedMs={Elapsed}", assetEntry.Id, (int)sw.Elapsed.TotalMilliseconds);
        } finally {
            CancellationTokenSource? loadCts;
            lock (m_Gate) {
                loadCts = assetEntry.LoadCts;
                assetEntry.LoadCts = null;
            }

            loadCts?.Dispose();
        }
    }

    // A load is shared by every acquire of its id, so no single caller's cancellation stops it: it is cancelled only
    // when its entry is disposed before it finished (every acquire gone and the keep-alive run out). A loader that
    // ignores the token still finishes, and LoadCoreAsync destroys what it loaded. The load ending can dispose the
    // source between taking it and cancelling it, which then means there is nothing left to cancel.
    private void CancelLoad(string id, CancellationTokenSource? loadCts) {
        if (loadCts == null) return;
        try {
            loadCts.Cancel();
            m_Logger.LogDebug("Cancelled the load of a disposed entry id={AssetId}", id);
        } catch (ObjectDisposedException) { } catch (Exception ex) {
            m_Logger.LogError(ex, "Error cancelling the load of '{EntryId}'.", id);
        }
    }

    // A failed load leaves nothing to keep alive: the next acquire of the id loads again instead of rethrowing for the
    // keep-alive. Removed before the waiters see the failure, so a waiter that retries gets a fresh entry.
    private void Forget(AssetEntry assetEntry) {
        lock (m_Gate) {
            if (assetEntry.Removed) return;
            assetEntry.Removed = true;
            if (m_Entries.TryGetValue(assetEntry.Id, out var current) && ReferenceEquals(current, assetEntry)) {
                m_Entries.Remove(assetEntry.Id);
            }

            assetEntry.DisposeCts?.Cancel();
            assetEntry.DisposeCts?.Dispose();
            assetEntry.DisposeCts = null;
        }
    }

    public bool TryGetReferenceCount(string id, out int referenceCount) {
        lock (m_Gate) {
            if (m_Entries.TryGetValue(id, out var entry)) {
                referenceCount = entry.ReferenceCount;
                m_Logger.LogTrace("TryGetReferenceCount hit id={AssetId} refCount={RefCount}", id, referenceCount);
                return true;
            }
        }

        referenceCount = 0;
        m_Logger.LogTrace("TryGetReferenceCount miss id={AssetId}", id);
        return false;
    }

    public void DumpState() {
        List<(string Id, string Type, int RefCount, bool Removed, bool Loaded, int DepCount, bool PendingDispose)> snapshot;
        lock (m_Gate) {
            snapshot = m_Entries.Values
                .Select(e => (
                    e.Id,
                    e.AssetType.Name,
                    e.ReferenceCount,
                    e.Removed,
                    e.Asset != null,
                    e.Dependencies?.Count ?? 0,
                    e.DisposeCts != null))
                .ToList();
        }

        m_Logger.LogDebug("AssetManager state: entries={Count}", snapshot.Count);
        foreach (var s in snapshot) {
            m_Logger.LogDebug(" - id={Id} type={Type} refs={Refs} loaded={Loaded} deps={Deps} pendingDispose={Pend} removed={Removed}", s.Id, s.Type, s.RefCount, s.Loaded, s.DepCount, s.PendingDispose, s.Removed);
        }
    }

    public ValueTask DisposeAsync() {
        Dispose();
        return default;
    }

    // Disposes every live entry regardless of its reference count. Never waits for the main thread: the caller may be
    // blocking it (the DI container's teardown waits on its own disposal there, and can resume off it after an earlier
    // asynchronous disposable), so objects are destroyed inline on the main thread and posted to it from anywhere else.
    public void Dispose() {
        List<AssetEntry> snapshot;
        lock (m_Gate) {
            m_Disposed = true;
            snapshot = new List<AssetEntry>(m_Entries.Values);
            m_Entries.Clear();
            foreach (var entry in snapshot) {
                entry.Removed = true;
                entry.DisposeCts?.Cancel();
                entry.DisposeCts?.Dispose();
                entry.DisposeCts = null;
            }
        }

        foreach (var entry in snapshot) {
            CancelLoad(entry.Id, entry.LoadCts);
        }

        m_Logger.LogDebug("AssetManager Dispose: disposing {Count} entries", snapshot.Count);

        var assets = new List<(string Id, Object Asset)>(snapshot.Count);
        foreach (var entry in snapshot) {
            DisposeDependencies(entry.Id, entry.Dependencies, keepAlive: true);
            entry.Dependencies = null;
            var asset = entry.Asset;
            entry.Asset = null;
            if (asset is not null) assets.Add((entry.Id, asset));
        }

        if (assets.Count == 0) {
            m_Logger.LogTrace("AssetManager Dispose completed");
        } else if (PlayerLoopHelper.IsMainThread) {
            DestroyAssets(assets);
        } else {
            m_Logger.LogDebug("AssetManager Dispose: posting {Count} asset destroys to the main thread", assets.Count);
            PlayerLoopHelper.AddContinuation(PlayerLoopTiming.Update, () => DestroyAssets(assets));
        }
    }

    private void DestroyAssets(List<(string Id, Object Asset)> assets) {
        foreach (var (id, asset) in assets) {
            try {
                asset.DestroyObject();
            } catch (Exception ex) {
                m_Logger.LogError(ex, "Error destroying asset object for '{EntryId}' during AssetManager.Dispose.", id);
            }
        }

        m_Logger.LogTrace("AssetManager Dispose completed ({Count} assets destroyed)", assets.Count);
    }

    internal sealed class AssetEntry(string id, Type type) {
        public readonly string Id = id;
        public readonly Type AssetType = type;

        public volatile Object? Asset;
        public List<IAssetHandle>? Dependencies;

        public int ReferenceCount; // user handles
        public readonly UniTaskCompletionSource<bool> LoadTcs = new();

        // Cancels the shared load; null once it has ended.
        public CancellationTokenSource? LoadCts;

        // Delayed disposal control
        public CancellationTokenSource? DisposeCts;

        // Marker for removal
        public volatile bool Removed;
    }
}
