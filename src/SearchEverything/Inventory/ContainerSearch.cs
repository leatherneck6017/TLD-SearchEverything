using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;

namespace SearchEverything.Inventory
{
    // One search box on the container transfer screen. The two lists already share category
    // tabs, so the same query filters both the backpack side and the container side.
    internal static class ContainerSearch
    {
        private const string Placeholder = "Search items";

        private static Panel_Container s_panel;
        private static bool s_loggedPlace;
        private static readonly PanelSearch s_search = new(
            "SearchEverything_ContainerSearch",
            Placeholder,
            "container",
            Refresh);

        internal static bool IsTyping => s_search.IsTyping;

        internal static void Prepare(Panel_Container panel)
        {
            s_panel = panel;
            s_search.Prepare(true);
        }

        internal static void Open(Panel_Container panel)
        {
            s_panel = panel;
            var parent = ParentOf(panel);
            s_search.Open(parent, panel, BackgroundHint(panel), () => Place(panel));
            s_search.MaybeAutoFocus(Settings.AutoFocusContainer);
        }

        // true only if the box was built this call
        internal static bool Prebuild()
        {
            if (!InterfaceManager.TryGetPanel<Panel_Container>(out var panel) || panel == null)
                return false;
            s_panel = panel;
            return s_search.Prebuild(ParentOf(panel), panel, BackgroundHint(panel));
        }

        internal static void Close() => s_search.Close();

        internal static bool HoldOpen() => s_search.HoldOpen();

        internal static void OnPanelDestroyed()
        {
            s_search.OnDestroyed();
            s_panel = null;
        }

        internal static void Tick(Panel_Container panel) => s_search.Tick(true);

        internal static void ApplyInventory(Panel_Container panel)
        {
            Apply(panel, panel.m_FilteredInventoryList, "inventory");
        }

        internal static void ApplyContainer(Panel_Container panel)
        {
            Apply(panel, panel.m_FilteredContainerList, "container");
        }

        private static void Apply(Panel_Container panel, Il2CppSystem.Collections.Generic.List<InventoryGridDataItem> list, string side)
        {
            if (panel != s_panel || !s_search.HasQuery)
                return;

            int before = list != null ? list.Count : 0;
            ItemNames.FilterList(list, s_search.Query);
            int after = list != null ? list.Count : 0;
            SearchEverythingMod.Debug($"container {side} search '{s_search.Query}' left {after} of {before} item(s) in filter '{panel.m_InventoryFilterName}'");
        }

        private static void Refresh()
        {
            var panel = s_panel;
            if (panel == null || !panel.IsEnabled())
                return;

            panel.m_InventoryFirstItemDisplayedIndex = 0;
            panel.m_ContainerFirstItemDisplayedIndex = 0;
            panel.UpdateFilteredInventoryList();
            panel.UpdateFilteredContainerList();
            panel.RefreshTables();
        }

        private static Transform ParentOf(Panel_Container panel)
        {
            if (panel.m_CategoryLabel != null)
                return panel.m_CategoryLabel.transform.parent;
            if (panel.m_NameplateLabel != null)
                return panel.m_NameplateLabel.transform.parent;
            var ui = panel.m_ContainerUIComponent;
            if (ui != null)
                return ui.transform;
            return panel.transform.childCount > 0 ? panel.transform.GetChild(0) : panel.transform;
        }

        private static UISprite BackgroundHint(Panel_Container panel)
        {
            var ui = panel.m_ContainerUIComponent;
            if (ui == null)
                return null;
            return FirstBg(ui.m_InventoryTableItems) ?? FirstBg(ui.m_ContainerTableItems);
        }

        private static UISprite FirstBg(InventoryGridItem[] items)
        {
            if (items == null)
                return null;
            foreach (var item in items)
            {
                if (item == null)
                    continue;
                foreach (var sprite in item.GetComponentsInChildren<UISprite>(true))
                {
                    if (sprite != null && sprite.atlas != null && sprite.gameObject.name.Equals("BG", System.StringComparison.OrdinalIgnoreCase))
                        return sprite;
                }
            }
            return null;
        }

