using Vecerdi.Extensions.UnityCore.AssetManagement.Loaders;

namespace Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

public static class AssetLoaderAssetManagerExtensions {
    /// <summary>
    /// Registers the built-in loaders: textures from files, and sprites from a texture key or a texture handle.
    /// <c>AddAssetManager</c> calls this; call it yourself on an <see cref="AssetManager"/> you construct.
    /// </summary>
    public static void RegisterDefaultLoaders(this IAssetManager assetManager) {
        assetManager.RegisterLoader(new FileTexture2DLoader());
        assetManager.RegisterLoader(new SpriteFromTexture2DKeyLoader());
        assetManager.RegisterLoader(new SpriteFromTextureHandleLoader());
    }
}
