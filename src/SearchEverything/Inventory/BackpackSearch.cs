using System.Collections.Generic;
using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace SearchEverything.Inventory
{
    // Search box for the backpack (Panel_Inventory). A plain substring matches the item's
    // displayed name, with the Unity asset name as a fallback. Category filters still apply.
    internal static class BackpackSearch
    {
        private const string Placeholder = "Search items";

        private static Panel_Inventory s_panel;
        private static int s_placeFrames;
        private static bool s_loggedPlace;
        // Enable(false) wipes the box; keep the query when a sub-panel comes back with resetFilter false
        private static string s_keptQuery;
        private static readonly PanelSearch s_search = new(
            "SearchEverything_BackpackSearch",
            Placeholder,
            "backpack",
            Refresh);

        internal static bool IsTyping => s_search.IsTyping;

        internal static void Prepare(Panel_Inventory panel, bool keepQuery = false)
        {
            s_panel = panel;
            s_search.Prepare(true, keepQuery ? s_keptQuery : null);
            if (!keepQuery)
                s_keptQuery = null;
        }

        internal static void Open(Panel_Inventory panel, bool keepQuery = false)
        {
            s_panel = panel;
            var parent = ParentOf(panel);
            s_search.Open(parent, panel, BackgroundHint(panel), () => Place(panel, log: false), keepQuery ? s_keptQuery : null);
            // returning from ACTIONS isn't a fresh open
            if (!keepQuery)
                s_search.MaybeAutoFocus(Settings.AutoFocusBackpack);
            // Enable can run before NGUI has finished laying out the title and weight bar
            s_placeFrames = 2;
        }

        // true only if the box was built this call
        internal static bool Prebuild()
        {
            if (!InterfaceManager.TryGetPanel<Panel_Inventory>(out var panel) || panel == null)
                return false;
            s_panel = panel;
            return s_search.Prebuild(ParentOf(panel), panel, BackgroundHint(panel));
        }

        internal static void Close()
        {
            // stash before Close clears, for Enable(true, resetFilter: false) after ACTIONS
            string query = s_search.Query;
            if (s_search.Close())
                s_keptQuery = query;
        }

        internal static bool HoldOpen() => s_search.HoldOpen();

        internal static void OnPanelDestroyed()
        {
            s_search.OnDestroyed();
            s_panel = null;
            s_keptQuery = null;
        }

        internal static void Tick(Panel_Inventory panel)
        {
            // examining an item hides the backpack; drop focus so keys reach the examine panel
            if (panel.IsPausedAndHidden())
            {
                if (s_search.IsTyping)
                    s_search.Box?.Unfocus();
                InputLock.Set(false);
                return;
            }

            if (s_placeFrames > 0)
            {
                s_placeFrames--;
                Place(panel, log: !s_loggedPlace && s_placeFrames == 0);
            }

            s_search.Tick(true);
        }

        // runs after the game has already applied the selected category, so search ANDs with it
        // and empty-category tab colours stay based on the real contents
        internal static void Apply(Panel_Inventory panel)
        {
            if (panel != s_panel || !s_search.HasQuery)
                return;

            var list = panel.m_FilteredInventoryList;
            int before = list != null ? list.Count : 0;
            ItemNames.FilterList(list, s_search.Query);
            int after = list != null ? list.Count : 0;
            SearchEverythingMod.Debug($"backpack search '{s_search.Query}' left {after} of {before} item(s) in filter '{panel.m_FilterName}'");
        }

        private static void Refresh()
        {
            var panel = s_panel;
            if (panel == null || !panel.IsEnabled() || panel.IsPausedAndHidden())
                return;

            panel.m_FirstItemDisplayedIndex = 0;
            panel.UpdateFilteredInventoryList();
            panel.RefreshTable();
        }

        private static Transform ParentOf(Panel_Inventory panel)
        {
            if (panel.m_TitleLabel != null)
                return panel.m_TitleLabel.transform.parent;
            if (panel.m_CategoryLabel != null)
                return panel.m_CategoryLabel.transform.parent;
            return panel.transform.childCount > 0 ? panel.transform.GetChild(0) : panel.transform;
        }

        private static UISprite BackgroundHint(Panel_Inventory panel)
        {
            var items = panel.m_TableItems;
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

        private static void Place(Panel_Inventory panel, bool log)
        {
            var box = s_search.Box;
            if (box == null || box.Root == null)
                return;

            var root = box.Root;
            var space = root.transform.parent;
            var guide = panel.m_TitleLabel != null ? panel.m_TitleLabel.transform
                : panel.m_CategoryLabel != null ? panel.m_CategoryLabel.transform
                : space;
            float k = UiPlace.ScaleTo(space, guide);
            root.transform.localScale = new Vector3(k, k, 1f);

            var title = new Rect();
            bool haveTitle = panel.m_TitleLabel != null && UiPlace.TryGetLabelText(panel.m_TitleLabel, space, out title);
            if (!haveTitle)
                haveTitle = UiPlace.TryGetRect(panel.m_TitleLabel != null ? panel.m_TitleLabel.transform : null, space, out title);
            if (!haveTitle)
            {
                if (log)
                {
                    s_loggedPlace = true;
                    SearchEverythingMod.Warn("backpack search box: could not measure the BACKPACK title, leaving the box where it is");
                }
                return;
            }

            var weightParts = new List<Rect>();
            UiPlace.TryAdd(panel.m_Label_CarryCapacity != null ? panel.m_Label_CarryCapacity.transform : null, space, weightParts);
            UiPlace.TryAdd(panel.m_CapacityBarSprite != null ? panel.m_CapacityBarSprite.transform : null, space, weightParts);
            UiPlace.TryAdd(panel.m_CapacityBarOutline != null ? panel.m_CapacityBarOutline.transform : null, space, weightParts);
            bool haveWeight = UiPlace.UnionAll(weightParts, out var weight);

            bool haveGrid = UiPlace.TryGetRect(panel.TableObject != null ? panel.TableObject.transform : null, space, out var grid);
            bool haveView = UiPlace.TryGetViewport(space, out var view);
            bool haveNav = TryGetMiniNav(panel, space, out var nav, out string navSource);

            var obstacles = new List<Rect>();
            obstacles.Add(title);
            if (haveWeight)
                obstacles.Add(weight);
            if (haveNav)
                obstacles.Add(nav);
            if (haveGrid)
                obstacles.Add(grid);
            UiPlace.TryAdd(panel.m_CategoryLabel != null ? panel.m_CategoryLabel.transform : null, space, obstacles);
            if (panel.m_FilterAllButton != null)
                UiPlace.TryAdd(panel.m_FilterAllButton.transform, space, obstacles);
            if (panel.m_FilterButtons != null)
            {
                foreach (var button in panel.m_FilterButtons)
                {
                    if (button != null)
                        UiPlace.TryAdd(button.transform, space, obstacles);
                }
            }
            UiPlace.TryAdd(panel.m_SortLabel != null ? panel.m_SortLabel.transform : null, space, obstacles);
            UiPlace.TryAdd(panel.m_SortButtonsObject != null ? panel.m_SortButtonsObject.transform : null, space, obstacles);

            float margin = UiPlace.Margin * k;
            float afterTitle = 12f * k;
            float h = SearchBox.Height * k;
            // sit to the right of the word BACKPACK, vertically centered on that word
            float left = title.xMax + afterTitle;
            float yMin = title.center.y - h * 0.5f;
            if (haveWeight && OverlapsY(new Rect(left, yMin, 4096f * k, h), weight))
                left = Mathf.Max(left, weight.xMax + margin);

            float rightLimit = haveView ? view.xMax - margin : left + SearchBox.Width * k;
            if (haveNav && nav.xMin > left && OverlapsY(new Rect(left, yMin, nav.xMin - left, h), nav))
                rightLimit = Mathf.Min(rightLimit, nav.xMin - margin);
            foreach (var obstacle in obstacles)
            {
                if (obstacle.xMin <= left)
                    continue;
                if (OverlapsY(new Rect(left, yMin, obstacle.xMin - left, h), obstacle))
                    rightLimit = Mathf.Min(rightLimit, obstacle.xMin - margin);
            }

            float maxW = rightLimit - left;
            float w = SearchBox.Width * k;
            bool shrunk = false;
            if (maxW + 0.5f < w)
            {
                if (maxW >= 180f * k)
                {
                    w = maxW;
                    shrunk = true;
                }
                else
                {
                    w = Mathf.Max(180f * k, maxW);
                    shrunk = true;
                    if (log)
                        SearchEverythingMod.Warn($"backpack search box: only {maxW:0.#} UI units free to the right of BACKPACK before the mini-nav or other widgets; shrinking as a last resort");
                }
            }

            int localWidth = Mathf.RoundToInt(w / k);
            box.SetOuterWidth(shrunk ? localWidth : SearchBox.Width);
            w = localWidth * k;
            var chosen = new Rect(left, yMin, w, h);

            float x = chosen.center.x + SearchEverythingMod.InventoryOffsetX * k;
            float y = chosen.center.y + SearchEverythingMod.InventoryOffsetY * k;
            root.transform.localPosition = new Vector3(x, y, -20f);

            string measured = "unmeasured";
            if (UiPlace.TryGetRect(root.transform, space, out var boxRect))
                measured = UiPlace.Describe(boxRect);

            if (log)
            {
                s_loggedPlace = true;
                string shrinkNote = shrunk ? $" shrunk to {localWidth} (usual {SearchBox.Width})" : "";
                SearchEverythingMod.Debug($"backpack search box placed right of BACKPACK{shrinkNote}: pos=({x:0.#},{y:0.#}) computed={UiPlace.Describe(chosen)} measured={measured} " +
                    $"title={UiPlace.Describe(title)} weight={(haveWeight ? UiPlace.Describe(weight) : "none")} " +
                    $"minnav={(haveNav ? UiPlace.Describe(nav) + " via " + navSource : "none")} " +
                    $"grid={(haveGrid ? UiPlace.Describe(grid) : "none")} view={(haveView ? UiPlace.Describe(view) : "none")}");
            }
        }

        private static bool TryGetMiniNav(Panel_Inventory panel, Transform space, out Rect nav, out string source)
        {
            nav = new Rect();
            source = "none";
            var parts = new List<Rect>();

            void Add(Transform t)
            {
                if (t != null)
                    UiPlace.TryAdd(t, space, parts);
            }

            if (panel.m_MiniTopNav != null)
            {
                var mini = panel.m_MiniTopNav;
                AddNavChildren(mini.transform, space, parts);
                Add(mini.m_HighlightSprite != null ? mini.m_HighlightSprite.transform : null);
                Add(mini.m_SpriteLT != null ? mini.m_SpriteLT.transform : null);
                Add(mini.m_SpriteRT != null ? mini.m_SpriteRT.transform : null);
                Add(mini.m_Controller != null ? mini.m_Controller.transform : null);
                if (parts.Count == 0)
                    Add(mini.transform);
                if (parts.Count > 0)
                    source = "Panel_Inventory.m_MiniTopNav";
            }

            if (parts.Count == 0 && panel.transform != null)
            {
                foreach (var mb in panel.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || !mb.gameObject.activeInHierarchy)
                        continue;
                    string typeName;
                    try { typeName = mb.GetIl2CppType().Name; }
                    catch { typeName = mb.GetType().Name; }
                    if (typeName == "MiniTopNav" || typeName == "MiniTopNavButton")
                        Add(mb.transform);
                }
                if (parts.Count > 0)
                    source = "MiniTopNav widgets under Panel_Inventory";
            }

            if (!UiPlace.UnionAll(parts, out nav))
                return false;

            // the backpack root is sometimes named TopNav; don't treat a full-screen widget as the icon row
            if (UiPlace.TryGetViewport(space, out var view) && nav.width > view.width * 0.8f)
            {
                nav = new Rect();
                source = "none";
                return false;
            }
            return true;
        }

        private static void AddNavChildren(Transform root, Transform space, List<Rect> dest)
        {
            if (root == null)
                return;
            for (int i = 0; i < root.childCount; i++)
            {
                var child = root.GetChild(i);
                if (child == null || !child.gameObject.activeInHierarchy)
                    continue;
                string name = child.name ?? "";
                bool namedIcon = name.IndexOf("Nav", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Icon", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Button", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (namedIcon || child.GetComponent<UIButton>() != null || child.GetComponent<UISprite>() != null)
                    UiPlace.TryAdd(child, space, dest);
                if (child.childCount > 0)
                    AddNavChildren(child, space, dest);
            }
        }

        private static bool OverlapsY(Rect a, Rect b) => a.yMin < b.yMax && a.yMax > b.yMin;
    }
}
