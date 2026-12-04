---
title: Tutorials
description: Walkthroughs that build one complete piece of an application from several areas of the package.
order: 0
tags: [index, tutorials]
---

# Tutorials

The other areas of this documentation describe one type, or a few related types, per page. A
tutorial goes the other way: it builds one complete piece of an application step by step, and
uses whichever parts of the package that piece needs.

Each tutorial ends with the complete code, so the steps can be skipped by someone who only wants
the result.

## Articles

| Article | What it builds |
|---|---|
| [Debounced search](debounced-search.md) | A search field that waits until typing stops, cancels the query it replaces, and keeps a failed search apart from an empty result. Uses `DelayedCall`, `AsyncHandler` and `ErrorOr<T>` |
