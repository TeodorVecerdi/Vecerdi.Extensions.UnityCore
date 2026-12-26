using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.AssetManagement;

/// <summary>
/// How a sprite is made from a texture: the arguments of <c>Sprite.Create</c>. A new value has the defaults, so set only what
/// differs: <c>new SpriteOptions { PixelsPerUnit = 32.0f }</c>. How the texture itself is loaded is in <see cref="TextureOptions"/>.
/// </summary>
public sealed record SpriteOptions {
    /// <summary>The part of the texture the sprite uses, in pixels, or <c>null</c> for the whole texture.</summary>
    public Rect? Rect { get; init; }

    /// <summary>The pivot, relative to the rect. The centre by default.</summary>
    public Vector2 Pivot { get; init; } = new(0.5f, 0.5f);

    /// <summary>How many texture pixels make one world unit.</summary>
    public float PixelsPerUnit { get; init; } = 100.0f;

    /// <summary>How far the sprite mesh extends outwards.</summary>
    public uint Extrude { get; init; }

    /// <summary>The type of sprite mesh.</summary>
    public SpriteMeshType MeshType { get; init; } = SpriteMeshType.FullRect;

    /// <summary>The border sizes for a sliced sprite.</summary>
    public Vector4 Border { get; init; }

    // Shared by the keys and the loaders of sprites. Both keys resolve the rect first, so one texture's whole rect gives one id
    // whether it was named or not.
    internal string GetId(string textureId, Rect rect) => FormattableString.Invariant($"sprite://{textureId}|r={rect.x:R},{rect.y:R},{rect.width:R},{rect.height:R}|p={Pivot.x:R},{Pivot.y:R}|ppu={PixelsPerUnit:R}|ex={Extrude}|mesh={(int)MeshType}|b={Border.x:R},{Border.y:R},{Border.z:R},{Border.w:R}");

    internal Sprite CreateSprite(Texture2D texture, Rect rect) {
        var sprite = Sprite.Create(texture, rect, Pivot, PixelsPerUnit, Extrude, MeshType, Border);
        sprite.name = $"{texture.name}_sprite";
        return sprite;
    }
}
