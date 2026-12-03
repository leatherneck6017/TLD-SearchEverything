using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Cooking;

namespace SearchEverything.RecipeBook
{
    [HarmonyPatch(typeof(Panel_Cooking), nameof(Panel_Cooking.Enable))]
    internal static class Panel_Cooking_Enable
    {
        private static bool Prefix(Panel_Cooking __instance, bool enable)
        {
            Patcher.EnsureCooking();
            // typing in the search box must not let a close request through
            if (!enable && RecipeSearch.HoldOpen(__instance))
                return false;
            if (enable)
            {
                AllTab.Prepare(__instance);
                RecipeSearch.Prepare(__instance);
            }
            return true;
        }

        private static void Postfix(Panel_Cooking __instance, bool enable)
        {
            if (enable)
            {
                AllTab.Verify(__instance);
                RecipeSearch.Open(__instance);
            }
            else
                RecipeSearch.Close();
        }
    }

    [HarmonyPatch(typeof(CategoryButtonNavigation), nameof(CategoryButtonNavigation.OnNavigationChanged))]
    internal static class CategoryNavigation_OnNavigationChanged
    {
        private static void Postfix(UIButton button)
        {
            if (AllTab.IsAllButton(button))
            {
                if (!AllTab.IsSelected())
                    AllTab.Select();
            }
            else if (AllTab.IsSelected())
                AllTab.SelectVanilla(button);
        }
    }

    [HarmonyPatch(typeof(Panel_Cooking), nameof(Panel_Cooking.UpdateFilterIndex))]
    internal static class Panel_Cooking_UpdateFilterIndex
    {
        private static void Postfix(Panel_Cooking __instance)
        {
            if (__instance.m_ShowingAsRecipeBook)
                AllTab.HideIcon();
            if (AllTab.IsSelected())
                __instance.m_RecipesHeader.text = AllTab.Title;
            AllTab.RefreshHighlight();
        }
    }

    [HarmonyPatch(typeof(CookingToolPanelFilterButton), nameof(CookingToolPanelFilterButton.FilterName), MethodType.Getter)]
    internal static class FilterButton_FilterName
    {
        private static void Postfix(CookingToolPanelFilterButton __instance, ref string __result)
        {
            if (AllTab.IsAll(__instance))
                __result = AllTab.Title;
        }
    }

    [HarmonyPatch(typeof(CookingToolPanelFilterButton), nameof(CookingToolPanelFilterButton.PassesFilter))]
    internal static class FilterButton_PassesFilter
    {
        private static bool Prefix(CookingToolPanelFilterButton __instance, CookableItem cookableItem, ref bool __result)
        {
            if (!AllTab.IsAll(__instance))
                return true;
            __result = AllTab.AnyTabPasses(cookableItem);
            return false;
        }

        // the recipe search narrows every tab, ALL included, while the game rebuilds its list
        private static void Postfix(CookableItem cookableItem, ref bool __result)
        {
            RecipeSearch.Filter(cookableItem, ref __result);
        }
    }

    [HarmonyPatch(typeof(CookingToolPanelFilterButton), nameof(CookingToolPanelFilterButton.GetCookingPotItem))]
    internal static class FilterButton_GetCookingPotItem
    {
        private static bool Prefix(CookingToolPanelFilterButton __instance, ref CookingPotItem __result)
        {
            if (!AllTab.IsAll(__instance))
                return true;
            __result = AllTab.FirstRealTab()?.GetCookingPotItem();
            return false;
        }
    }

    [HarmonyPatch(typeof(CookingToolPanelFilterButton), nameof(CookingToolPanelFilterButton.GetCookingPotItemName))]
    internal static class FilterButton_GetCookingPotItemName
    {
        private static bool Prefix(CookingToolPanelFilterButton __instance, ref string __result)
        {
            if (!AllTab.IsAll(__instance))
                return true;
            __result = AllTab.FirstRealTab()?.GetCookingPotItemName() ?? "";
            return false;
        }
    }

    [HarmonyPatch(typeof(CookingToolPanelFilterButton), nameof(CookingToolPanelFilterButton.IsValidFilter))]
    internal static class FilterButton_IsValidFilter
    {
        private static bool Prefix(CookingToolPanelFilterButton __instance, ref bool __result)
        {
            if (!AllTab.IsAll(__instance))
                return true;
            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(CookingToolPanelFilterButton), nameof(CookingToolPanelFilterButton.IsGearItemInFilter))]
    internal static class FilterButton_IsGearItemInFilter
    {
        private static bool Prefix(CookingToolPanelFilterButton __instance, ref bool __result)
        {
            if (!AllTab.IsAll(__instance))
                return true;
            __result = false;
            return false;
        }
    }

    // the detail pane and warning use the selected tab's pot and gear data; ALL has none, so borrow the tab this recipe belongs to
    [HarmonyPatch(typeof(Panel_Cooking), "UpdateCookableItem")]
    internal static class Panel_Cooking_UpdateCookableItem
    {
        private static bool s_applied;
        private static int s_index;
        private static CookingPotItem s_pot;

        private static void Prefix(Panel_Cooking __instance)
        {
            if (s_applied || !AllTab.IsSelected())
                return;
            var tab = AllTab.RealTabFor(__instance.GetSelectedCookableItem());
            if (tab == null)
                return;
            int index = __instance.m_ValidFilterButtons.IndexOf(tab);
            if (index < 0)
                return;
            s_index = __instance.m_SelectedFilterIndex;
            s_pot = __instance.m_CookingPotInteractedWith;
            __instance.m_SelectedFilterIndex = index;
            __instance.m_CookingPotInteractedWith = tab.GetCookingPotItem();
            s_applied = true;
        }

        private static void Finalizer(Panel_Cooking __instance)
        {
            if (!s_applied)
                return;
            __instance.m_SelectedFilterIndex = s_index;
            __instance.m_CookingPotInteractedWith = s_pot;
            s_applied = false;
        }
    }

    // rows in the ALL list show their availability against the tool that recipe belongs to, plus that tool's icon
    [HarmonyPatch(typeof(CookableListItem), nameof(CookableListItem.SetCookable))]
    internal static class CookableListItem_SetCookable
    {
        private static void Prefix(CookableItem cookableItem, ref CookingPotItem cookingPot)
        {
            if (AllTab.IsSelected())
                cookingPot = AllTab.ToolFor(cookableItem, cookingPot);
        }

        private static void Postfix(CookableListItem __instance, CookableItem cookableItem)
        {
            RowToolIcon.Update(__instance, cookableItem);
        }
    }
}
