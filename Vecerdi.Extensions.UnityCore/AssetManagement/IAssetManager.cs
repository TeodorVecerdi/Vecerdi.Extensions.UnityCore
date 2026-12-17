namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public interface IAssetManager {
    void RegisterLoader<T, TKey>(IAssetLoader<T, TKey> loader) where T : Object where TKey : IAssetKey<T>;
    UniTask<AssetHandle<T>> AcquireAsync<T>(IAssetKey<T> assetKey, CancellationToken cancellationToken = default) where T : Object;
    bool TryGetReferenceCount(string id, out int referenceCount);
}
