using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public sealed class SpriteFromTexture2DKey : IAssetKey<Sprite> {
    public readonly IAssetKey<Texture2D> TextureKey;
    public readonly SpriteOptions Options;

    /// <summary>The part of the texture the sprite uses, in pixels.</summary>
    public readonly Rect Rect;

    /// <param name="textureKey">The texture, which the loader acquires.</param>
    /// <param name="options">The sprite. <see cref="SpriteOptions.Rect"/> has to be set: the texture may not be loaded yet, so its size is not known here.</param>
    /// <exception cref="ArgumentException"><see cref="SpriteOptions.Rect"/> is <c>null</c>.</exception>
    public SpriteFromTexture2DKey(IAssetKey<Texture2D> textureKey, SpriteOptions options) {
        TextureKey = textureKey;
        Options = options;
        Rect = options.Rect ?? throw new ArgumentException("A sprite made from a texture key needs a rect: the size of the texture is not known until it is loaded.", nameof(options));
        Id = options.GetId(textureKey.Id, Rect);
    }

    public string Id { get; }
}
