using Il2Cpp;
using UnityEngine;

namespace SearchEverything
{
    // One piece of first-open work per frame once a save is loaded: the deferred panel patches,
    // then the search boxes and ALL tab, then the KeyBlock input patches. Each panel's Enable
    // prefix still finishes its own patches if it opens first.
    internal static class Prewarm
    {
        private const float StartDelay = 3f;

        private static readonly System.Func<bool>[] s_ui =
        [
            Inventory.BackpackSearch.Prebuild,
            Inventory.ContainerSearch.Prebuild,
            RecipeBook.AllTab.Prebuild,
            RecipeBook.RecipeSearch.Prebuild,
            Crafting.CraftingSearchUI.Prebuild,
        ];
        private static float s_inGameSince = -1f;

        internal static void Tick()
        {
            if (!GameManager.HasPlayerObject() || GameManager.IsMainMenuActive() || SceneManager.IsLoading())
                return;
            if (s_inGameSince < 0f)
                s_inGameSince = Time.unscaledTime;
            if (Time.unscaledTime - s_inGameSince < StartDelay)
                return;

            if (Patcher.ApplyNextPatch())
                return;
            if (PrebuildNext())
                return;
            KeyBlock.ApplyNext();
        }

        // builds the first missing box. Steps already built or not ready yet (panel not loaded)
        // return false, so a box lost to a scene reload is rebuilt on a later frame
        private static bool PrebuildNext()
        {
            foreach (var step in s_ui)
                if (step())
                    return true;
            return false;
        }
    }
}
