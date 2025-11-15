namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public interface IAssetHandle : IDisposable {
    string Id { get; }
    Type AssetType { get; }
    bool IsDisposed { get; }
    Object? UntypedAsset { get; }
    IAssetHandle Clone(); // increments ref-count
}
