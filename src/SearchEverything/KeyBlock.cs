using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace SearchEverything
{
    // Other mods and some game checks read keys with InputManager / Input.GetKeyDown, which keep running
    // even with Rewired maps off. These prefixes return false while a search box is focused. UIInput takes
    // its text from OnGUI events, so typing still works. Our own key checks go through Down, which skips the block.
    internal static class KeyBlock
    {
        private static bool s_bypass;
        private static int s_blockFrame = -1;
        private static int s_tabFrame = -1;

        // set by whichever search box is focused
        internal static System.Func<bool> IsFocused;

        // stay blocked for the rest of the frame after unfocus so Escape/Enter don't also close the panel
        private static bool Blocked
        {
            get
            {
                if (s_bypass)
                    return false;
                if (IsFocused != null && IsFocused())
                {
                    s_blockFrame = Time.frameCount;
                    return true;
                }
                return s_blockFrame == Time.frameCount;
            }
        }

        internal static void HoldThisFrame() => s_blockFrame = Time.frameCount;

        internal static bool Down(KeyCode key)
        {
            s_bypass = true;
            try { return Input.GetKeyDown(key); }
            finally { s_bypass = false; }
        }

        // Tab is stolen from the game while a search box is open, so we record it here
        internal static bool TabDown()
        {
            if (s_tabFrame == Time.frameCount)
                return true;
            if (Down(KeyCode.Tab))
            {
                s_tabFrame = Time.frameCount;
                return true;
            }
            return false;
        }

        private static bool Prefix(ref bool __result)
        {
            if (!Blocked)
                return true;
            __result = false;
            return false;
        }

        // hide Tab from the game while a search box is on screen, and remember the press for TabDown
        private static bool PrefixTab(KeyCode key, ref bool __result)
        {
            if (s_bypass)
                return true;
            if (key == KeyCode.Tab && SearchBox.AnyOpen)
            {
                s_bypass = true;
                try
                {
                    if (Input.GetKeyDown(KeyCode.Tab))
                        s_tabFrame = Time.frameCount;
                }
                finally { s_bypass = false; }
                __result = false;
                return false;
            }
            return Prefix(ref __result);
        }

        private static bool PrefixTabName(string name, ref bool __result)
        {
            if (s_bypass)
                return true;
            if (!string.IsNullOrEmpty(name) && name.Equals("tab", System.StringComparison.OrdinalIgnoreCase) && SearchBox.AnyOpen)
                return PrefixTab(KeyCode.Tab, ref __result);
            return Prefix(ref __result);
        }

        internal static void Apply(HarmonyLib.Harmony harmony)
        {
            var prefix = new HarmonyMethod(AccessTools.Method(typeof(KeyBlock), nameof(Prefix)));
            var prefixTab = new HarmonyMethod(AccessTools.Method(typeof(KeyBlock), nameof(PrefixTab)));
            var prefixTabName = new HarmonyMethod(AccessTools.Method(typeof(KeyBlock), nameof(PrefixTabName)));
            int failed = 0;
            string firstFailure = null;

            void TryPatch(MethodInfo method, HarmonyMethod hook)
            {
                if (method == null)
                    return;
                try
                {
                    harmony.Patch(method, prefix: hook);
                }
                catch (System.Exception ex)
                {
                    failed++;
                    firstFailure ??= $"{method.DeclaringType?.Name}.{method.Name}: {ex.Message}";
                }
            }

            foreach (var method in typeof(InputManager).GetMethods(
                BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (IsInputPoll(method))
                    TryPatch(method, prefix);
            }

            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKeyDown), [typeof(KeyCode)]), prefixTab);
            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKey), [typeof(KeyCode)]), prefixTab);
            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKeyUp), [typeof(KeyCode)]), prefixTab);
            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKeyDown), [typeof(string)]), prefixTabName);
            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKey), [typeof(string)]), prefixTabName);
            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKeyUp), [typeof(string)]), prefixTabName);

            if (failed > 0)
                SearchEverythingMod.Warn($"Couldn't patch {failed} input method(s) (e.g. {firstFailure}); keys may reach the game or other mods while typing.");
        }

        private static bool IsInputPoll(MethodInfo method)
        {
            if (method == null || method.IsSpecialName || method.ReturnType != typeof(bool))
                return false;

            string name = method.Name;
            if (name.IndexOf("Mouse", System.StringComparison.Ordinal) >= 0)
                return false;
            if (name == "GetKeycodeCanBeBound" || name == "GetApplicationHasFocus" || name == "GetGamepadEnabled")
                return false;

            return name is "GetKeyDown" or "GetKey" or "GetKeyUp"
                or "GetInputActionPressed" or "GetInputActionReleased" or "GetInputActionHeld"
                || name.EndsWith("Pressed") || name.EndsWith("Released") || name.EndsWith("Held")
                || name.EndsWith("HeldDown") || name.EndsWith("Down") || name.EndsWith("Up");
        }
    }
}
