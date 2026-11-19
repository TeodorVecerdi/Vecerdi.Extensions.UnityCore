using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

public static class AssetManagerExtensions {
    extension(IAssetManager assetManager) {
        public UniTask<AssetHandle<Texture2D>> LoadTextureAsync(string filePath, CancellationToken cancellationToken) {
            var key = new FileTexture2DKey(filePath);
            return assetManager.AcquireAsync(key, cancellationToken);
        }

        public UniTask<AssetHandle<Texture2D>> LoadTextureAsync(string filePath, bool nonReadable = true, bool mipChain = true, bool linear = false, TextureWrapMode wrapMode = TextureWrapMode.Repeat, FilterMode filterMode = FilterMode.Bilinear, int anisoLevel = 1, CancellationToken cancellationToken = default) {
            var key = new FileTexture2DKey(filePath, nonReadable, mipChain, linear, wrapMode, filterMode, anisoLevel);
            return assetManager.AcquireAsync(key, cancellationToken);
        }

        public UniTask<AssetHandle<Sprite>> LoadSpriteAsync(string filePath, CancellationToken cancellationToken) {
            return assetManager.LoadSpriteAsync(filePath, rect: null, cancellationToken: cancellationToken);
        }

        public async UniTask<AssetHandle<Sprite>> LoadSpriteAsync(string filePath, Rect? rect = null, Vector2? pivot = null, float pixelsPerUnit = 100.0f, uint extrude = 0, SpriteMeshType meshType = SpriteMeshType.FullRect, Vector4 border = default, CancellationToken cancellationToken = default) {
            // Clamped: a sprite is drawn edge to edge, and with Repeat bilinear filtering blends each edge's outer half
            // texel with the opposite edge, a visible line once the texture is about as large as it is drawn.
            using var textureHandle = await assetManager.LoadTextureAsync(filePath, wrapMode: TextureWrapMode.Clamp, cancellationToken: cancellationToken);

            rect ??= new Rect(0, 0, textureHandle.Asset.width, textureHandle.Asset.height);
            pivot ??= new Vector2(0.5f, 0.5f);
            var key = new SpriteFromTextureHandleKey(textureHandle, rect.Value, pivot.Value, pixelsPerUnit, extrude, meshType, border);
            return await assetManager.AcquireAsync(key, cancellationToken);
        }
    }

    extension(AssetHandle<Texture2D> textureHandle) {
        public UniTask<AssetHandle<Sprite>> CreateSpriteAsync(IAssetManager assetManager, CancellationToken cancellationToken = default) {
            return textureHandle.CreateSpriteAsync(assetManager, rect: null, cancellationToken: cancellationToken);
        }

        public UniTask<AssetHandle<Sprite>> CreateSpriteAsync(IAssetManager assetManager, Rect? rect = null, Vector2? pivot = null, float pixelsPerUnit = 100.0f, uint extrude = 0, SpriteMeshType meshType = SpriteMeshType.FullRect, Vector4 border = default, CancellationToken cancellationToken = default) {
            rect ??= new Rect(0, 0, textureHandle.Asset.width, textureHandle.Asset.height);
            pivot ??= new Vector2(0.5f, 0.5f);
            var key = new SpriteFromTextureHandleKey(textureHandle, rect.Value, pivot.Value, pixelsPerUnit, extrude, meshType, border);
            return assetManager.AcquireAsync(key, cancellationToken);
        }
    }
}
