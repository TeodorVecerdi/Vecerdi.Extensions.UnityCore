using Vecerdi.Extensions.UnityCore.AssetManagement.Loaders;

namespace Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

internal static class AssetLoaderAssetManagerExtensions {
    public static void RegisterLoaders(this IAssetManager assetManager) {
        assetManager.RegisterLoader(new FileTexture2DLoader());
        assetManager.RegisterLoader(new SpriteFromTexture2DKeyLoader());
        assetManager.RegisterLoader(new SpriteFromTextureHandleLoader());
    }
}
