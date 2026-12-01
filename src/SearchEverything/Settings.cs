using System;
using System.IO;
using MelonLoader.Utils;
using ModSettings;

namespace SearchEverything
{
    internal sealed class SearchEverythingSettings : JsonModSettings
    {
        // keep the json next to the dll in Mods/SearchEverything instead of the Mods root
        public SearchEverythingSettings() : base(Path.Combine("SearchEverything", "SearchEverything")) { }

        [Name("Auto-Focus Backpack")]
        [Description("When the backpack opens, the SEARCH ITEMS box is focused so you can type right away. Game hotkeys won't work until you press Escape, Enter, or the mouse back button to leave the box.")]
        public bool autoFocusBackpack = false;

        [Name("Auto-Focus Container Transfer")]
        [Description("When the container transfer screen opens, the SEARCH ITEMS box is focused so you can type right away. Game hotkeys won't work until you press Escape, Enter, or the mouse back button to leave the box.")]
        public bool autoFocusContainer = false;

        [Name("Auto-Focus Recipe Book")]
        [Description("When the recipe book opens, the SEARCH RECIPES box is focused so you can type right away. Game hotkeys won't work until you press Escape, Enter, or the mouse back button to leave the box.")]
        public bool autoFocusRecipeBook = false;

        [Name("Auto-Focus Crafting")]
        [Description("When the crafting menu opens, the SEARCH BLUEPRINTS box is focused so you can type right away. Game hotkeys won't work until you press Escape, Enter, or the mouse back button to leave the box.")]
        public bool autoFocusCrafting = false;
    }

    internal static class Settings
    {
        internal static SearchEverythingSettings Page;

        internal static bool AutoFocusBackpack => Page != null && Page.autoFocusBackpack;
        internal static bool AutoFocusContainer => Page != null && Page.autoFocusContainer;
        internal static bool AutoFocusRecipeBook => Page != null && Page.autoFocusRecipeBook;
        internal static bool AutoFocusCrafting => Page != null && Page.autoFocusCrafting;

        internal static void OnLoad()
        {
            string dir = Path.Combine(MelonEnvironment.ModsDirectory, "SearchEverything");
            string dest = Path.Combine(dir, "SearchEverything.json");
            string legacy = Path.Combine(MelonEnvironment.ModsDirectory, "SearchEverything.json");
            Directory.CreateDirectory(dir);
            // move an older Mods/SearchEverything.json into the folder if we haven't already
            if (File.Exists(legacy) && !File.Exists(dest))
                File.Move(legacy, dest);
            try
            {
                Page = new SearchEverythingSettings();
            }
            catch (Exception e)
            {
                // an unreadable json would leave us with no settings, so start fresh
                MelonLoader.MelonLogger.Warning("Couldn't read SearchEverything.json, resetting to defaults: " + e.GetBaseException().Message);
                File.Delete(dest);
                Page = new SearchEverythingSettings();
            }
            Page.AddToModSettings("Search Everything");
        }
    }
}
