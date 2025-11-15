using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public sealed class FileTexture2DKey(string filePath, bool nonReadable = true, bool mipChain = true, bool linear = false, TextureWrapMode wrapMode = TextureWrapMode.Repeat, FilterMode filterMode = FilterMode.Bilinear, int anisoLevel = 1) : IAssetKey<Texture2D> {
    public string Id { get; } = $"tex2d://{PathUtilities.NormalizeFilePath(filePath)}?nr={(nonReadable ? 1 : 0)}&mip={(mipChain ? 1 : 0)}&l={(linear ? 1 : 0)}&wrap={(int)wrapMode}&filter={(int)filterMode}&aniso={anisoLevel}";

    public readonly string FilePath = filePath;
    public readonly bool NonReadable = nonReadable;
    public readonly bool MipChain = mipChain;
    public readonly bool Linear = linear;
    public readonly TextureWrapMode WrapMode = wrapMode;
    public readonly FilterMode FilterMode = filterMode;
    public readonly int AnisoLevel = anisoLevel;
}
