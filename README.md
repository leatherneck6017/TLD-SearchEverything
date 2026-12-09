# Search Everything

[![Total Downloads](https://img.shields.io/github/downloads/leatherneck6017/TLD-SearchEverything/total.svg?label=total%20downloads)](https://github.com/leatherneck6017/TLD-SearchEverything/releases)
[![Latest Downloads](https://img.shields.io/github/downloads/leatherneck6017/TLD-SearchEverything/latest/total.svg?label=latest%20downloads)](https://github.com/leatherneck6017/TLD-SearchEverything/releases/latest)

QoL additions for finding things in The Long Dark's menus. The mod is built in separate features so more can be added over time.

![Search Everything](imgs/SearchEverything.gif)

**Search Everything includes crafting search, so remove CraftingSearch. If both are installed, Search Everything skips its own crafting search and shows a warning in the crafting menu.**

## Features

### Recipe Book: ALL tab

The recipe book normally splits recipes by cooking tool (COOKING POT, COOKING SKILLET, NO TOOL REQUIRED), so you have to check each tab to find a recipe. This adds an **ALL** tab below the other category buttons that lists every recipe once, under the header ALL RECIPES. Sorting by A-Z, time or calories works as usual, and the tab follows the mouse and gamepad navigation like the others. Each recipe in the list also shows a small icon for the cooking tool it needs, so you can tell at a glance whether it takes a COOKING POT, a COOKING SKILLET or no tool.

- Only the recipe book gets the tab. The cooking panel you open at a fire is unchanged.
- Recipes hidden by other mods (for example Blueprint Cleaner) stay hidden.

### Recipe Book: recipe search

A **SEARCH RECIPES** box sits above the category buttons in the recipe book. It uses the same vanilla-styled box the backpack, container transfer and crafting searches share. Click it and type to narrow the list. It works on the ALL tab and on every other tab, and the box is empty each time you open the recipe book.

A plain search looks at recipe names and ingredients (not case sensitive). The rest of what you type is one substring, so `ACORN BANNOCK` only matches text that contains those two words together. To search just one field, start with a prefix (these aren't case sensitive either, and a space after the prefix is fine):

| What it searches | Prefixes | Examples |
| :--- | :--- | :--- |
| Names and ingredients | (no prefix) | `BANNOCK`, `FLOUR` |
| Recipe name only | `NAME:`, `NAME!`, `NAME/`, `NAME\` | `NAME:BANNOCK`, `NAME! SOUP` |
| Ingredients only | `ING:`, `ING!`, `ING/`, `ING\`<br>`INGREDIENT:`, `INGREDIENT!`, `INGREDIENT/`, `INGREDIENT\` | `ING:FLOUR`, `INGREDIENT/ GUT` |

Ingredient search uses the names shown on the recipe, from its dish blueprint: required gear, powder and liquid. If a plain cookable lists potable water, that counts too. Cooking tools (the pot or skillet tabs) aren't ingredients.

- Press Tab to focus the box, or Tab again to leave it. You can also turn on AUTO-FOCUS RECIPE BOOK in MOD SETTINGS so the box is focused when the recipe book opens. While you are typing, game hotkeys (including the one that opens the recipe book) and Escape do nothing to the game. Press Escape, Enter, or the mouse back button to leave the box, or click the **X** (or press SHIFT+BACKSPACE) to clear it and keep typing.
- The box is for mouse and keyboard. It is only added to the recipe book, not to the cooking panel at a fire.

### Backpack and container transfer: item search

A **SEARCH ITEMS** box uses the same vanilla-styled box as the recipe book. In the backpack it sits next to the BACKPACK title, and on the container transfer screen it sits above the container list on the right. Type to narrow the list to items whose name contains your text (not case sensitive). The box is empty each time you open the backpack or the transfer screen, and the current category tab still applies, so you can search inside FOOD or TOOLS. Coming back from an item's ACTIONS screen in the backpack keeps your search; closing and reopening the backpack still clears it.

The transfer screen has one box, not one per list. Those two lists already share a category tab, and you're usually looking for an item on either side, so the same query filters both the backpack and the container.

Prefixes such as NAME: and ING: are only for the recipe book. In the backpack and on the transfer screen, `NAME:CLOTH` is just the letters to look for in the item's name.

- Press Tab to focus the box, or Tab again to leave it. You can also turn on AUTO-FOCUS BACKPACK or AUTO-FOCUS CONTAINER TRANSFER in MOD SETTINGS so the box is focused when that panel opens. While you are typing, game hotkeys and Escape do nothing to the game. Press Escape, Enter, or the mouse back button to leave the box, or click the **X** (or press SHIFT+BACKSPACE) to clear it and keep typing.
- The boxes are for mouse and keyboard.

### Crafting: blueprint search

A **SEARCH BLUEPRINTS (WITH OR WITHOUT A PREFIX)** box sits above the BLUEPRINTS header in the crafting menu. A plain search looks at blueprint names and ingredients (not case sensitive), and if [ModdedBlueprintUtils](https://github.com/leatherneck6017/TLD-ModdedBlueprintUtils) is installed it also matches a blueprint's source mod or pack name. The NAME: and ING: / INGREDIENT: prefixes (and the ! / / \ variants) work the same way they do in the recipe book. The box is empty each time you open the crafting menu, and the current category and filter still apply.

If Crafting Search is also installed, Search Everything leaves the crafting menu alone so you don't end up with two boxes. Each time you open crafting you'll see **SEARCH EVERYTHING: REMOVE CRAFTINGSEARCH TO USE THE BUILT-IN CRAFTING SEARCH** just above the button legend at the bottom of the menu, and the log will mention it once at startup. Remove CraftingSearch if you want this mod to handle crafting search.

- Press Tab to focus the box, or Tab again to leave it. You can also turn on AUTO-FOCUS CRAFTING in MOD SETTINGS so the box is focused when the crafting menu opens. Escape, Enter, or the mouse back button also leave it without closing the menu, and typing doesn't fire game hotkeys. Click the **X** or press SHIFT+BACKSPACE to clear the box and keep typing.

## Requirements

- The Long Dark (tested on v2.61)
- MelonLoader 0.7.2
- ModSettings

## Installation

1. Download the latest release and extract it.
2. Install ModSettings if you have not already.
3. Copy the `SearchEverything` folder into your game's `Mods` folder (for example, `E:\SteamLibrary\steamapps\common\TheLongDark\Mods`), so it looks like this:

   ```
   TheLongDark
   └── Mods
       └── SearchEverything
           ├── SearchEverything.dll
           └── manifest.json
   ```

   MelonLoader only loads a mod in a subfolder when `manifest.json` is next to the DLL, so keep both files together.
4. Launch the game.

## Settings

In-game, open OPTIONS > MOD SETTINGS > SEARCH EVERYTHING (requires ModSettings):

- **AUTO-FOCUS BACKPACK** (default off): when the backpack opens, the SEARCH ITEMS box is focused so you can type right away. Game hotkeys won't work until you press Escape, Enter, or the mouse back button to leave the box.
- **AUTO-FOCUS CONTAINER TRANSFER** (default off): the same, for the SEARCH ITEMS box on the container transfer screen.
- **AUTO-FOCUS RECIPE BOOK** (default off): the same, for the SEARCH RECIPES box in the recipe book.
- **AUTO-FOCUS CRAFTING** (default off): the same, for the SEARCH BLUEPRINTS box in the crafting menu.

These are saved by ModSettings in `Mods/SearchEverything/SearchEverything.json`. If you still have an older `Mods/SearchEverything.json`, it's moved there automatically. A change applies the next time you open that panel. If CraftingSearch is also installed, AUTO-FOCUS CRAFTING does nothing because this mod isn't handling the crafting box.

Offsets and the debug log are still MelonPreferences. Run the game once, then open `UserData/MelonPreferences.cfg` and look for `[SearchEverything]`:

- `SearchBoxOffsetX` / `SearchBoxOffsetY` (default `0`): move the SEARCH RECIPES box by that many UI units (right and up are positive) if it is not where you want it.
- `InventorySearchBoxOffsetX` / `InventorySearchBoxOffsetY` (default `0`): the same, for the backpack's SEARCH ITEMS box.
- `ContainerSearchBoxOffsetX` / `ContainerSearchBoxOffsetY` (default `0`): the same, for the container transfer SEARCH ITEMS box.
- `CraftingSearchBoxOffsetX` / `CraftingSearchBoxOffsetY` (default `0`): the same, for the crafting SEARCH BLUEPRINTS box.
- `DebugLog` (default `false`): writes extra diagnostics to the MelonLoader log. Turn it on if a tab or search box looks wrong, and include `MelonLoader/Latest.log` when you report it.

## Credits

- Hinterland Studio for creating this amazing game
- Other TLD modders for inspiration and reference materials
- The TLD Modding Discord server for guidance, testing, and feedback
- Modding Framework and Libraries: MelonLoader, Harmony (HarmonyLib), Il2CppInterop, and ModSettings

## Building from Source

1. Clone or open the project in Visual Studio / .NET SDK targeting `net6.0`.
2. Update `TLDPath` in `src/SearchEverything/SearchEverything.csproj` to point to your The Long Dark installation directory (currently set to `E:\SteamLibrary\steamapps\common\TheLongDark`).
3. Build the project so references from `$(TLDPath)\MelonLoader\net6\*.dll` and `$(TLDPath)\MelonLoader\Il2CppAssemblies\*.dll` resolve, along with `$(TLDPath)\Mods\ModSettings.dll`.
4. On a successful build, `BuildActions.targets` copies `SearchEverything.dll` and `manifest.json` into `Mods\SearchEverything\` automatically.

## Issues

If you encounter any, please report them on the [GitHub Issues](https://github.com/leatherneck6017/TLD-SearchEverything/issues) page or contact me directly on the [TLD Modding Discord](https://discord.gg/tldmodding) (@leatherneck6017).

## AI Disclaimer

AI tools were consulted during the development of this mod as part of my learning process for exploring The Long Dark's IL2CPP APIs and troubleshooting. All code was tested and verified in-game.

## License

This project is open source and available under the [MIT License](LICENSE.txt).
