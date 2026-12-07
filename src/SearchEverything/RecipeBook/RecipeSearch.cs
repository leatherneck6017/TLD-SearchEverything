using System.Collections.Generic;
using Il2Cpp;
using Il2CppTLD.Gear;
using Il2CppTLD.IntBackedUnit;
using Il2CppTLD.Cooking;
using MelonLoader;
using UnityEngine;

namespace SearchEverything.RecipeBook
{
    // Search box for the journal recipe book. Typing narrows whichever tab is showing (ALL or a vanilla one)
    // by recipe name. The filter hooks PassesFilter while the game builds its list, so recycled rows need no
    // extra handling. The box itself comes from the shared SearchBox, and only placement lives here.
    internal static class RecipeSearch
    {
        private const string Placeholder = "Search recipes";
        private const int Gap = 8;

        private static Panel_Cooking s_panel;
        private static SearchBox s_box;
        private static string s_query = "";
        private static SearchQuery s_parsed;
        private static readonly List<string> s_ingredientBuffer = new();
        private static bool s_filtering;
        private static bool s_refreshQueued;
        private static bool s_wasTyping;
        private static bool s_closeHeld;
        private static bool s_loggedPlace;

        internal static bool IsTyping => s_box != null && s_box.IsTyping;

        // runs before Panel_Cooking.Enable(true), so the first list the game builds already sees an empty search
        internal static void Prepare(Panel_Cooking panel)
        {
            if (s_box != null)
            {
                s_box.Unfocus();
                s_box.SetText("");
                s_box.Root.SetActive(panel.m_ShowingAsRecipeBook);
            }
            s_query = "";
            s_filtering = false;
        }

        // runs after Enable(true) and after the ALL tab is placed
        internal static void Open(Panel_Cooking panel)
        {
            if (!panel.m_ShowingAsRecipeBook)
                return;

            s_panel = panel;
            var parent = panel.m_RecipesHeader.transform.parent;
            if (s_box == null || s_box.Root == null || s_box.Root.transform.parent != parent)
            {
                s_box?.Destroy();
                s_box = SearchBox.Create(parent, "SearchEverything_RecipeSearch", Placeholder, panel, BackgroundHint(panel), OnTextChanged, OnClearClicked);
            }
            if (s_box == null)
                return;

            s_box.Root.SetActive(true);
            s_box.SetText("");
            Place(panel);
            if (Settings.AutoFocusRecipeBook)
                s_box.RequestFocusNextFrame();
        }

        // builds the box ahead of the first open and leaves it hidden until Open shows it.
        // true only if it was built this call
        internal static bool Prebuild()
        {
            if (!InterfaceManager.TryGetPanel<Panel_Cooking>(out var panel) || panel == null || panel.m_RecipesHeader == null)
                return false;
            var parent = panel.m_RecipesHeader.transform.parent;
            if (s_box != null && s_box.Root != null && s_box.Root.transform.parent == parent)
                return false;
            s_box?.Destroy();
            s_box = SearchBox.Create(parent, "SearchEverything_RecipeSearch", Placeholder, panel, BackgroundHint(panel), OnTextChanged, OnClearClicked);
            if (s_box == null)
                return false;
            s_box.Root.SetActive(false);
            return true;
        }

        // runs after Enable(false)
        internal static void Close()
        {
            // Harmony still runs the postfix when the prefix skipped Enable(false), and then the panel is still open
            if (s_closeHeld)
            {
                s_closeHeld = false;
                return;
            }
            if (s_box != null)
            {
                s_box.Unfocus();
                s_box.SetText("");
            }
            s_query = "";
            s_filtering = false;
            s_wasTyping = false;
            InputLock.Set(false);
        }

        // closing the panel while the player is typing would eat Escape/Enter, so keep it open until the box is left
        internal static bool HoldOpen(Panel_Cooking panel)
        {
            if (!panel.m_ShowingAsRecipeBook || !IsTyping)
                return false;
            s_closeHeld = true;
            return true;
        }

