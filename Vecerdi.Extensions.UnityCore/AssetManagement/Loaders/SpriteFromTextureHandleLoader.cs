using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.AssetManagement.Loaders;

public sealed class SpriteFromTextureHandleLoader : IAssetLoader<Sprite, SpriteFromTextureHandleKey> {
    public async UniTask<LoadResult<Sprite>> LoadAsync(IAssetManager assetManager, SpriteFromTextureHandleKey key, CancellationToken cancellationToken) {
        var textureDependency = key.TextureHandle.Clone();

        try {
            await UniTask.SwitchToMainThread(cancellationToken);

            var sprite = key.Options.CreateSprite(textureDependency.Asset, key.Rect);
            return LoadResult<Sprite>.From(sprite, textureDependency);
        } catch {
            textureDependency.Dispose();
            throw;
        }
    }
}
