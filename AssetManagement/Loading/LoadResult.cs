namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public readonly struct LoadResult<T>(T asset, IReadOnlyList<IAssetHandle>? dependencies = null) where T : Object {
    public readonly T Asset = asset ?? throw new ArgumentNullException(nameof(asset));
    public readonly IReadOnlyList<IAssetHandle>? Dependencies = dependencies;

    public static LoadResult<T> From(T asset, params IAssetHandle[] dependencies) => new(asset, dependencies);
}
