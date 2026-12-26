using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public sealed class FileTexture2DKey : IAssetKey<Texture2D> {
    public readonly string FilePath;
    public readonly TextureOptions Options;

    /// <param name="filePath">The image file.</param>
    /// <param name="options">How to load it, or <c>null</c> for the defaults.</param>
    public FileTexture2DKey(string filePath, TextureOptions? options = null) {
        FilePath = filePath;
        Options = options ?? new TextureOptions();
        Id = $"tex2d://{PathUtilities.NormalizeFilePath(filePath)}?nr={(Options.NonReadable ? 1 : 0)}&mip={(Options.MipChain ? 1 : 0)}&l={(Options.Linear ? 1 : 0)}&wrap={(int)Options.WrapMode}&filter={(int)Options.FilterMode}&aniso={Options.AnisoLevel}";
    }

    public string Id { get; }
}
