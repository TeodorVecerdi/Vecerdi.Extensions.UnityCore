using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class TextureExtensions {
    public static Sprite CreateSprite(this Texture2D texture) {
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100.0f, 0, SpriteMeshType.FullRect);
    }
}
