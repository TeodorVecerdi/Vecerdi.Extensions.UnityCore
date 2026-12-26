using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;
using Object = UnityEngine.Object;

namespace Vecerdi.Extensions.UnityCore.Tests.AssetManagement;

/// <summary>
/// What <see cref="TextureOptions"/> and <see cref="SpriteOptions"/> do: each option is part of the key's id, and reaches the
/// texture or the sprite that is loaded. The image is a small file in the temporary folder.
/// </summary>
[TestFixture]
public sealed class TextureAndSpriteOptionsTests {
    private const int Width = 64;
    private const int Height = 32;

    private AssetManager m_Manager = null!;
    private string m_Path = null!;

    [OneTimeSetUp]
    public void CreateImage() {
        m_Path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
        var texture = new Texture2D(Width, Height);
        File.WriteAllBytes(m_Path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }

    [OneTimeTearDown]
    public void DeleteImage() => File.Delete(m_Path);

    [SetUp]
    public void SetUp() {
        m_Manager = new AssetManager();
        m_Manager.RegisterDefaultLoaders();
    }

    [TearDown]
    public void TearDown() => m_Manager.Dispose();

    // ------------------------------------------------------------------ keys

    private readonly TextureOptions[] m_TextureOptions = [
        new() { NonReadable = false },
        new() { MipChain = false },
        new() { Linear = true },
        new() { WrapMode = TextureWrapMode.Repeat },
        new() { FilterMode = FilterMode.Point },
        new() { AnisoLevel = 4 },
    ];

    private readonly SpriteOptions[] m_SpriteOptions = [
        new() { Rect = new Rect(0, 0, 8, 8) },
        new() { Pivot = Vector2.zero },
        new() { PixelsPerUnit = 32.0f },
        new() { Extrude = 1 },
        new() { MeshType = SpriteMeshType.Tight },
        new() { Border = new Vector4(1, 2, 3, 4) },
    ];

    [Test]
    public void TextureKey_WithoutOptions_IsTheOneWithTheDefaults() {
        var key = new FileTexture2DKey(m_Path);

        Assert.That(key.Id, Does.EndWith("?nr=1&mip=1&l=0&wrap=1&filter=1&aniso=1"));
        Assert.That(key.Id, Is.EqualTo(new FileTexture2DKey(m_Path, new TextureOptions()).Id));
    }

    [Test]
    public void TextureKey_HasEveryOptionInItsId() {
        var ids = m_TextureOptions.Select(options => new FileTexture2DKey(m_Path, options).Id).Append(new FileTexture2DKey(m_Path).Id);

        Assert.That(ids, Is.Unique);
        Assert.That(m_TextureOptions, Has.Length.EqualTo(typeof(TextureOptions).GetProperties().Length), "an option without a case here");
    }

    [Test]
    public void SpriteKey_HasEveryOptionInItsId() {
        var texture = new FileTexture2DKey(m_Path);
        var whole = new SpriteOptions { Rect = new Rect(0, 0, Width, Height) };
        var ids = m_SpriteOptions.Select(options => new SpriteFromTexture2DKey(texture, options with { Rect = options.Rect ?? whole.Rect }).Id).Append(new SpriteFromTexture2DKey(texture, whole).Id);

        Assert.That(ids, Is.Unique);
        Assert.That(m_SpriteOptions, Has.Length.EqualTo(typeof(SpriteOptions).GetProperties().Length), "an option without a case here");
    }

    [Test]
    public void SpriteKey_OfATextureThatIsNotLoaded_NeedsARect() {
        Assert.Throws<ArgumentException>(() => _ = new SpriteFromTexture2DKey(new FileTexture2DKey(m_Path), new SpriteOptions()));
    }

    // ------------------------------------------------------------------ what is loaded

    [UnityTest]
    public IEnumerator Texture_WithoutOptions_HasTheDefaults() => UniTask.ToCoroutine(async () => {
        using var handle = await m_Manager.LoadTextureAsync(m_Path, CancellationToken.None);

        var texture = handle.Asset;
        Assert.That((texture.width, texture.height), Is.EqualTo((Width, Height)));
        Assert.That(texture.mipmapCount, Is.EqualTo(7), "64, 32, 16, 8, 4, 2 and 1");
        Assert.That(texture.isReadable, Is.False);
        Assert.That(texture.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
        Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Bilinear));
        Assert.That(texture.anisoLevel, Is.EqualTo(1));
    });

