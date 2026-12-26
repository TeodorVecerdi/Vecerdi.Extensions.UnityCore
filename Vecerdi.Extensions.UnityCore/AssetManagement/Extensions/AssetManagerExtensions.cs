using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

public static class AssetManagerExtensions {
    extension(IAssetManager assetManager) {
        /// <summary>Loads a texture from an image file with the default <see cref="TextureOptions"/>.</summary>
        public UniTask<AssetHandle<Texture2D>> LoadTextureAsync(string filePath, CancellationToken cancellationToken) {
            return assetManager.LoadTextureAsync(filePath, options: null, cancellationToken);
        }

        /// <summary>Loads a texture from an image file. <c>null</c> means the default options.</summary>
        public UniTask<AssetHandle<Texture2D>> LoadTextureAsync(string filePath, TextureOptions? options, CancellationToken cancellationToken) {
            return assetManager.AcquireAsync(new FileTexture2DKey(filePath, options), cancellationToken);
        }

        /// <summary>Loads an image file as a texture and makes a sprite from it, both with the default options.</summary>
        public UniTask<AssetHandle<Sprite>> LoadSpriteAsync(string filePath, CancellationToken cancellationToken) {
            return assetManager.LoadSpriteAsync(filePath, spriteOptions: null, textureOptions: null, cancellationToken);
        }

        /// <summary>
        /// Loads an image file as a texture and makes a sprite from it. <c>null</c> means the default options, for either. The
        /// sprite keeps the texture loaded.
        /// </summary>
        public async UniTask<AssetHandle<Sprite>> LoadSpriteAsync(string filePath, SpriteOptions? spriteOptions, TextureOptions? textureOptions, CancellationToken cancellationToken) {
            using var textureHandle = await assetManager.LoadTextureAsync(filePath, textureOptions, cancellationToken);
            return await textureHandle.CreateSpriteAsync(assetManager, spriteOptions, cancellationToken);
        }
    }

    extension(AssetHandle<Texture2D> textureHandle) {
        /// <summary>Makes a sprite of the whole texture, with the default <see cref="SpriteOptions"/>.</summary>
        public UniTask<AssetHandle<Sprite>> CreateSpriteAsync(IAssetManager assetManager, CancellationToken cancellationToken) {
            return textureHandle.CreateSpriteAsync(assetManager, options: null, cancellationToken);
        }

        /// <summary>Makes a sprite from the texture. <c>null</c> means the default options. The sprite keeps the texture loaded.</summary>
        public UniTask<AssetHandle<Sprite>> CreateSpriteAsync(IAssetManager assetManager, SpriteOptions? options, CancellationToken cancellationToken) {
            return assetManager.AcquireAsync(new SpriteFromTextureHandleKey(textureHandle, options), cancellationToken);
        }
    }
}