        internal static void OnPanelDestroyed()
        {
            InputLock.Set(false);
            s_box?.Detach();
            s_box = null;
            s_panel = null;
            s_query = "";
            s_filtering = false;
            s_wasTyping = false;
            s_closeHeld = false;
        }

        // runs every frame while the panel is up: Tab to focus or leave, Rewired lock, Escape/Enter/mouse back to leave the box
        internal static void Tick(Panel_Cooking panel)
        {
            if (s_box == null || !panel.m_ShowingAsRecipeBook)
                return;

            s_box.SyncPlaceholderFontSize();
            s_box.ApplyPendingTabFocus();
            s_box.ToggleFocusOnTab();
            // click-to-focus doesn't go through Focus(), so finish KeyBlock patches here if needed
            if (IsTyping)
                KeyBlock.EnsureApplied();

            bool typing = IsTyping;
            if (typing != s_wasTyping)
            {
                s_wasTyping = typing;
                InputLock.Set(typing);
            }

            if (typing && KeyBlock.ShiftBackspaceDown())
            {
                Clear();
                KeyBlock.HoldThisFrame();
            }
            else if (typing && KeyBlock.LeaveBoxDown())
            {
                s_box.Unfocus();
                KeyBlock.HoldThisFrame();
            }
        }

        // same path as the X button
        private static void Clear()
        {
            s_box.SetText("");
            s_query = "";
            MelonCoroutines.Start(ClearAndRefocus());
        }

        // PassesFilter hooks only look at the text while the game is rebuilding its list
        internal static void BeginRefresh(Panel_Cooking panel)
        {
            s_parsed = SearchQuery.Parse(s_query);
            s_filtering = panel.m_ShowingAsRecipeBook && !s_parsed.IsEmpty;
        }

        internal static void EndRefresh(Panel_Cooking panel)
        {
            if (s_filtering)
                SearchEverythingMod.Debug($"search '{s_query}' ({s_parsed.Mode} '{s_parsed.Term}') left {panel.m_FoodList.Count} recipe(s) on filter {panel.m_SelectedFilterIndex}, m_HasAnyRecipes={panel.m_HasAnyRecipes}");
            s_filtering = false;
        }

        internal static void Filter(CookableItem item, ref bool result)
        {
            if (!s_filtering || !result)
                return;
            try
            {
                result = Matches(item, s_parsed);
            }
            catch (System.Exception ex)
            {
                // never hide a recipe because its name or ingredients could not be read
                SearchEverythingMod.Debug("recipe search lookup failed: " + ex.Message);
            }
        }

        private static bool Matches(CookableItem item, SearchQuery query)
        {
            bool nameHits = query.Hits(DisplayNameOf(item)) || query.Hits(AssetNameOf(item));
            bool ingredientHits = query.Mode != SearchMode.NameOnly && AnyIngredientHits(item, query);
            return query.Matches(nameHits, ingredientHits);
        }

        private static string DisplayNameOf(CookableItem item)
        {
            try { return item.GetDisplayName(); }
            catch (System.Exception ex)
            {
                SearchEverythingMod.Debug("recipe name lookup failed: " + ex.Message);
                return null;
            }
        }

        // CraftingSearch also matches the Unity asset name, so a recipe's object name is included here
        private static string AssetNameOf(CookableItem item)
        {
            if (item.m_Recipe != null)
                return item.m_Recipe.name;
            if (item.m_GearItem != null)
                return item.m_GearItem.name;
            return null;
        }

        private static bool AnyIngredientHits(CookableItem item, SearchQuery query)
        {
            s_ingredientBuffer.Clear();
            try
            {
                CollectIngredients(item, s_ingredientBuffer);
            }
            catch (System.Exception ex)
            {
                SearchEverythingMod.Debug("recipe ingredient lookup failed: " + ex.Message);
                return false;
            }

            for (int i = 0; i < s_ingredientBuffer.Count; i++)
            {
                if (query.Hits(s_ingredientBuffer[i]))
                    return true;
            }
            return false;
        }

