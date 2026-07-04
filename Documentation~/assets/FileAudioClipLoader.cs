// Companion file for Documentation~/asset-management/keys-and-loaders.md.
// A complete custom key/loader pair for audio clips, registered via
// services.AddAssetManager(configuration, m => m.RegisterLoader(new FileAudioClipLoader())).
// Copy into your project and adjust; files under Documentation~ are not
// compiled by Unity.

using System;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Vecerdi.Extensions.UnityCore.AssetManagement;

namespace MyApp.AssetLoading;

public sealed class FileAudioClipKey(string filePath, AudioType audioType) : IAssetKey<AudioClip> {
    public string Id { get; } = $"audio://{Path.GetFullPath(filePath).Replace('\\', '/').ToLowerInvariant()}?type={(int)audioType}";

    public readonly string FilePath = filePath;
    public readonly AudioType AudioType = audioType;
}

public sealed class FileAudioClipLoader : IAssetLoader<AudioClip, FileAudioClipKey> {
    public async UniTask<LoadResult<AudioClip>> LoadAsync(IAssetManager assetManager, FileAudioClipKey key, CancellationToken cancellationToken) {
        using var request = await UnityWebRequestMultimedia.GetAudioClip(new Uri($"file://{key.FilePath}"), key.AudioType)
            .SendWebRequest()
            .ToUniTask(cancellationToken: cancellationToken);
        if (request.result is not UnityWebRequest.Result.Success) {
            throw new InvalidOperationException($"Failed to load audio clip from '{key.FilePath}': {request.error}");
        }

        var clip = DownloadHandlerAudioClip.GetContent(request);
        clip.name = Path.GetFileName(key.FilePath);
        return new LoadResult<AudioClip>(clip);
    }
}
