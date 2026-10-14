namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public sealed class AssetManagerOptions {
    /// <summary>
    /// Optional small delay before destroying zero-ref assets to avoid thrash.
    /// </summary>
    public TimeSpan? KeepAliveOnZeroRefs { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Initial capacity of the internal asset dictionary.
    /// </summary>
    public int InitialCapacity { get; set; } = 1024;
}