        // ingredients are whatever the recipe details show: the dish blueprint's gear, powder and liquid,
        // plus potable water on a plain cookable that lists some
        private static void CollectIngredients(CookableItem item, List<string> dest)
        {
            if (item.m_Recipe != null)
                SearchQuery.AddBlueprintIngredients(item.m_Recipe.DishBlueprint, dest);

            var gear = item.m_GearItem;
            if (gear == null || gear.m_Cookable == null)
                return;
            if (gear.m_Cookable.m_PotableWaterRequired > ItemLiquidVolume.Zero)
                SearchQuery.AddUnique(dest, SearchQuery.TextOf(LiquidType.GetPotableWater()?.LiquidName));
        }

        private static UISprite BackgroundHint(Panel_Cooking panel)
        {
            var items = panel.m_ScrollBehaviour != null ? panel.m_ScrollBehaviour.m_VisibleItems : null;
            if (items != null)
            {
                foreach (var item in items)
                {
                    if (item == null)
                        continue;
                    var row = item.GetComponent<CookableListItem>();
                    if (row != null && row.m_Background != null && row.m_Background.atlas != null)
                        return row.m_Background;
                }
            }

            foreach (var row in panel.GetComponentsInChildren<CookableListItem>(true))
            {
                if (row != null && row.m_Background != null && row.m_Background.atlas != null)
                    return row.m_Background;
            }
            return null;
        }

