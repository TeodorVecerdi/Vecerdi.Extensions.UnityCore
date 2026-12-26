using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Vecerdi.Extensions.UnityCore.AssetManagement.Loaders;

public sealed class FileTexture2DLoader : IAssetLoader<Texture2D, FileTexture2DKey> {
    public async UniTask<LoadResult<Texture2D>> LoadAsync(IAssetManager assetManager, FileTexture2DKey key, CancellationToken cancellationToken) {
        // No File.Exists up front: it costs as much as starting the request (~30 µs on the main thread), and a missing
        // file already fails fast, as a 404. The URI is made from the full path, so a relative path works and a '#' or
        // '?' in a file name is not read as part of the URI.
        using var request = UnityWebRequestTexture.GetTexture(new Uri(Path.GetFullPath(key.FilePath)), new DownloadedTextureParams { readable = !key.Options.NonReadable, mipmapChain = key.Options.MipChain, linearColorSpace = key.Options.Linear });
        try {
            await request.SendWebRequest().ToUniTask(cancellationToken: cancellationToken);
        } catch (UnityWebRequestException ex) when (ex.ResponseCode == 404) {
            throw new FileNotFoundException($"Texture file not found: '{key.FilePath}'", key.FilePath, ex);
        } catch (UnityWebRequestException ex) {
            throw new InvalidOperationException($"Failed to load texture from '{key.FilePath}': {ex.Error}", ex);
        }

        var texture = DownloadHandlerTexture.GetContent(request);
        if (texture == null) {
            throw new InvalidOperationException($"Failed to load texture from '{key.FilePath}': Downloaded texture is null");
        }

        texture.name = Path.GetFileName(key.FilePath);
        texture.wrapMode = key.Options.WrapMode;
        texture.filterMode = key.Options.FilterMode;
        texture.anisoLevel = key.Options.AnisoLevel;

        return new LoadResult<Texture2D>(texture);
    }
}
