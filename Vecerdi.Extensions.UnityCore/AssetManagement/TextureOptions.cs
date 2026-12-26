using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.AssetManagement;

/// <summary>
/// How a texture is loaded from an image file. A new value has the defaults, so set only what differs:
/// <c>new TextureOptions { MipChain = false }</c>.
/// </summary>
public sealed record TextureOptions {
    /// <summary>Whether the texture's pixel data is unavailable to scripts. Set it to <c>false</c> to read pixels.</summary>
    public bool NonReadable { get; init; } = true;

    /// <summary>Whether the texture has mipmaps.</summary>
    public bool MipChain { get; init; } = true;

    /// <summary>Whether the file holds linear colour data. <c>false</c> means sRGB.</summary>
    public bool Linear { get; init; }

    /// <summary>
    /// The texture's wrap mode. Clamped by default: a sprite is drawn edge to edge, and with <see cref="TextureWrapMode.Repeat"/>
    /// bilinear filtering blends each edge's outer half texel with the opposite edge, a visible line once the texture is about
    /// as large as it is drawn.
    /// </summary>
    public TextureWrapMode WrapMode { get; init; } = TextureWrapMode.Clamp;

    /// <summary>The texture's filter mode.</summary>
    public FilterMode FilterMode { get; init; } = FilterMode.Bilinear;

    /// <summary>The texture's anisotropic filtering level.</summary>
    public int AnisoLevel { get; init; } = 1;
}
