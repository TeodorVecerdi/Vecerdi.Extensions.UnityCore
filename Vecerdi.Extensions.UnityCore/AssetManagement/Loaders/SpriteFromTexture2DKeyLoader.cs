using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.AssetManagement.Loaders;

public sealed class SpriteFromTexture2DKeyLoader : IAssetLoader<Sprite, SpriteFromTexture2DKey> {
    public async UniTask<LoadResult<Sprite>> LoadAsync(IAssetManager assetManager, SpriteFromTexture2DKey key, CancellationToken cancellationToken) {
        AssetHandle<Texture2D>? textureHandle = null;
        Sprite? sprite = null;
        try {
            textureHandle = await assetManager.AcquireAsync(key.TextureKey, cancellationToken);
            await UniTask.SwitchToMainThread(cancellationToken);

            sprite = key.Options.CreateSprite(textureHandle.Asset, key.Rect);

            // Return sprite with texture as dependency so it's kept alive until
            // the sprite handle is released.
            return LoadResult<Sprite>.From(sprite, textureHandle);
        } catch {
            if (sprite != null) {
                Object.Destroy(sprite);
            }

            // If creating sprite failed after acquiring the texture, free it.
            textureHandle?.Dispose();
            throw;
        }
    }
}
