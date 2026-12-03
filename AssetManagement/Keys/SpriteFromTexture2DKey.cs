using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.AssetManagement;

public sealed class SpriteFromTexture2DKey(IAssetKey<Texture2D> textureKey, Rect rect, Vector2 pivot, float pixelsPerUnit = 100.0f, uint extrude = 0, SpriteMeshType meshType = SpriteMeshType.FullRect, Vector4 border = default) : IAssetKey<Sprite> {
    public string Id { get; } = FormattableString.Invariant($"sprite://{textureKey.Id}|r={rect.x:R},{rect.y:R},{rect.width:R},{rect.height:R}|p={pivot.x:R},{pivot.y:R}|ppu={pixelsPerUnit:R}|ex={extrude}|mesh={(int)meshType}|b={border.x:R},{border.y:R},{border.z:R},{border.w:R}");

    public readonly IAssetKey<Texture2D> TextureKey = textureKey;
    public readonly Rect Rect = rect;
    public readonly Vector2 Pivot = pivot;
    public readonly float PixelsPerUnit = pixelsPerUnit;
    public readonly uint Extrude = extrude;
    public readonly SpriteMeshType MeshType = meshType;
    public readonly Vector4 Border = border;
}
