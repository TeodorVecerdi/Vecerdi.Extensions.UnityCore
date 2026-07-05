---
title: Screenshot Capture Checklist
description: Every pending CAPTURE placeholder in the corpus, with staging notes.
order: 1
tags: [meta]
---

# Screenshot capture checklist

21 captures pending. Check items off by replacing the placeholder image file; the CAPTURE comment in each article carries the same staging notes.

## editor\drawers-and-inspectors.md

- [ ] `images/drawers-and-inspectors-angle-knob.png` — **A float field drawn with the Angle knob**
  - An Inspector showing a component with a float field marked [Angle] — e.g. a test MonoBehaviour with "[SerializeField, Angle] private float m_AimDirection;" — mid-drag so the knob indicator points somewhere diagonal and is highlighted in the active (blue) color, with a non-zero value like 135 visible in the float field. Crop to the component's Inspector block.
- [ ] `images/drawers-and-inspectors-font-lock.png` — **A locked TMP font asset inspector**
  - The Inspector for any TMP_FontAsset in the project while fonts are locked — showing the "Unlock Font Assets" button with the rest of the inspector hidden below it. Crop to the Inspector header plus the button area.

## editor\editor-resources.md

- [ ] `images/editor-resources-label.png` — **Applying the EditorResources label to a folder**
  - The Inspector for a selected Project-window folder (e.g. Assets/Graphics in MediaVault) with the asset label popup open, showing the EditorResources label applied to the folder. Crop to the bottom of the Inspector: the preview/label bar and the open label popup.

## editor\object-templates.md

- [ ] `images/object-templates-menu.png` — **The GameObject > Vecerdi template menu**
  - The Hierarchy window right-click context menu open on a GameObject, with GameObject > Vecerdi expanded showing the template submenu entries (Label, Image, Vertical Scroll View, Horizontal Scroll View, Primary Button and its variants, Secondary Button and its variants, Ghost Button (icon), Link Button and its variant). Crop to the menu.
- [ ] `images/object-templates-asset-inspector.png` — **The EditorObjectTemplates asset inspector**
  - The Inspector for the EditorObjectTemplates.asset, with the templates dictionary expanded (DictionaryDrawerSettings ExpandedFoldout) showing a few configured entries — enum key, prefab reference, and the Unpack Prefab toggle. Crop to the Inspector panel.

## ui\match-rect-transform.md

- [ ] `images/match-rect-transform-inspector.png` — **The MatchRectTransform component in the Inspector**
  - The Inspector showing a MatchRectTransform component on a UI object, with the Target field assigned to another RectTransform in the scene and the Update In Editor toggle visible. Crop to the component header and its two fields.

## utilities\value-containers.md

- [ ] `images/value-containers-optional-value.png` — **An OptionalValue field in the Inspector, disabled and enabled**
  - The Inspector showing a component with an OptionalValue<float> field in both states: one instance with the checkbox unticked (value field greyed out) and one with it ticked (value field editable, a value entered). Crop to the two field rows.

## tutorials\debounced-search.md

- [ ] `images/debounced-search-field.png` — **The asset browser search field with live results**
  - The asset-browser tool window with the search field focused and a few characters typed, the results list below it showing several ranked entries (a texture, an audio clip, a prefab) each with a small type icon. Crop to the search field and the top of the results list.
- [ ] `images/debounced-search-kind-filter.png` — **The results list filtered to a single asset kind**
  - The asset browser with the kind-filter toggles visible (Texture / AudioClip / Prefab) with AudioClip and Prefab toggled off, and the results list below showing only texture entries, ranked. Crop to the filter row and the results list.

## tutorials\artwork-cache.md

- [ ] `images/artwork-cache-roster.png` — **A character roster with per-card portraits**
  - A game character-select or roster screen: a vertical or grid list of hero cards each with a portrait, name, and a small role icon, one card highlighted. Crop to three or four cards including the highlighted one.
- [ ] `images/artwork-cache-shared-portrait.png` — **The same portrait shared between a detail panel and a roster strip**
  - A game screen with a large hero detail panel on one side showing a big portrait, and a smaller roster strip on the other showing the same hero's portrait at thumbnail size — the same artwork in two places at once. Crop to include both views.

## tutorials\player-stats-hud.md

- [ ] `images/player-stats-hud-overview.png` — **A health bar and score counter over gameplay**
  - A game HUD overlaid on gameplay: a health bar (partly depleted) in one corner and a score counter in another. Crop to include both HUD elements and enough of the scene to read as in-game.
- [ ] `images/player-stats-hud-damage-flash.png` — **The screen flashing red as a hit lands**
  - The gameplay HUD at the instant a hit lands — the red damage-flash overlay visible across the screen and the health bar mid-drain. Crop to the full HUD so the flash reads.
- [ ] `images/player-stats-hud-score.png` — **The score counter showing a formatted total**
  - The score counter widget close up, showing a formatted number (e.g. "12,500"). Crop tightly to the score label.

## tutorials\ability-cooldowns.md

- [ ] `images/ability-cooldowns-bar.png` — **An ability bar with one ability on cooldown**
  - A game ability/action bar with four or five ability icons, one of them mid-cooldown showing a dark radial sweep overlay partway around and a dimmed icon. Crop to the ability bar.
- [ ] `images/ability-cooldowns-sweep.png` — **An ability icon the instant its cooldown starts**
  - A single ability icon at the moment of cast, the radial sweep overlay full (just starting to unwind) and the icon dimmed. Crop tightly to the one icon.
- [ ] `images/ability-cooldowns-blocked.png` — **The blocked-cast feedback on a not-ready ability**
  - The ability bar with one slot flashing its blocked-cast feedback — icon tinted red / shaking — while still on cooldown, the player clearly having clicked a not-ready ability. Crop to the ability bar.

## tutorials\loot-tables.md

- [ ] `images/loot-tables-drop.png` — **A loot drop with mixed rarities**
  - A game loot-drop popup or ground display after an enemy dies — two or three item icons with rarity-colored borders (e.g. a grey common, a blue rare, a gold legendary) and a gold amount. Crop to the drop display.
- [ ] `images/loot-tables-chest.png` — **A seeded treasure chest and its reproducible contents**
  - A treasure chest opened in-game showing its contents, with a small on-screen label or debug overlay indicating a fixed chest seed / id (to convey the "same seed, same loot" idea). Crop to the chest and its contents.

## tutorials\turn-order-events.md

- [ ] `images/turn-order-events-combat.png` — **A combat turn beginning with status effects and a turn banner**
  - A turn-based / tactics combat scene mid-battle with a "Turn N" banner visible at the top and unit status icons (e.g. a poison tick) on a combatant. Crop to include the banner and at least one unit with a status effect.
- [ ] `images/turn-order-events-console.png` — **The console showing handlers running in priority order**
  - The Unity Console after one BeginTurn call, showing the three log lines in order: status effects, then enemy move, then (if you log the banner too) the UI update — evidence the tiers run in priority order. Crop to the three consecutive log lines.