        private static void Place(Panel_Container panel)
        {
            var box = s_search.Box;
            if (box == null || box.Root == null)
                return;

            var root = box.Root;
            var space = root.transform.parent;
            var ui = panel.m_ContainerUIComponent;
            var guide = ui != null && ui.m_ContainerTitle != null ? ui.m_ContainerTitle.transform
                : panel.m_Label_ContainerCapacity != null ? panel.m_Label_ContainerCapacity.transform
                : panel.m_CategoryLabel != null ? panel.m_CategoryLabel.transform
                : space;
            float k = UiPlace.ScaleTo(space, guide);
            root.transform.localScale = new Vector3(k, k, 1f);

            // container column: title, weight text/bar, and the item grid on the right
            var columnParts = new List<Rect>();
            var headerParts = new List<Rect>();
            if (ui != null)
            {
                UiPlace.TryAdd(ui.m_ContainerTitle != null ? ui.m_ContainerTitle.transform : null, space, columnParts);
                UiPlace.TryAdd(ui.m_ContainerCapacityBarSprite != null ? ui.m_ContainerCapacityBarSprite.transform : null, space, columnParts);
                UiPlace.TryAdd(ui.m_ContainerCapacityBarOutline != null ? ui.m_ContainerCapacityBarOutline.transform : null, space, columnParts);
                UiPlace.TryAdd(ui.m_ContainerTableObject != null ? ui.m_ContainerTableObject.transform : null, space, columnParts);
                UiPlace.TryAdd(ui.m_ContainerSideWidget != null ? ui.m_ContainerSideWidget.transform : null, space, columnParts);
                UiPlace.TryAdd(ui.m_ContainerGridBackground != null ? ui.m_ContainerGridBackground.transform : null, space, columnParts);
            }
            UiPlace.TryAdd(panel.m_Label_ContainerCapacity != null ? panel.m_Label_ContainerCapacity.transform : null, space, columnParts);

            // the title + weight cluster is what we sit above
            if (ui != null)
            {
                UiPlace.TryAdd(ui.m_ContainerTitle != null ? ui.m_ContainerTitle.transform : null, space, headerParts);
                UiPlace.TryAdd(ui.m_ContainerCapacityBarSprite != null ? ui.m_ContainerCapacityBarSprite.transform : null, space, headerParts);
                UiPlace.TryAdd(ui.m_ContainerCapacityBarOutline != null ? ui.m_ContainerCapacityBarOutline.transform : null, space, headerParts);
            }
            UiPlace.TryAdd(panel.m_Label_ContainerCapacity != null ? panel.m_Label_ContainerCapacity.transform : null, space, headerParts);

            var obstacles = new List<Rect>();
            obstacles.AddRange(columnParts);
            UiPlace.TryAdd(panel.m_NameplateLabel != null ? panel.m_NameplateLabel.transform : null, space, obstacles);
            UiPlace.TryAdd(panel.m_CategoryLabel != null ? panel.m_CategoryLabel.transform : null, space, obstacles);
            UiPlace.TryAdd(panel.m_Label_CarryCapacity != null ? panel.m_Label_CarryCapacity.transform : null, space, obstacles);
            UiPlace.TryAdd(panel.m_CapacityBarSprite != null ? panel.m_CapacityBarSprite.transform : null, space, obstacles);
            UiPlace.TryAdd(panel.m_SortLabel != null ? panel.m_SortLabel.transform : null, space, obstacles);
            UiPlace.TryAdd(panel.m_SortButtonsObject != null ? panel.m_SortButtonsObject.transform : null, space, obstacles);
            if (panel.m_DefaultFilterButton != null)
                UiPlace.TryAdd(panel.m_DefaultFilterButton.transform, space, obstacles);
            if (panel.m_FilterButtons != null)
            {
                foreach (var button in panel.m_FilterButtons)
                {
                    if (button != null)
                        UiPlace.TryAdd(button.transform, space, obstacles);
                }
            }
            bool haveInv = false, haveCon = false;
            var inv = new Rect();
            var con = new Rect();
            if (ui != null)
            {
                haveInv = UiPlace.TryGetRect(ui.m_InventoryTableObject != null ? ui.m_InventoryTableObject.transform : null, space, out inv);
                haveCon = UiPlace.TryGetRect(ui.m_ContainerTableObject != null ? ui.m_ContainerTableObject.transform : null, space, out con);
                if (haveInv)
                    obstacles.Add(inv);
                if (haveCon)
                    obstacles.Add(con);
                UiPlace.TryAdd(ui.m_ButtonMoveItem != null ? ui.m_ButtonMoveItem.transform : null, space, obstacles);
            }

            if (!UiPlace.UnionAll(columnParts, out var column))
            {
                if (haveCon)
                    column = con;
                else
                {
                    SearchEverythingMod.Warn("container search box: could not measure the container column, leaving the box where it is");
                    return;
                }
            }
            if (!UiPlace.UnionAll(headerParts, out var header))
                header = column;

            float w = SearchBox.Width * k;
            float h = SearchBox.Height * k;
            float margin = UiPlace.Margin * k;
            // empty area above the container title and weight bar, right-aligned to that
            // column with a 10-unit margin from its right edge (and from the screen top when it fits)
            float xMin = column.xMax - margin - w;
            float yMin = header.yMax + margin;
            if (UiPlace.TryGetViewport(space, out var view))
            {
                if (xMin + w > view.xMax - margin)
                    xMin = view.xMax - margin - w;
                float available = view.yMax - header.yMax - h;
                if (available >= margin + margin)
                    yMin = view.yMax - margin - h;
                else if (available > 0f)
                    yMin = header.yMax + available * 0.5f;
            }

            var chosen = new Rect(xMin, yMin, w, h);
            float x = chosen.center.x + SearchEverythingMod.ContainerOffsetX * k;
            float y = chosen.center.y + SearchEverythingMod.ContainerOffsetY * k;
            root.transform.localPosition = new Vector3(x, y, -20f);

            if (!s_loggedPlace)
            {
                s_loggedPlace = true;
                SearchEverythingMod.Debug($"container search box placed above container title/weight, right-aligned to the container column: pos=({x:0.#},{y:0.#}) size={SearchBox.Width}x{SearchBox.Height} k={k:0.###} " +
                    $"column={UiPlace.Describe(column)} header={UiPlace.Describe(header)} inv={(haveInv ? UiPlace.Describe(inv) : "none")} con={(haveCon ? UiPlace.Describe(con) : "none")}");
            }
        }
    }
}
