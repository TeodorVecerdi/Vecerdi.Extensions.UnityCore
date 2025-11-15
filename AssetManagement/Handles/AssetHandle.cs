using System.Reflection;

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

    private static AssetHandle CreateHandle(AssetManager assetManager, AssetManager.AssetEntry assetEntry) {
        var assetType = assetEntry.AssetType;
        var ctor = typeof(AssetHandle<>)
            .MakeGenericType(assetType)
            .GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, [typeof(AssetManager), typeof(AssetManager.AssetEntry)], null);
        return (AssetHandle)ctor!.Invoke([assetManager, assetEntry]);
    }

    protected virtual void ThrowIfDisposed() {
        if (IsDisposed) {
            throw new ObjectDisposedException($"AssetHandle for {Id}");
        }
    }
}
