using HarmonyLib;

namespace SearchEverything
{
    // MelonLoader's automatic PatchAll is disabled. Enable hooks go on at LateInitialize;
    // the rest of each panel is patched the first time that panel opens.
    internal static class Patcher
    {
        private static HarmonyLib.Harmony s_harmony;
        private static bool s_inventory, s_container, s_cooking, s_crafting;

        internal static void Startup(HarmonyLib.Harmony harmony, bool craftingConflict)
        {
            s_harmony = harmony;
            Patch(
                typeof(Inventory.Panel_Inventory_Enable),
                typeof(Inventory.Panel_Inventory_EnableSimple),
                typeof(Inventory.Panel_Container_EnableDetailed),
                typeof(Inventory.Panel_Container_Enable),
                typeof(RecipeBook.Panel_Cooking_Enable));
            if (craftingConflict)
                Crafting.CraftingPatches.ApplyConflictWarning(harmony);
            else
                Crafting.CraftingPatches.ApplyEnables(harmony);
            KeyBlock.Arm(harmony);
        }

        internal static void EnsureInventory()
        {
            if (s_inventory)
                return;
            s_inventory = true;
            Patch(
                typeof(Inventory.Panel_Inventory_Update),
                typeof(Inventory.Panel_Inventory_UpdateFilteredInventoryList));
        }

        internal static void EnsureContainer()
        {
            if (s_container)
                return;
            s_container = true;
            Patch(
                typeof(Inventory.Panel_Container_Update),
                typeof(Inventory.Panel_Container_UpdateFilteredInventoryList),
                typeof(Inventory.Panel_Container_UpdateFilteredContainerList));
        }

        internal static void EnsureCooking()
        {
            if (s_cooking)
                return;
            s_cooking = true;
            Patch(
                typeof(RecipeBook.CategoryNavigation_OnNavigationChanged),
                typeof(RecipeBook.Panel_Cooking_UpdateFilterIndex),
                typeof(RecipeBook.FilterButton_FilterName),
                typeof(RecipeBook.FilterButton_PassesFilter),
                typeof(RecipeBook.FilterButton_GetCookingPotItem),
                typeof(RecipeBook.FilterButton_GetCookingPotItemName),
                typeof(RecipeBook.FilterButton_IsValidFilter),
                typeof(RecipeBook.FilterButton_IsGearItemInFilter),
                typeof(RecipeBook.Panel_Cooking_UpdateCookableItem),
                typeof(RecipeBook.CookableListItem_SetCookable),
                typeof(RecipeBook.Panel_Cooking_RefreshFoodList),
                typeof(RecipeBook.Panel_Cooking_Update),
                typeof(RecipeBook.Panel_Cooking_OnDestroy));
        }

        internal static void EnsureCrafting()
        {
            if (s_crafting)
                return;
            s_crafting = true;
            Crafting.CraftingPatches.ApplyRest(s_harmony);
        }

        private static void Patch(params System.Type[] types)
        {
            foreach (var type in types)
                s_harmony.CreateClassProcessor(type).Patch();
        }
    }
}