        // runs on every open, so a resolution change is picked up
        private static void Place(Panel_Cooking panel)
        {
            var header = panel.m_RecipesHeader;
            var root = s_box.Root;
            var space = root.transform.parent;

            // one UI unit is what the header label is drawn in; scale the box to match if the parent differs
            float k = 1f;
            float parentScale = space.lossyScale.x;
            if (parentScale > 0.00001f)
                k = header.transform.lossyScale.x / parentScale;
            if (k <= 0.00001f)
                k = 1f;
            root.transform.localScale = new Vector3(k, k, 1f);

            // the column the box sits above: the list header plus every visible tab, ALL included
            var tabs = new System.Collections.Generic.List<Rect>();
            foreach (var button in panel.m_FilterButtons)
            {
                if (button == null || !button.gameObject.activeInHierarchy)
                    continue;
                if (TryGetRect(RootOf(button).transform, space, out var tabRect))
                    tabs.Add(tabRect);
            }
            bool haveHeader = TryGetRect(header.transform, space, out var headerRect);

            var column = new Rect();
            bool haveColumn = false;
            if (haveHeader)
            {
                column = headerRect;
                haveColumn = true;
            }
            foreach (var tab in tabs)
            {
                column = haveColumn ? Union(column, tab) : tab;
                haveColumn = true;
            }
            if (!haveColumn)
            {
                SearchEverythingMod.Warn("recipe search box: could not measure the recipe book layout, leaving the box at the header");
                return;
            }

            // tabs/header can't overlap the intended "above" slot (it starts at column.yMax + gap).
            // the RECIPE BOOK title lives in that same top strip; its widget is often much wider
            // than the printed text, and a sort parent can be a background or the panel frame.
            var obstacles = new System.Collections.Generic.List<(string name, Rect rect)>();
            for (int i = 0; i < tabs.Count; i++)
                obstacles.Add(("tab", tabs[i]));
            if (haveHeader)
                obstacles.Add(("header", headerRect));
            var title = new Rect();
            bool haveTitle = panel.m_PanelTitleLabel != null && UiPlace.TryGetLabelText(panel.m_PanelTitleLabel, space, out title);
            if (haveTitle)
                obstacles.Add(("RECIPE BOOK title", title));
            float sortMaxH = Mathf.Max(80f * k, (haveHeader ? headerRect.height : SearchBox.Height * k) * 3f);
            AddCompactObstacle("sort label", panel.m_SortLabel != null ? panel.m_SortLabel.transform : null, space, sortMaxH, obstacles);
            AddCompactObstacle("sort buttons", panel.m_SortButtonsObject != null ? panel.m_SortButtonsObject.transform : null, space, sortMaxH, obstacles);
            var obstacleRects = new System.Collections.Generic.List<Rect>(obstacles.Count);
            foreach (var item in obstacles)
                obstacleRects.Add(item.rect);

            // rows are only known once the list has been built
            bool haveRows = false;
            var rows = new Rect();
            var items = panel.m_ScrollBehaviour != null ? panel.m_ScrollBehaviour.m_VisibleItems : null;
            if (items != null)
            {
                foreach (var item in items)
                {
                    if (item == null || !item.gameObject.activeInHierarchy || !TryGetRect(item.transform, space, out var rowRect))
                        continue;
                    rows = haveRows ? Union(rows, rowRect) : rowRect;
                    haveRows = true;
                }
            }

            float w = SearchBox.Width * k;
            float h = SearchBox.Height * k;
            float gap = Gap * k;

            // first choice: just above the tabs and header, left edges lined up
            var above = new Rect(column.xMin, column.yMax + gap, w, h);
            // second choice: just under the list
            var below = new Rect(column.xMin, (haveRows ? rows.yMin : column.yMin) - gap - h, w, h);

            // above the tabs is the intended spot; only move below if that rect is actually blocked
            Rect chosen = above;
            string where = "above tabs";
            string overlap = FirstOverlap(above, obstacles);
            if (overlap != null && haveRows && Fits(below, obstacleRects, space))
            {
                chosen = below;
                where = "below list";
            }

            float x = chosen.center.x + SearchEverythingMod.BoxOffsetX * k;
            float y = chosen.center.y + SearchEverythingMod.BoxOffsetY * k;
            root.transform.localPosition = new Vector3(x, y, -20f);

            if (!s_loggedPlace)
            {
                s_loggedPlace = true;
                string overlapNote = overlap != null && where.StartsWith("above tabs") ? $" (overlaps {overlap})" : "";
                SearchEverythingMod.Debug($"recipe search box placed {where}{overlapNote}: pos=({x:0.#},{y:0.#}) size={SearchBox.Width}x{SearchBox.Height} k={k:0.###} " +
                    $"column={Describe(column)} header={(haveHeader ? Describe(headerRect) : "none")} title={(haveTitle ? Describe(title) : "none")} rows={(haveRows ? Describe(rows) : "none")}");
            }
        }

        private static string Describe(Rect r) => $"[x {r.xMin:0.#}..{r.xMax:0.#}, y {r.yMin:0.#}..{r.yMax:0.#}]";

        private static string FirstOverlap(Rect box, System.Collections.Generic.List<(string name, Rect rect)> obstacles)
        {
            foreach (var item in obstacles)
            {
                if (box.xMin < item.rect.xMax && box.xMax > item.rect.xMin && box.yMin < item.rect.yMax && box.yMax > item.rect.yMin)
                    return item.name + " " + Describe(item.rect);
            }
            return null;
        }

        // ignore a parent that's really a background or the panel frame; keep only compact children
        private static void AddCompactObstacle(string name, Transform t, Transform space, float maxH, System.Collections.Generic.List<(string name, Rect rect)> dest)
        {
            if (t == null || !t.gameObject.activeInHierarchy)
                return;
            if (TryGetRect(t, space, out var rect) && rect.height <= maxH)
            {
                dest.Add((name, rect));
                return;
            }
            foreach (var widget in t.GetComponentsInChildren<UIWidget>(false))
            {
                if (widget == null || !widget.gameObject.activeInHierarchy)
                    continue;
                if (TryGetRect(widget.transform, space, out var child) && child.height <= maxH)
                    dest.Add((name, child));
            }
        }

