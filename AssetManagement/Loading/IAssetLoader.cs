namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public interface IAssetLoader<T, in TKey> where T : Object where TKey : IAssetKey<T> {
    UniTask<LoadResult<T>> LoadAsync(IAssetManager assetManager, TKey key, CancellationToken cancellationToken);
}
