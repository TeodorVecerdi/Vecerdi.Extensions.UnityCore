---
title: Documentation Style Guide
description: Conventions for writing and maintaining Vecerdi.Extensions.UnityCore documentation.
order: 99
tags: [meta]
---

# Documentation style guide

This guide is the contract for every article under `Documentation~/`. It exists so that dozens
of articles written by different hands read like one book. It mirrors the conventions of the
Vecerdi.Extensions.UI documentation; when in doubt, imitate the exemplars:
[`errors/error-or.md`](errors/error-or.md) (flagship API guide),
[`collections/circular-buffer.md`](collections/circular-buffer.md) (small-area guide), and
[`errors/README.md`](errors/README.md) (area index).

## Audience

A Unity developer comfortable with C# who is integrating the package into their own project —
not a contributor reading the source. Assume familiarity with Unity's component model and
`async`/`await`, but not with UniTask or LitMotion specifics: the articles that build on those
libraries introduce the conventions they rely on. This is an API-first package; unlike a UI
library, almost nothing here is configured in the Inspector, so most articles are code guides.

## File layout

- One folder per area (`errors/`, `asset-management/`, `tweening/`, …), each with a `README.md`.
- Article files are kebab-case: `error-or.md`, `circular-buffer.md`.
- Cross-cutting content lives in `getting-started/` and `tutorials/`.
- Files starting with `_` are meta (this guide) and never linked from content.

## Frontmatter

Every article starts with this YAML block:

```yaml
---
title: ErrorOr                  # matches the H1
description: One sentence for index pages and future site generators. Ends with a period.
order: 1                        # sort position within the folder (README.md is 0)
tags: [errors, results]         # lowercase, 1-4 tags, reuse existing tags before inventing
sources:                        # code this article documents — the staleness contract:
  - Errors/                     # when these paths change, this article is suspect
  - Extensions/AsyncExtensions.cs  # folders (trailing /) or files, relative to the package root
---
```

`sources` is load-bearing: it is how we find stale docs after code changes. List the paths you
actually read while writing, not everything vaguely related. Paths are always package-relative —
never reference sibling packages or the host application.

## Article structure

- **H1 equals the frontmatter title.** The first paragraph says what the feature is and when to
  reach for it — no `## Introduction` heading, no throat-clearing.
- Sections are `##`; use `###` sparingly; never `####`.
- Headings are sentence case ("Composing results", not "Composing Results").
- End guides with a short **See also** section of relative links when there are natural next
  steps. Omit it rather than padding it.
- Index pages (`README.md`): a 2–3 paragraph area overview, then an **Articles** table
  (`Article | What it covers`), then optionally a **Types at a glance** table mapping
  public types to the article that documents them.

## Voice and prose

- Second person, present tense, active voice: "Return an error and the caller decides."
- Confident and concrete. No marketing filler ("powerful", "seamless", "comprehensive"), no
  hedging ("should probably", "in most cases" — unless the caveat is real, then state it
  precisely).
- Paragraphs are 2–5 sentences. Prefer prose that explains *why* over bullet walls; use bullets
  only for genuinely enumerable facts and tables for member references.
- Spell out a type name in backticks on first use (`ErrorOr<T>`), then refer to it naturally
  ("the result").
- Contractions are fine. Em dashes are fine. Exclamation marks are not.

## Code samples

- **Never invent APIs.** Every identifier in a sample must exist in the source. Read the source
  and tests before writing; prefer adapting a real usage (the package's `Tests/`,
  `MediaVault.App`, or `Vecerdi.Extensions.UI`) over composing from imagination.
- Samples follow the repository's C# conventions: file-scoped namespaces, `var`, PascalCase
  members, 4-space indent. Include `using` directives only when they are not obvious — the
  package's own `GlobalUsings.cs` does not apply to a consumer's code, so a sample's first
  appearance of a namespace should show the `using`.
- Async samples use `UniTask` and take a `CancellationToken` without a default value, matching
  the repository's async conventions.
