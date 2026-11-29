namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public sealed class AssetHandle<T> : AssetHandle, IEquatable<AssetHandle<T>> where T : Object {
    internal AssetHandle(AssetManager assetManager, AssetManager.AssetEntry assetEntry)
        : base(assetManager, assetEntry) { }

    public T Asset {
        get {
            ThrowIfDisposed();
            return (T)AssetEntry.Asset!;
        }
    }

    public AssetHandle<T> Clone() {
        ThrowIfDisposed();
        AssetManager.Retain(AssetEntry);
        return new AssetHandle<T>(AssetManager, AssetEntry);
    }

    protected override IAssetHandle CloneInterface() => Clone();

    public override bool Equals(object? obj) {
        return obj is AssetHandle<T> other && Equals(other);
    }

    public bool Equals(AssetHandle<T>? other) {
        if (other is null)
            return false;
        if (ReferenceEquals(this, other))
            return true;
        return ReferenceEquals(AssetEntry, other.AssetEntry);
    }

    public override int GetHashCode() {
        return AssetEntry.GetHashCode();
    }

    public static bool operator ==(AssetHandle<T>? left, AssetHandle<T>? right) {
        return Equals(left, right);
    }

    public static bool operator !=(AssetHandle<T>? left, AssetHandle<T>? right) {
        return !Equals(left, right);
    }

    protected override void ThrowIfDisposed() {
#pragma warning disable CA1513
        if (IsDisposed) {
            throw new ObjectDisposedException($"AssetHandle<{typeof(T).Name}> for {Id}");
        }
#pragma warning restore CA1513
    }
}
