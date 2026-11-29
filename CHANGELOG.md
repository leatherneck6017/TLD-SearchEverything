# Changelog

All notable changes to **Search Everything** will be documented in this file.

## [1.0.0] - 28-Nov-26

### Added

- Recipe book: a new ALL tab under the category buttons in the journal recipe book. It lists every recipe from the COOKING POT, COOKING SKILLET and NO TOOL REQUIRED tabs once, under the header ALL RECIPES. Sorting (A-Z, time, calories) works as it does on the other tabs.
- Recipe book: a SEARCH RECIPES box above the category buttons, using the same vanilla-styled box the other menus share. A plain search filters by recipe name or ingredients; NAME: and ING: / INGREDIENT: prefixes (plus the ! / / \ variants) narrow it to one field. The box is cleared whenever the recipe book opens, and typing in it doesn't trigger game hotkeys or close the panel.
- Recipe book: every row in the ALL list shows the cooking pot, cooking skillet or no tool icon for the tab it belongs to.
- Backpack and container transfer: a SEARCH ITEMS box. In the backpack it sits to the right of the word BACKPACK, vertically centered on the title, with a small gap after the word and before the top mini-nav icons (it shrinks only if that gap is narrower than the usual box). It doesn't move the title or weight bar. On the container transfer screen the box sits on the container side, in the empty area above the container title and weight bar, right-aligned with a 10 UI-unit margin from the right edge of that column. A plain search filters by item name (the current category still applies). The transfer screen uses one box for both lists. Prefixes stay on the recipe book and crafting menu.
- Crafting: a SEARCH BLUEPRINTS box above the BLUEPRINTS header, with the same name / ingredient / prefix behaviour as the recipe book (including mod or pack names when ModdedBlueprintUtils is installed). If CraftingSearch is already loaded, this feature is skipped and opening the crafting menu shows SEARCH EVERYTHING: REMOVE CRAFTINGSEARCH TO USE THE BUILT-IN CRAFTING SEARCH just above the button legend at the bottom of the panel.
- Tab focuses the search box, or leaves it if it's already focused, in the recipe book, backpack, container transfer and crafting menus. Tab doesn't trigger other game actions while the box is on screen. Escape or Enter also leave the box without closing the panel.
- Preferences `SearchBoxOffsetX` and `SearchBoxOffsetY` to nudge the recipe search box, plus `InventorySearchBoxOffsetX` / `InventorySearchBoxOffsetY`, `ContainerSearchBoxOffsetX` / `ContainerSearchBoxOffsetY`, and `CraftingSearchBoxOffsetX` / `CraftingSearchBoxOffsetY` for the other menus.
- The cooking panel at a fire is unchanged.
- Optional `DebugLog` preference (default off) in `UserData/MelonPreferences.cfg`.
