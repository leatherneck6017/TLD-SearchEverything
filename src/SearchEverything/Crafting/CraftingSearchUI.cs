using Il2Cpp;
using UnityEngine;

namespace SearchEverything.Crafting
{
    // Search box for Panel_Crafting. Look comes from the shared SearchBox; placement matches CraftingSearch
    // (just above the BLUEPRINTS header, left-aligned with an 8 UI-unit nudge to the right).
    internal static class CraftingSearchUI
    {
        private const string Placeholder = "Search blueprints (with or without a prefix)";
        private const float RightNudgeX = 8f;
        private const float VerticalGap = 12f;

        private static Panel_Crafting s_panel;
        private static UILabel s_header;
        private static bool s_loggedPlace;
        private static readonly PanelSearch s_search = new(
            "SearchEverything_CraftingSearch",
            Placeholder,
            "crafting",
            () =>
            {
                if (s_panel != null && s_panel.IsEnabled())
                    NameSearch.ApplySearchFromQuery(s_panel);
            });

        internal static string CurrentQuery => s_search.Box != null ? s_search.Query : "";
        internal static bool IsTyping => s_search.IsTyping;
        internal static UIInput SearchInput => s_search.Box != null ? s_search.Box.Input : null;
        internal static SearchBox Box => s_search.Box;

        internal static void Prepare(Panel_Crafting panel)
        {
            s_panel = panel;
            s_search.Prepare(true);
        }

        internal static void Open(Panel_Crafting panel)
        {
            s_panel = panel;
            var parent = panel.transform.childCount > 0 ? panel.transform.GetChild(0) : panel.transform;
            s_search.Open(parent, panel, null, () => Place(panel));
            s_search.MaybeAutoFocus(Settings.AutoFocusCrafting);
            SearchCache.BeginWarm(panel);
        }

        // true only if the box was built this call
        internal static bool Prebuild()
        {
            if (CraftingConflict.Present)
                return false;
            if (!InterfaceManager.TryGetPanel<Panel_Crafting>(out var panel) || panel == null)
                return false;
            s_panel = panel;
            var parent = panel.transform.childCount > 0 ? panel.transform.GetChild(0) : panel.transform;
            return s_search.Prebuild(parent, panel, null);
        }

        internal static void Close()
        {
            NameSearch.RestoreDetailRoots();
            s_search.Close();
        }

        internal static bool HoldOpen() => s_search.HoldOpen();

        internal static void Clear()
        {
            if (s_search.Box != null)
                s_search.Box.SetText("");
        }

        internal static void SyncPlaceholder() => s_search.Box?.SyncPlaceholderFontSize();

        internal static void Tick(Panel_Crafting panel)
        {
            if (panel == null || !panel.IsEnabled())
                return;
            s_search.Tick(true);
        }

        // same formula as CraftingSearch: sit just above the BLUEPRINTS header
        private static void Place(Panel_Crafting panel)
        {
            var box = s_search.Box;
            if (box == null || box.Root == null)
                return;

            var parent = box.Root.transform.parent;
            if (s_header == null || s_header.transform == null || !s_header.transform.IsChildOf(panel.transform))
                s_header = FindBlueprintsHeader(panel);

            float x = 0f;
            float y = -200f;
            if (s_header != null && parent != null)
            {
                Vector3 localHeaderPos = parent.InverseTransformPoint(s_header.transform.position);
                float yOffset = (s_header.height * 0.5f) + (SearchBox.Height * 0.5f) + VerticalGap;
                x = localHeaderPos.x + (SearchBox.Width * 0.5f) - (s_header.width * 0.5f) + RightNudgeX;
                y = localHeaderPos.y + yOffset;
            }

            x += SearchEverythingMod.CraftingOffsetX;
            y += SearchEverythingMod.CraftingOffsetY;
            box.Root.transform.localPosition = new Vector3(x, y, -20f);
            box.Root.transform.localScale = Vector3.one;

            if (!s_loggedPlace)
            {
                s_loggedPlace = true;
                SearchEverythingMod.Debug($"crafting search box placed above BLUEPRINTS header: pos=({x:0.#},{y:0.#}) size={SearchBox.Width}x{SearchBox.Height} header={(s_header != null ? s_header.gameObject.name : "none")}");
            }
        }

        private static UILabel FindBlueprintsHeader(Panel_Crafting panel)
        {
            foreach (var label in panel.GetComponentsInChildren<UILabel>(true))
            {
                if (label == null)
                    continue;
                string text = label.text ?? "";
                string name = label.gameObject != null ? label.gameObject.name : "";
                if (text.Contains("blueprint", System.StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("blueprint", System.StringComparison.OrdinalIgnoreCase))
                {
                    return label;
                }
            }
            return null;
        }
    }
}
