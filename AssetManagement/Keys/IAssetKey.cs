namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public interface IAssetKey<T> where T : Object {
    /// <summary>
    /// Unique, stable ID used for caching/ref-counting.
    /// </summary>
    string Id { get; }
}
