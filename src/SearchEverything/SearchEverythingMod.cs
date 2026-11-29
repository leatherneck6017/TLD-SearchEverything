using MelonLoader;

namespace SearchEverything
{
    public class SearchEverythingMod : MelonMod
    {
        private static MelonPreferences_Entry<bool> s_debug;
        private static MelonPreferences_Entry<int> s_boxOffsetX;
        private static MelonPreferences_Entry<int> s_boxOffsetY;
        private static MelonPreferences_Entry<int> s_inventoryOffsetX;
        private static MelonPreferences_Entry<int> s_inventoryOffsetY;
        private static MelonPreferences_Entry<int> s_containerOffsetX;
        private static MelonPreferences_Entry<int> s_containerOffsetY;
        private static MelonPreferences_Entry<int> s_craftingOffsetX;
        private static MelonPreferences_Entry<int> s_craftingOffsetY;

        // UI units added to the automatic position of each search box
        internal static int BoxOffsetX => s_boxOffsetX?.Value ?? 0;
        internal static int BoxOffsetY => s_boxOffsetY?.Value ?? 0;
        internal static int InventoryOffsetX => s_inventoryOffsetX?.Value ?? 0;
        internal static int InventoryOffsetY => s_inventoryOffsetY?.Value ?? 0;
        internal static int ContainerOffsetX => s_containerOffsetX?.Value ?? 0;
        internal static int ContainerOffsetY => s_containerOffsetY?.Value ?? 0;
        internal static int CraftingOffsetX => s_craftingOffsetX?.Value ?? 0;
        internal static int CraftingOffsetY => s_craftingOffsetY?.Value ?? 0;

        public override void OnInitializeMelon()
        {
            var category = MelonPreferences.CreateCategory("SearchEverything");
            s_debug = category.CreateEntry("DebugLog", false, "Write extra diagnostics to the MelonLoader log");
            s_boxOffsetX = category.CreateEntry("SearchBoxOffsetX", 0, "Move the recipe search box right (negative = left), in UI units");
            s_boxOffsetY = category.CreateEntry("SearchBoxOffsetY", 0, "Move the recipe search box up (negative = down), in UI units");
            s_inventoryOffsetX = category.CreateEntry("InventorySearchBoxOffsetX", 0, "Move the backpack search box right (negative = left), in UI units");
            s_inventoryOffsetY = category.CreateEntry("InventorySearchBoxOffsetY", 0, "Move the backpack search box up (negative = down), in UI units");
            s_containerOffsetX = category.CreateEntry("ContainerSearchBoxOffsetX", 0, "Move the container transfer search box right (negative = left), in UI units");
            s_containerOffsetY = category.CreateEntry("ContainerSearchBoxOffsetY", 0, "Move the container transfer search box up (negative = down), in UI units");
            s_craftingOffsetX = category.CreateEntry("CraftingSearchBoxOffsetX", 0, "Move the crafting search box right (negative = left), in UI units");
            s_craftingOffsetY = category.CreateEntry("CraftingSearchBoxOffsetY", 0, "Move the crafting search box up (negative = down), in UI units");

            KeyBlock.IsFocused = () => SearchBox.AnyFocused;
            KeyBlock.Apply(HarmonyInstance);
        }

        // wait until every mod has registered, then decide whether CraftingSearch is already handling the crafting menu
        public override void OnLateInitializeMelon()
        {
            Crafting.CraftingConflict.Detect();
            if (Crafting.CraftingConflict.Present)
                Crafting.CraftingPatches.ApplyConflictWarning(HarmonyInstance);
            else
                Crafting.CraftingPatches.Apply(HarmonyInstance);
        }

        internal static void Debug(string message)
        {
            if (s_debug != null && s_debug.Value)
                MelonLogger.Msg(message);
        }

        internal static void Warn(string message) => MelonLogger.Warning(message);
    }
}
