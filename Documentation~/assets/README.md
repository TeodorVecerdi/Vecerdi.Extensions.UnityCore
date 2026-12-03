---
title: Companion Files
description: Copyable, compile-verified source files extracted from the documentation's larger listings.
order: 98
tags: [meta]
---

# Companion files

These are the complete, copyable versions of the larger code listings in the articles. Each
file carries all of its using directives and a header naming the article it belongs to, and has
been compile-verified inside a consumer assembly of the host project. Unity ignores everything
under `Documentation~`, so nothing here compiles in place — copy a file into your project and
adjust names.

| File | From article | What it is |
|---|---|---|
| [`FriendPresenceCard.cs`](FriendPresenceCard.cs) | [Your first service](../getting-started/first-service.md) | The complete walkthrough result: result-returning service, latest-wins load guard, `[Subscribable]` notifiable, fade-in, and a subscriber |
| [`FileAudioClipLoader.cs`](FileAudioClipLoader.cs) | [Keys and loaders](../asset-management/keys-and-loaders.md) | A custom `IAssetKey`/`IAssetLoader` pair for loading audio clips from disk |
