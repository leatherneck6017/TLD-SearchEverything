using HarmonyLib;
using Il2Cpp;

namespace SearchEverything.RecipeBook
{
    // the game calls PassesFilter for every recipe inside RefreshFoodList, so the search only looks at the text there
    [HarmonyPatch(typeof(Panel_Cooking), nameof(Panel_Cooking.RefreshFoodList))]
    internal static class Panel_Cooking_RefreshFoodList
    {
        private static void Prefix(Panel_Cooking __instance) => RecipeSearch.BeginRefresh(__instance);

        private static void Postfix(Panel_Cooking __instance) => RecipeSearch.EndRefresh(__instance);
    }

    [HarmonyPatch(typeof(Panel_Cooking), "Update")]
    internal static class Panel_Cooking_Update
    {
        private static void Prefix(Panel_Cooking __instance) => RecipeSearch.Tick(__instance);
    }

    [HarmonyPatch(typeof(Panel_Cooking), "OnDestroy")]
    internal static class Panel_Cooking_OnDestroy
    {
        private static void Postfix() => RecipeSearch.OnPanelDestroyed();
    }
}
