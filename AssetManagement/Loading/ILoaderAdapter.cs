namespace Vecerdi.Extensions.UnityCore.AssetManagement;

internal interface ILoaderAdapter {
    Type ResultType { get; }
    Type KeyType { get; }
    UniTask<(Object Asset, List<IAssetHandle> Dependencies)> LoadUntypedAsync(AssetManager assetManager, object key, CancellationToken cancellationToken);
}
