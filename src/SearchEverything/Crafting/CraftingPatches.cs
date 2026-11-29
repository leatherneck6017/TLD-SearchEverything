using HarmonyLib;
using Il2Cpp;

namespace SearchEverything.Crafting
{
    internal static class CraftingPatches
    {
        private static bool s_restApplied;

        internal static void ApplyEnables(HarmonyLib.Harmony harmony)
        {
            var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            var type = typeof(CraftingPatches);
            var prefix = new HarmonyMethod(type.GetMethod(nameof(Enable_Prefix), flags));
            var postfix = new HarmonyMethod(type.GetMethod(nameof(Enable_Postfix), flags));

            harmony.Patch(
                AccessTools.Method(typeof(Panel_Crafting), nameof(Panel_Crafting.Enable), [typeof(bool), typeof(bool)]),
                prefix: prefix, postfix: postfix);

            var enableSimple = AccessTools.Method(typeof(Panel_Crafting), nameof(Panel_Crafting.Enable), [typeof(bool)]);
            if (enableSimple != null)
                harmony.Patch(enableSimple, prefix: prefix, postfix: postfix);
        }

        // ApplyFilter, Update and scroll hooks — first time the crafting panel opens
        internal static void ApplyRest(HarmonyLib.Harmony harmony)
        {
            if (s_restApplied)
                return;
            s_restApplied = true;
            var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            var type = typeof(CraftingPatches);

            harmony.Patch(
                AccessTools.Method(typeof(Panel_Crafting), "ApplyFilter"),
                prefix: new HarmonyMethod(type.GetMethod(nameof(ApplyFilter_Prefix), flags)),
                postfix: new HarmonyMethod(type.GetMethod(nameof(ApplyFilter_Postfix), flags)));

            harmony.Patch(
                AccessTools.Method(typeof(Panel_Crafting), "Update"),
                prefix: new HarmonyMethod(type.GetMethod(nameof(Update_Prefix), flags)));

            ScrollListSync.PatchScrollBehaviour(harmony);
        }

        // only the warning hook is applied when CraftingSearch is already loaded
        internal static void ApplyConflictWarning(HarmonyLib.Harmony harmony)
        {
            var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            var type = typeof(CraftingPatches);

            void PatchEnable(System.Type[] args)
            {
                var method = AccessTools.Method(typeof(Panel_Crafting), nameof(Panel_Crafting.Enable), args);
                if (method != null)
                    harmony.Patch(method, postfix: new HarmonyMethod(type.GetMethod(nameof(ConflictEnable_Postfix), flags)));
            }

            PatchEnable([typeof(bool), typeof(bool)]);
            PatchEnable([typeof(bool)]);
        }

        private static void ConflictEnable_Postfix(Panel_Crafting __instance, bool enable)
        {
            if (enable)
                CraftingConflict.WarnOnOpen(__instance);
            else
                CraftingConflict.Hide();
        }

        private static bool Enable_Prefix(Panel_Crafting __instance, bool enable)
        {
            Patcher.EnsureCrafting();
            if (!enable && CraftingSearchUI.HoldOpen())
                return false;
            if (enable)
                CraftingSearchUI.Prepare(__instance);
            return true;
        }

        private static void Enable_Postfix(Panel_Crafting __instance, bool enable)
        {
            if (enable)
                CraftingSearchUI.Open(__instance);
            else
                CraftingSearchUI.Close();
        }

        private static void ApplyFilter_Prefix() => NameSearch.RestoreDetailRoots();

        private static void ApplyFilter_Postfix(Panel_Crafting __instance) =>
            NameSearch.ApplySearchFilter(__instance);

        private static void Update_Prefix(Panel_Crafting __instance)
        {
            // Tab / Escape / Enter are handled in PanelSearch.Tick, shared with the other menus
            CraftingSearchUI.Tick(__instance);
        }
    }
}