    [UnityTest]
    public IEnumerator Texture_HasWhatItsOptionsSay() => UniTask.ToCoroutine(async () => {
        var options = new TextureOptions { NonReadable = false, MipChain = false, WrapMode = TextureWrapMode.Mirror, FilterMode = FilterMode.Point, AnisoLevel = 4 };
        using var handle = await m_Manager.LoadTextureAsync(m_Path, options, CancellationToken.None);

        var texture = handle.Asset;
        Assert.That(texture.mipmapCount, Is.EqualTo(1));
        Assert.That(texture.isReadable, Is.True);
        Assert.That(texture.wrapMode, Is.EqualTo(TextureWrapMode.Mirror));
        Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
        Assert.That(texture.anisoLevel, Is.EqualTo(4));
    });

    [UnityTest]
    public IEnumerator Texture_WithAndWithoutMips_IsTwoAssets() => UniTask.ToCoroutine(async () => {
        using var with = await m_Manager.LoadTextureAsync(m_Path, CancellationToken.None);
        using var without = await m_Manager.LoadTextureAsync(m_Path, new TextureOptions { MipChain = false }, CancellationToken.None);
        using var again = await m_Manager.LoadTextureAsync(m_Path, new TextureOptions { MipChain = false }, CancellationToken.None);

        Assert.That(without.Asset, Is.Not.SameAs(with.Asset));
        Assert.That(again.Asset, Is.SameAs(without.Asset));
    });

    [UnityTest]
    public IEnumerator Sprite_TakesOptionsForItselfAndForItsTexture() => UniTask.ToCoroutine(async () => {
        var options = new SpriteOptions { Rect = new Rect(8, 4, 16, 8), Pivot = Vector2.zero, PixelsPerUnit = 32.0f, Border = new Vector4(1, 2, 3, 4) };
        using var handle = await m_Manager.LoadSpriteAsync(m_Path, options, new TextureOptions { MipChain = false }, CancellationToken.None);

        var sprite = handle.Asset;
        Assert.That(sprite.rect, Is.EqualTo(new Rect(8, 4, 16, 8)));
        Assert.That(sprite.pivot, Is.EqualTo(Vector2.zero));
        Assert.That(sprite.pixelsPerUnit, Is.EqualTo(32.0f));
        Assert.That(sprite.border, Is.EqualTo(new Vector4(1, 2, 3, 4)));
        Assert.That(sprite.texture.mipmapCount, Is.EqualTo(1));
    });

    [UnityTest]
    public IEnumerator Sprite_OfTheSameFileWithAndWithoutMips_IsTwoAssets() => UniTask.ToCoroutine(async () => {
        using var with = await m_Manager.LoadSpriteAsync(m_Path, CancellationToken.None);
        using var without = await m_Manager.LoadSpriteAsync(m_Path, null, new TextureOptions { MipChain = false }, CancellationToken.None);

        Assert.That(without.Asset, Is.Not.SameAs(with.Asset));
        Assert.That(with.Asset.texture.mipmapCount, Is.EqualTo(7));
        Assert.That(without.Asset.texture.mipmapCount, Is.EqualTo(1));
    });

    [UnityTest]
    public IEnumerator Sprite_WithoutARect_IsTheWholeTexture() => UniTask.ToCoroutine(async () => {
        using var texture = await m_Manager.LoadTextureAsync(m_Path, CancellationToken.None);
        using var unnamed = await texture.CreateSpriteAsync(m_Manager, CancellationToken.None);
        using var named = await texture.CreateSpriteAsync(m_Manager, new SpriteOptions { Rect = new Rect(0, 0, Width, Height) }, CancellationToken.None);
        using var loaded = await m_Manager.LoadSpriteAsync(m_Path, CancellationToken.None);

        Assert.That(unnamed.Asset.rect, Is.EqualTo(new Rect(0, 0, Width, Height)));
        Assert.That(named.Asset, Is.SameAs(unnamed.Asset));
        Assert.That(loaded.Asset, Is.SameAs(unnamed.Asset));
    });
}