        private static bool Overlaps(Rect box, System.Collections.Generic.List<Rect> obstacles)
        {
            foreach (var obstacle in obstacles)
            {
                if (box.xMin < obstacle.xMax && box.xMax > obstacle.xMin && box.yMin < obstacle.yMax && box.yMax > obstacle.yMin)
                    return true;
            }
            return false;
        }

        private static bool Fits(Rect box, System.Collections.Generic.List<Rect> obstacles, Transform space)
        {
            if (Overlaps(box, obstacles))
                return false;

            // keep the box on screen
            var camera = UICamera.mainCamera;
            if (camera != null)
            {
                var low = camera.WorldToViewportPoint(space.TransformPoint(new Vector3(box.xMin, box.yMin, 0f)));
                var high = camera.WorldToViewportPoint(space.TransformPoint(new Vector3(box.xMax, box.yMax, 0f)));
                if (low.x < 0.01f || low.y < 0.01f || high.x > 0.99f || high.y > 0.99f)
                    return false;
            }
            return true;
        }

        private static Rect Union(Rect a, Rect b)
        {
            float xMin = Mathf.Min(a.xMin, b.xMin);
            float yMin = Mathf.Min(a.yMin, b.yMin);
            float xMax = Mathf.Max(a.xMax, b.xMax);
            float yMax = Mathf.Max(a.yMax, b.yMax);
            return new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
        }

        // widget bounds of everything under t, expressed in the box parent's local space
        private static bool TryGetRect(Transform t, Transform space, out Rect rect)
        {
            rect = new Rect();
            var bounds = NGUIMath.CalculateAbsoluteWidgetBounds(t);
            if (bounds.size.sqrMagnitude <= 0f)
                return false;
            var a = space.InverseTransformPoint(bounds.min);
            var b = space.InverseTransformPoint(bounds.max);
            float xMin = Mathf.Min(a.x, b.x);
            float yMin = Mathf.Min(a.y, b.y);
            float xMax = Mathf.Max(a.x, b.x);
            float yMax = Mathf.Max(a.y, b.y);
            rect = new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
            return true;
        }

        // the tab button is the nearest parent holding a UIButton; generic GetComponentInParent<T>(bool) throws under Il2CppInterop
        private static GameObject RootOf(CookingToolPanelFilterButton button)
        {
            for (var t = button.transform; t != null; t = t.parent)
                if (t.GetComponent<UIButton>() != null)
                    return t.gameObject;
            return button.gameObject;
        }

        private static void OnTextChanged()
        {
            if (s_box == null)
                return;

            s_query = s_box.Query;

            // one list rebuild per frame, however many characters arrived
            if (!s_refreshQueued)
            {
                s_refreshQueued = true;
                MelonCoroutines.Start(RefreshNextFrame());
            }
        }

        private static System.Collections.IEnumerator RefreshNextFrame()
        {
            yield return null;
            s_refreshQueued = false;

            var panel = s_panel;
            if (panel == null || s_box == null || !panel.IsEnabled() || !panel.m_ShowingAsRecipeBook)
                yield break;

            bool wasTyping = IsTyping;
            // rebuilds the list through the game's own path, which calls PassesFilter for every recipe
            panel.UpdateFilterIndex(panel.m_SelectedFilterIndex);
            // rebuilding can move the UI selection; hand it back so typing carries on
            if (wasTyping && !IsTyping)
            {
                s_box.Focus();
            }
        }

        private static void OnClearClicked() => Clear();

        // clicking X selects the X button and deselects the input, so refresh and focus again once NGUI is done with the click
        private static System.Collections.IEnumerator ClearAndRefocus()
        {
            yield return null;
            var panel = s_panel;
            if (panel == null || s_box == null || !panel.IsEnabled() || !panel.m_ShowingAsRecipeBook)
                yield break;
            panel.UpdateFilterIndex(panel.m_SelectedFilterIndex);
            yield return null;
            s_box?.Focus();
        }
    }
}
