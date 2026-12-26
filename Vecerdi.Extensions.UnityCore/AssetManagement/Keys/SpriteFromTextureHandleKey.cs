using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public sealed class SpriteFromTextureHandleKey : IAssetKey<Sprite> {
    public readonly AssetHandle<Texture2D> TextureHandle;
    public readonly SpriteOptions Options;

    /// <summary>The part of the texture the sprite uses, in pixels: the one of the options, or the whole texture.</summary>
    public readonly Rect Rect;

    /// <param name="textureHandle">The texture. The loader clones the handle.</param>
    /// <param name="options">The sprite, or <c>null</c> for the defaults.</param>
    public SpriteFromTextureHandleKey(AssetHandle<Texture2D> textureHandle, SpriteOptions? options = null) {
        TextureHandle = textureHandle;
        Options = options ?? new SpriteOptions();
        Rect = Options.Rect ?? new Rect(0, 0, textureHandle.Asset.width, textureHandle.Asset.height);
        Id = Options.GetId(textureHandle.Id, Rect);
    }

    public string Id { get; }
}
