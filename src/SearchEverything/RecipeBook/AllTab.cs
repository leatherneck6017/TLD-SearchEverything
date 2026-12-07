using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppTLD.Cooking;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SearchEverything.RecipeBook
{
    // Adds an ALL tab to the journal recipe book. The tab is a clone of the first category button that is
    // put into Panel_Cooking.m_FilterButtons right before the panel opens, so the game's own setup lays it out,
    // wires it into the category navigation and handles highlight, arrow and gamepad. Its filter passes
    // whatever any real tab passes, so every recipe shows once.
    internal static class AllTab
    {
        internal const string Title = "ALL RECIPES";

        private static CookingToolPanelFilterButton s_all;
        private static Panel_Cooking s_panel;
        private static UILabel s_label;
        private static CategoryButton s_allState;

        internal static bool IsAll(CookingToolPanelFilterButton button) => s_all != null && button == s_all;

        internal static bool IsAllButton(UIButton button) => s_all != null && button != null && RootOf(s_all) == button.gameObject;

        // fallback for when the navigation ignores a click on ALL
        internal static void Select()
        {
            if (s_panel == null || s_all == null)
                return;
            // the game rebuilds its tab navigation without ALL, so switch the list directly and move the highlight by hand
            var nav = s_panel.m_CategoryNavigation;
            s_panel.UpdateFilterIndex(s_panel.m_FilterButtons.IndexOf(s_all));
            if (nav.m_SelectedHighlight != null)
                nav.m_SelectedHighlight.transform.position = RootOf(s_all).transform.position;
        }

        // the game shows the selected tab by tinting its icon; ALL has no icon, so tint the label and dim the vanilla tabs ourselves
        internal static void RefreshHighlight()
        {
            if (s_all == null || s_label == null || s_panel == null || !s_panel.m_ShowingAsRecipeBook)
                return;
            bool selected = IsSelected();
            // the label is a child of the button sprite, so it follows the button's tint; set the tint the way the game does
            s_allState ??= new CategoryButton(RootOf(s_all).GetComponent<UIButton>());
            s_allState.SetButtonState(selected ? CategoryButton.ButtonState.Selected : CategoryButton.ButtonState.NotSelected, true);
            if (!selected)
                return;
            var tabs = s_panel.m_CategoryNavigation.m_CategoryButtons;
            if (tabs == null)
                return;
            foreach (var tab in tabs)
                tab.SetButtonState(CategoryButton.ButtonState.NotSelected, true);
        }

        // after ALL, clicking the tab the game still thinks is current would do nothing, so switch to it by hand
        internal static void SelectVanilla(UIButton button)
        {
            var tabs = s_panel.m_CategoryNavigation.m_CategoryButtons;
            for (int i = 0; i < tabs.Count; i++)
            {
                if (tabs[i].Button != button)
                    continue;
                s_panel.m_CategoryNavigation.SetCurrentIndex(i, true);
                s_panel.UpdateFilterIndexFromCategoryNavigation(i);
                return;
            }
        }

        internal static bool IsSelected()
        {
            if (s_all == null || s_panel == null)
                return false;
            var buttons = s_panel.m_FilterButtons;
            int index = s_panel.m_SelectedFilterIndex;
            return index >= 0 && index < buttons.Count && buttons[index] == s_all;
        }

        // clones the ALL tab ahead of the first open, hidden and not in the tab list until Prepare adds it.
        // true only if it was built this call
        internal static bool Prebuild()
        {
            if (s_all != null)
                return false;
            if (!InterfaceManager.TryGetPanel<Panel_Cooking>(out var panel) || panel == null)
                return false;
            var buttons = panel.m_FilterButtons;
            if (buttons == null || buttons.Count == 0)
                return false;
            s_panel = panel;
            s_all = Create(panel);
            RootOf(s_all).SetActive(false);
            return true;
        }

        // runs before Panel_Cooking.Enable(true): journal recipe book gets the tab, the cooking panel at a fire does not
        internal static void Prepare(Panel_Cooking panel)
        {
            s_panel = panel;
            var buttons = panel.m_FilterButtons;

            if (panel.m_ShowingAsRecipeBook)
            {
                if (s_all == null)
                    s_all = Create(panel);
                if (!buttons.Contains(s_all))
                    buttons.Add(s_all);
                // the button root may be a parent of the filter component, and Prebuild hides that root
                RootOf(s_all).SetActive(true);
            }
            else if (s_all != null)
            {
                buttons.Remove(s_all);
                if (panel.m_SelectedFilterIndex >= buttons.Count)
                    panel.m_SelectedFilterIndex = 0;
                s_all.gameObject.SetActive(false);
            }
        }

        // runs after Enable(true): tells us if the game's setup picked the tab up
        internal static void Verify(Panel_Cooking panel)
        {
            if (!panel.m_ShowingAsRecipeBook || s_all == null)
                return;

            var valid = panel.m_ValidFilterButtons;
            // the game builds the valid list and the tab navigation without asking IsValidFilter, so add ALL by hand
            if (!valid.Contains(s_all))
                valid.Add(s_all);
            var navButtons = new Il2CppSystem.Collections.Generic.List<UIButton>();
            foreach (var button in valid)
            {
                var uiButton = RootOf(button).GetComponent<UIButton>();
                if (uiButton != null)
                    navButtons.Add(uiButton);
            }
            var nav = panel.m_CategoryNavigation;
            nav.Initialize(navButtons);
            nav.SetCurrentIndex(Mathf.Max(0, valid.IndexOf(panel.m_FilterButtons[panel.m_SelectedFilterIndex])), true);

            Place();
            HideIcon();
            if (!valid.Contains(s_all))
                SearchEverythingMod.Warn($"ALL tab was not picked up by the recipe book (filters={panel.m_FilterButtons.Count}, valid={valid.Count}). Include MelonLoader/Latest.log when you report it.");
        }

        // true if any real tab would list this recipe
        internal static bool AnyTabPasses(CookableItem item)
        {
            foreach (var button in RealTabs())
                if (button.PassesFilter(item))
                    return true;
            return false;
        }

        // the first real tab that lists this recipe
        internal static CookingToolPanelFilterButton RealTabFor(CookableItem item)
        {
            foreach (var button in RealTabs())
                if (button.PassesFilter(item))
                    return button;
            return null;
        }

        // the cooking tool of the first real tab that lists this recipe, so the row's availability icon is judged against the right tool
        internal static CookingPotItem ToolFor(CookableItem item, CookingPotItem fallback)
        {
            var tool = RealTabFor(item)?.GetCookingPotItem();
            return tool != null ? tool : fallback;
        }

        // the tab icon for this recipe; some recipes are listed under a tool tab and NO TOOL REQUIRED, and no tool wins
        internal static UISprite TabIconFor(CookableItem item)
        {
            CookingToolPanelFilterButton match = null;
            foreach (var button in RealTabs())
            {
                if (!button.PassesFilter(item))
                    continue;
                if (button.GetCookingPotItem() == null)
                {
                    match = button;
                    break;
                }
                match ??= button;
            }
            return match != null ? RootOf(match).GetComponent<UISprite>() : null;
        }

        // the cloned tab never loaded its own tools, so lend it the first real tab's
        internal static CookingToolPanelFilterButton FirstRealTab()
        {
            foreach (var button in RealTabs())
                return button;
            return null;
        }

        private static IEnumerable<CookingToolPanelFilterButton> RealTabs()
        {
            // the valid list is what the player sees; it is still empty while the game builds it, so fall back to every tab
            var source = s_panel.m_ValidFilterButtons.Count > 0 ? s_panel.m_ValidFilterButtons : s_panel.m_FilterButtons;
            for (int i = 0; i < source.Count; i++)
            {
                var button = source[i];
                if (!IsAll(button))
                    yield return button;
            }
        }

        private static CookingToolPanelFilterButton Create(Panel_Cooking panel)
        {
            var root = RootOf(panel.m_FilterButtons[0]);

            var clone = Object.Instantiate(root, root.transform.parent);
            clone.name = "SearchEverything_AllTab";
            clone.transform.localPosition = root.transform.localPosition;
            clone.transform.localScale = root.transform.localScale;
            clone.SetActive(true);

            Restyle(panel, clone);

            // the copied click handler still points at the tab it was cloned from, so ALL gets its own
            var uiButton = clone.GetComponent<UIButton>();
            if (uiButton != null)
            {
                uiButton.hoverSprite = uiButton.pressedSprite = uiButton.disabledSprite = null;
                uiButton.onClick.Clear();
                uiButton.onClick.Add(new EventDelegate(DelegateSupport.ConvertDelegate<EventDelegate.Callback>(new System.Action(Select))));
            }
            return clone.GetComponentInChildren<CookingToolPanelFilterButton>(true);
        }

        // generic GetComponentInParent<T>(bool) throws under Il2CppInterop, so walk up by hand
        private static GameObject RootOf(CookingToolPanelFilterButton button)
        {
            for (var t = button.transform; t != null; t = t.parent)
                if (t.GetComponent<UIButton>() != null)
                    return t.gameObject;
            return button.gameObject;
        }

        // the tabs sit at fixed spots, so put ALL one step past the last visible tab
        private static void Place()
        {
            GameObject last = null, prev = null;
            foreach (var button in RealTabs())
            {
                if (!button.gameObject.activeInHierarchy)
                    continue;
                prev = last;
                last = RootOf(button);
            }
            if (last == null)
                return;

            var step = prev != null ? last.transform.localPosition - prev.transform.localPosition : new Vector3(80f, 0f, 0f);
            RootOf(s_all).transform.localPosition = last.transform.localPosition + step;
        }

        // the game resets the tab icons on refresh, so switch the copied icon off instead of fading it
        internal static void HideIcon()
        {
            if (s_all == null)
                return;
            // the sprite on the button root is the tool icon, bg tile is the game's highlight
            var root = RootOf(s_all);
            var icon = root.GetComponent<UISprite>();
            // NGUI ignores clicks on a disabled widget, so keep it on and just give it nothing to draw
            if (icon != null)
                icon.atlas = null;
        }

        // hides the copied tool icon and writes ALL over the button instead
        private static void Restyle(Panel_Cooking panel, GameObject clone)
        {
            var icon = clone.GetComponent<UISprite>();
            // NGUI ignores clicks on a disabled widget, so keep it on and just give it nothing to draw
            if (icon != null)
                icon.atlas = null;
            var background = icon;

            // borrow a label that already has the game's font and style
            var labelObject = Object.Instantiate(panel.m_RecipesHeader.gameObject, clone.transform);
            labelObject.name = "AllLabel";
            labelObject.layer = clone.layer;
            foreach (var behaviour in labelObject.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour.GetIl2CppType().Name != nameof(UILabel))
                    Object.Destroy(behaviour);

            var label = labelObject.GetComponent<UILabel>();
            s_label = label;
            label.text = "ALL";
            label.alpha = 1f;
            label.color = Color.white;
            label.pivot = UIWidget.Pivot.Center;
            label.alignment = NGUIText.Alignment.Center;
            label.overflowMethod = UILabel.Overflow.ShrinkContent;
            label.width = background != null ? background.width : 64;
            label.height = background != null ? background.height : 64;
            label.depth = background != null ? background.depth + 5 : 50;
            label.transform.localPosition = Vector3.zero;
            label.transform.localScale = Vector3.one;
            labelObject.SetActive(true);
        }
    }
}
