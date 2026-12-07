# Changelog

All notable changes to **Search Everything** will be documented in this file.

## [1.0.2] - 2026-12-07

### Fixed

- Cut the big hitch the first time the backpack, container transfer screen, recipe book or crafting menu opens. The patches each menu needs are now applied one per frame in the background a few seconds after a save loads, instead of all at once when the menu opens. If a menu is opened before its turn, it still applies its own patches right away.
- The search boxes for the backpack, container transfer screen, recipe book and crafting menu, and the recipe book's ALL tab, are now built one per frame in the background after a save loads, instead of on the first open. A box lost when the interface reloads is rebuilt in the background too.
- The input patches that block hotkeys while typing are now applied one per frame instead of two, which halves those small background bumps.
- Later search boxes reuse the background sprite found for the first box instead of searching for it again.

## [1.0.1] - 2026-12-02

### Fixed

- Fixed an error spam when switching to the ALL tab in the recipe book. Cook times and warnings on the detail pane now follow the pot, skillet, or no-tool tab the selected recipe belongs to, the same as the row icons already did.

## [1.0.0] - 01-Dec-26

### Fixed

- The mouse back button (and the other side button) now leaves the focused search box without closing the panel, the same as Escape. This also covers QoL's Alternative Back, which used to do nothing while the box was focused.
- Backpack: keep the previous search when returning from an item's ACTIONS screen. Closing and reopening the backpack still clears it.

### Changed

- Settings file now lives in `Mods/SearchEverything/` (your existing settings are moved automatically).

### Added

- Recipe book: a new ALL tab under the category buttons in the recipe book. It lists every recipe from the COOKING POT, COOKING SKILLET and NO TOOL REQUIRED tabs once, under the header ALL RECIPES. Sorting (A-Z, time, calories) works as it does on the other tabs.
- Recipe book: a SEARCH RECIPES box above the category buttons, using the same vanilla-styled box the other menus share. A plain search filters by recipe name or ingredients; NAME: and ING: / INGREDIENT: prefixes (plus the ! / / \ variants) narrow it to one field. The box is cleared whenever the recipe book opens, and typing in it doesn't trigger game hotkeys or close the panel.
- Recipe book: every row in the ALL list shows the cooking pot, cooking skillet or no tool icon for the tab it belongs to.
- Backpack and container transfer: a SEARCH ITEMS box. In the backpack it sits next to the BACKPACK title, and on the container transfer screen it sits above the container list on the right. A plain search filters by item name (the current category still applies). The transfer screen uses one box for both lists. Prefixes stay on the recipe book and crafting menu.
- Crafting: a SEARCH BLUEPRINTS box above the BLUEPRINTS header, with the same name / ingredient / prefix behaviour as the recipe book (including mod or pack names when ModdedBlueprintUtils is installed). If CraftingSearch is already loaded, this feature is skipped and opening the crafting menu shows SEARCH EVERYTHING: REMOVE CRAFTINGSEARCH TO USE THE BUILT-IN CRAFTING SEARCH just above the button legend at the bottom of the panel.
- Tab focuses the search box, or leaves it if it's already focused, in the recipe book, backpack, container transfer and crafting menus. Tab doesn't trigger other game actions while the box is on screen. Escape, Enter, or the mouse back button also leave the box without closing the panel.
- SHIFT+BACKSPACE clears the focused search box, the same as clicking the **X**, in the recipe book, backpack, container transfer and crafting menus. The list goes back to unfiltered, and the box stays focused so you can keep typing.
- A MOD SETTINGS page (SEARCH EVERYTHING) with AUTO-FOCUS BACKPACK, AUTO-FOCUS CONTAINER TRANSFER, AUTO-FOCUS RECIPE BOOK and AUTO-FOCUS CRAFTING, all off by default. When a toggle is on, that panel's search box is focused when the panel opens so you can type right away. The key that opened the panel isn't typed into the box, and hotkeys stay blocked until you press Escape, Enter, or the mouse back button to leave it. Requires ModSettings. If CraftingSearch is also installed, AUTO-FOCUS CRAFTING does nothing because this mod isn't handling that box.
- Preferences `SearchBoxOffsetX` and `SearchBoxOffsetY` to nudge the recipe search box, plus `InventorySearchBoxOffsetX` / `InventorySearchBoxOffsetY`, `ContainerSearchBoxOffsetX` / `ContainerSearchBoxOffsetY`, and `CraftingSearchBoxOffsetX` / `CraftingSearchBoxOffsetY` for the other menus.
- The cooking panel at a fire is unchanged.
- Optional `DebugLog` preference (default off) in `UserData/MelonPreferences.cfg`.
