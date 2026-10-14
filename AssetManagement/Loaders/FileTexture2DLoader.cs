using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Vecerdi.Extensions.UnityCore.AssetManagement.Loaders;

public sealed class FileTexture2DLoader : IAssetLoader<Texture2D, FileTexture2DKey> {
    public async UniTask<LoadResult<Texture2D>> LoadAsync(IAssetManager assetManager, FileTexture2DKey key, CancellationToken cancellationToken) {
        if (!File.Exists(key.FilePath)) {
            throw new FileNotFoundException($"Texture file not found: '{key.FilePath}'", key.FilePath);
        }

        using var request = await UnityWebRequestTexture.GetTexture(new Uri($"file://{key.FilePath}"), new DownloadedTextureParams { readable = !key.NonReadable, mipmapChain = key.MipChain, linearColorSpace = key.Linear })
            .SendWebRequest()
            .ToUniTask(cancellationToken: cancellationToken);
        if (request.result is not UnityWebRequest.Result.Success) {
            throw new InvalidOperationException($"Failed to load texture from '{key.FilePath}': {request.error}");
        }

        var texture = DownloadHandlerTexture.GetContent(request);
        if (texture == null) {
            throw new InvalidOperationException($"Failed to load texture from '{key.FilePath}': Downloaded texture is null");
        }

        texture.name = Path.GetFileName(key.FilePath);
        texture.wrapMode = key.WrapMode;
        texture.filterMode = key.FilterMode;
        texture.anisoLevel = key.AnisoLevel;

        return new LoadResult<Texture2D>(texture);
    }
}
