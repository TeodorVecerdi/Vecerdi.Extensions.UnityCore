namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public abstract class AssetHandle : IAssetHandle {
    internal readonly AssetManager AssetManager;
    internal readonly AssetManager.AssetEntry AssetEntry;
    private int m_Disposed; // 0 = no, 1 = yes

    internal AssetHandle(AssetManager assetManager, AssetManager.AssetEntry assetEntry) {
        AssetManager = assetManager;
        AssetEntry = assetEntry;
    }

    public string Id => AssetEntry.Id;
    public Type AssetType => AssetEntry.AssetType;
    public bool IsDisposed => Interlocked.CompareExchange(ref m_Disposed, 0, 0) == 1;
    public virtual Object? UntypedAsset => IsDisposed ? null : AssetEntry.Asset;

    IAssetHandle IAssetHandle.Clone() => CloneInterface();
    protected abstract IAssetHandle CloneInterface();

    public void Dispose() {
        if (Interlocked.Exchange(ref m_Disposed, 1) == 1)
            return;
        AssetManager.Release(AssetEntry);
    }

    /// <summary>Releases the handle as the dependency of an asset its manager just disposed: if this was the last
    /// reference, the asset goes without waiting out the keep-alive.</summary>
    internal void DisposeWithoutKeepAlive() {
        if (Interlocked.Exchange(ref m_Disposed, 1) == 1)
            return;
        AssetManager.Release(AssetEntry, keepAlive: false);
    }

    protected virtual void ThrowIfDisposed() {
#pragma warning disable CA1513
        if (IsDisposed) {
            throw new ObjectDisposedException($"AssetHandle for {Id}");
        }
#pragma warning restore CA1513
    }
}
