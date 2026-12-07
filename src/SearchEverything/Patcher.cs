using HarmonyLib;

namespace SearchEverything
{
    // MelonLoader's automatic PatchAll is disabled. Enable hooks go on at LateInitialize;
    // the rest of each panel is patched one patch per frame by Prewarm after a save loads,
    // or by the panel's Enable prefix if it opens before its turn.
    internal static class Patcher
    {
        private static HarmonyLib.Harmony s_harmony;
        private static Group s_inventory, s_container, s_cooking, s_crafting;
        private static Group[] s_groups;

        private sealed class Group
        {
            private readonly System.Collections.Generic.List<System.Action> steps = new();
            private int next;

            internal bool Done => next >= steps.Count;
            internal void Add(System.Action step) => steps.Add(step);
            internal void ApplyNext() => steps[next++]();

            internal void ApplyRest()
            {
                while (!Done)
                    ApplyNext();
            }
        }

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
            BuildQueue(craftingConflict);
        }

        // panel patches first (they're what hit on first open), then the search boxes, then KeyBlock
        private static void BuildQueue(bool craftingConflict)
        {
            s_inventory = ClassGroup(
                typeof(Inventory.Panel_Inventory_Update),
                typeof(Inventory.Panel_Inventory_UpdateFilteredInventoryList));
            s_container = ClassGroup(
                typeof(Inventory.Panel_Container_Update),
                typeof(Inventory.Panel_Container_UpdateFilteredInventoryList),
                typeof(Inventory.Panel_Container_UpdateFilteredContainerList));
            s_cooking = ClassGroup(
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
            s_crafting = new Group();
            if (!craftingConflict)
                Crafting.CraftingPatches.AddRestSteps(s_harmony, s_crafting.Add);
            s_groups = [s_inventory, s_container, s_cooking, s_crafting];
        }

        private static Group ClassGroup(params System.Type[] types)
        {
            var group = new Group();
            foreach (var type in types)
                group.Add(() => s_harmony.CreateClassProcessor(type).Patch());
            return group;
        }

        // true if a patch was applied this frame
        internal static bool ApplyNextPatch()
        {
            foreach (var group in s_groups)
            {
                if (group.Done)
                    continue;
                group.ApplyNext();
                return true;
            }
            return false;
        }

        internal static void EnsureInventory() => s_inventory.ApplyRest();

        internal static void EnsureContainer() => s_container.ApplyRest();

        internal static void EnsureCooking() => s_cooking.ApplyRest();

        internal static void EnsureCrafting() => s_crafting.ApplyRest();

        private static void Patch(params System.Type[] types)
        {
            foreach (var type in types)
                s_harmony.CreateClassProcessor(type).Patch();
        }
    }
}
