using System.Collections.Generic;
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
        // 2 per frame: at ~16 ms each that's a short ~32 ms bump, spread over ~27 frames after the delay
        private const int BatchSize = 2;
        private const float StartDelay = 3f;

        private static bool s_bypass;
        private static int s_blockFrame = -1;
        private static int s_tabFrame = -1;

        private static HarmonyLib.Harmony s_harmony;
        private static List<(MethodInfo method, HarmonyMethod hook)> s_queue;
        private static int s_next;
        private static float s_inGameSince = -1f;
        private static int s_failed;
        private static string s_firstFailure;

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

        internal static bool Held(KeyCode key)
        {
            s_bypass = true;
            try { return Input.GetKey(key); }
            finally { s_bypass = false; }
        }

        internal static bool ShiftBackspaceDown() =>
            (Held(KeyCode.LeftShift) || Held(KeyCode.RightShift)) && Down(KeyCode.Backspace);

        // Mouse3/Mouse4 are the side buttons (back/forward). QoL's Alternative Back defaults to
        // Mouse3 and reads it through InputManager.GetKeyDown, which we block while the box is
        // focused, so we catch those buttons here the same way as Escape.
        internal static bool LeaveBoxDown() =>
            Down(KeyCode.Escape) || Down(KeyCode.Return) || Down(KeyCode.KeypadEnter)
            || Down(KeyCode.Mouse3) || Down(KeyCode.Mouse4);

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

        // action methods the open panels and overlay hotkeys actually poll. combat, debug, fly-mode
        // and store methods are left to InputLock (Rewired maps off while typing).
        private static readonly (string name, System.Type[] args)[] InputManagerMethods =
        [
            ("GetKeyDown", [typeof(MonoBehaviour), typeof(KeyCode)]),
            ("AnyButtonsOrKeysPressed", System.Type.EmptyTypes),
            ("GetEscapePressed", [typeof(MonoBehaviour)]),
            ("GetTabLeftPressed", [typeof(MonoBehaviour)]),
            ("GetTabRightPressed", [typeof(MonoBehaviour)]),
            ("GetUpPressed", [typeof(MonoBehaviour)]),
            ("GetDownPressed", [typeof(MonoBehaviour)]),
            ("GetLeftPressed", [typeof(MonoBehaviour)]),
            ("GetRightPressed", [typeof(MonoBehaviour)]),
            ("GetScrollUpPressed", [typeof(MonoBehaviour)]),
            ("GetScrollDownPressed", [typeof(MonoBehaviour)]),
            ("GetScrollUpHeld", [typeof(MonoBehaviour)]),
            ("GetScrollDownHeld", [typeof(MonoBehaviour)]),
            ("GetContinuePressed", [typeof(MonoBehaviour)]),
            ("GetDeletePressed", [typeof(MonoBehaviour)]),
            ("GetOptionsConfirmPressed", [typeof(MonoBehaviour)]),
            ("GetPauseMenuTogglePressed", [typeof(MonoBehaviour)]),
            ("GetMenuToolSelectPressed", [typeof(MonoBehaviour)]),
            ("GetRenamePressed", [typeof(MonoBehaviour)]),
            ("GetInventoryFilterLeftPressed", [typeof(MonoBehaviour)]),
            ("GetInventoryFilterRightPressed", [typeof(MonoBehaviour)]),
            ("GetInventorySortPressed", [typeof(MonoBehaviour)]),
            ("GetInventoryEquipPressed", [typeof(MonoBehaviour)]),
            ("GetInventoryExaminePressed", [typeof(MonoBehaviour)]),
            ("GetInventoryDropPressed", [typeof(MonoBehaviour)]),
            ("GetInventoryDropReleased", [typeof(MonoBehaviour)]),
            ("GetInventoryDropHeldDown", [typeof(MonoBehaviour)]),
            ("GetInventoryAddToSatchelPressed", [typeof(MonoBehaviour)]),
            ("GetContainerSelectLeftTablePressed", [typeof(MonoBehaviour)]),
            ("GetContainerSelectRightTablePressed", [typeof(MonoBehaviour)]),
            ("GetOpenInventoryPressed", [typeof(MonoBehaviour)]),
            ("GetOpenMapPressed", [typeof(MonoBehaviour)]),
            ("GetOpenJournalPressed", [typeof(MonoBehaviour)]),
            ("GetOpenClothingPressed", [typeof(MonoBehaviour)]),
            ("GetOpenFirstAidPressed", [typeof(MonoBehaviour)]),
            ("GetOpenActionsPanelPressed", [typeof(MonoBehaviour)]),
            ("GetOpenActionsPanelHeldDown", [typeof(MonoBehaviour)]),
            ("GetCookingPressed", [typeof(MonoBehaviour)]),
            ("GetCraftingPressed", [typeof(MonoBehaviour)]),
            ("GetQuickSelect1Pressed", [typeof(MonoBehaviour)]),
            ("GetQuickSelect2Pressed", [typeof(MonoBehaviour)]),
            ("GetQuickSelect3Pressed", [typeof(MonoBehaviour)]),
            ("GetQuickSelect4Pressed", [typeof(MonoBehaviour)]),
            ("GetQuickSavePressed", [typeof(MonoBehaviour)]),
            ("GetQuickLoadPressed", [typeof(MonoBehaviour)]),
            ("GetRadialButtonHeldDown", [typeof(MonoBehaviour)]),
            ("GetCompassPressed", [typeof(MonoBehaviour)]),
        ];

        private const BindingFlags PublicStatic = BindingFlags.Public | BindingFlags.Static;

        internal static void Arm(HarmonyLib.Harmony harmony) => s_harmony = harmony;

        // once the player is in a save, wait a few seconds, then patch a couple of methods each frame
        internal static void Tick()
        {
            if (s_harmony == null || Done)
                return;
            if (!InGame())
                return;
            if (s_inGameSince < 0f)
                s_inGameSince = Time.unscaledTime;
            if (Time.unscaledTime - s_inGameSince < StartDelay)
                return;
            EnsureQueue();
            ApplyBatch(BatchSize);
        }

        // finish any leftover patches now so keys can't leak while the box is focused
        internal static void EnsureApplied()
        {
            if (s_harmony == null || Done)
                return;
            EnsureQueue();
            ApplyBatch(s_queue.Count - s_next);
        }

        private static bool Done => s_queue != null && s_next >= s_queue.Count;

        private static bool InGame()
        {
            return GameManager.HasPlayerObject() && !GameManager.IsMainMenuActive() && !SceneManager.IsLoading();
        }

        private static void EnsureQueue()
        {
            if (s_queue != null)
                return;

            var prefix = new HarmonyMethod(AccessTools.Method(typeof(KeyBlock), nameof(Prefix)));
            var prefixTab = new HarmonyMethod(AccessTools.Method(typeof(KeyBlock), nameof(PrefixTab)));
            var prefixTabName = new HarmonyMethod(AccessTools.Method(typeof(KeyBlock), nameof(PrefixTabName)));
            s_queue = new List<(MethodInfo, HarmonyMethod)>(InputManagerMethods.Length + 6);

            foreach (var (name, args) in InputManagerMethods)
                s_queue.Add((typeof(InputManager).GetMethod(name, PublicStatic, null, args, null), prefix));

            s_queue.Add((AccessTools.Method(typeof(Input), nameof(Input.GetKeyDown), [typeof(KeyCode)]), prefixTab));
            s_queue.Add((AccessTools.Method(typeof(Input), nameof(Input.GetKey), [typeof(KeyCode)]), prefixTab));
            s_queue.Add((AccessTools.Method(typeof(Input), nameof(Input.GetKeyUp), [typeof(KeyCode)]), prefixTab));
            s_queue.Add((AccessTools.Method(typeof(Input), nameof(Input.GetKeyDown), [typeof(string)]), prefixTabName));
            s_queue.Add((AccessTools.Method(typeof(Input), nameof(Input.GetKey), [typeof(string)]), prefixTabName));
            s_queue.Add((AccessTools.Method(typeof(Input), nameof(Input.GetKeyUp), [typeof(string)]), prefixTabName));
        }

        private static void ApplyBatch(int count)
        {
            int end = s_next + count;
            if (end > s_queue.Count)
                end = s_queue.Count;
            for (; s_next < end; s_next++)
            {
                var (method, hook) = s_queue[s_next];
                if (method == null)
                    continue;
                try
                {
                    s_harmony.Patch(method, prefix: hook);
                }
                catch (System.Exception ex)
                {
                    s_failed++;
                    s_firstFailure ??= $"{method.DeclaringType?.Name}.{method.Name}: {ex.Message}";
                }
            }
            if (s_next >= s_queue.Count && s_failed > 0)
                SearchEverythingMod.Warn($"Couldn't patch {s_failed} input method(s) (e.g. {s_firstFailure}); keys may reach the game or other mods while typing.");
        }
    }
}