- Keep samples minimal but runnable in spirit: a reader should be able to paste one into their
  project and adjust names, not reverse-engineer missing context.
- The rare Inspector-configured features (editor tooling, scene helpers like
  `MatchRectTransform`) are documented Inspector-first: describe that workflow, then show the
  runtime API second. Do not write code samples for things nobody scripts.
- Annotate samples with brief comments only where the code cannot speak, matching the source's
  comment style.

## Member tables

For API reference tables use:

| Member | Description |
|---|---|

Add a `Type` or `Default` column only when it carries real information (serialized fields,
options objects). Description cells are one sentence, no trailing period, sentence case. Only
document public, user-facing members. When a member's behavior needs more than a sentence,
cover it in prose and keep the table cell short.

## Admonitions

Use GitHub alert syntax, sparingly (at most a few per article):

```markdown
> [!NOTE]
> Background context the reader can skip.

> [!TIP]
> A shortcut or best practice.

> [!WARNING]
> This will bite you: data loss, silent misbehavior, breaking change.
```

## Images and capture placeholders

Screenshots are captured by a human after the text is written. Most articles in this package
are API-only and need **zero** images; use placeholders only where a picture genuinely beats
prose — editor tooling, menu items, inspector states. Authors insert the final image markdown
pointing at the planned file, preceded by a `CAPTURE` comment that tells the photographer
exactly how to stage the shot — selection, window, state, and what the crop should include. Be
specific enough that someone who did not write the article can take the picture.

```markdown
<!-- CAPTURE: The Project window context menu open on a folder, with the
     Create > Object Templates submenu expanded showing the configured templates.
     Crop to the two menu levels. -->
![The object templates create menu](images/object-templates-menu.png)
```

- Images live in an `images/` subfolder next to the article (`editor/images/…`), named
  `<article>-<subject>.png` in kebab-case.
- Alt text is a real description of the image content, not the filename.

## Companion files

When an article carries a complete, reusable code listing, extract it into `assets/` as a
standalone `.cs` file with **all** using directives — it must compile when copied into a
consumer project — plus a header comment naming the article it belongs to. Link the file from
the article next to its listing, and add a row to [`assets/README.md`](assets/README.md). The
listing stays in the article (readers shouldn't need to leave the page); the file is the
copy-paste convenience. Unity ignores everything under `Documentation~`, so companion sources
never compile in place.

## Links

- Always relative, always with the `.md` extension: `[results](../errors/error-or.md)`.
- Link a term the first time it appears in an article, not every time.
- Every article must be reachable from its folder's `README.md`; every folder from the root
  [`README.md`](README.md).

## Terminology

Use these terms consistently; do not introduce synonyms:

| Term | Meaning |
|---|---|
| result | An `ErrorOr<T>` or `ErrorOrVoid` value (not "outcome", not "maybe") |
| error | The `Error` record carried by a failed result |
| asset handle | An `IAssetHandle` from the asset management system — never bare "handle" when motions are in scope |
| motion handle | A LitMotion `MotionHandle` — always the two-word form |
| key | An `IAssetKey` describing what to load |
| loader | An `IAssetLoader` that resolves keys of one type |
| motion | A LitMotion animation started with `LMotion.Create(...)` |
| priority event | A `PriorityEvent` / `PriorityEvent<T>` — subscribers ordered by priority |
| notifiable | A `Notifiable<T>` — a value wrapper that raises change notifications |
| the package | Vecerdi.Extensions.UnityCore (avoid "the library" and "the plugin") |

## Length calibration

Feature guides land between 120 and 400 lines depending on surface area — write what the
feature needs and stop. An article that says everything in 150 lines is better than the same
content padded to 300. Tutorials may run longer; index pages stay under 80 lines.

## Accuracy over completeness

If you cannot verify a behavior from source, tests, or a live check, leave it out — a missing
paragraph is recoverable, a wrong one destroys trust in the whole corpus. Note genuinely
unresolved questions as `<!-- TODO: verify ... -->` comments so the review pass can settle them.
