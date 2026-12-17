namespace Vecerdi.Extensions.UnityCore.AssetManagement;

internal sealed class LoaderAdapter<T, TKey>(IAssetLoader<T, TKey> assetLoader) : ILoaderAdapter where T : Object where TKey : IAssetKey<T> {
    public Type ResultType => typeof(T);
    public Type KeyType => typeof(TKey);

    public async UniTask<(Object Asset, List<IAssetHandle> Dependencies)> LoadUntypedAsync(AssetManager assetManager, object key, CancellationToken cancellationToken) {
        var typedKey = (TKey)key;
        var result = await assetLoader.LoadAsync(assetManager, typedKey, cancellationToken);
        var dependencies = result.Dependencies != null
            ? new List<IAssetHandle>(result.Dependencies)
            : new List<IAssetHandle>();
        return (result.Asset, dependencies);
    }
}
