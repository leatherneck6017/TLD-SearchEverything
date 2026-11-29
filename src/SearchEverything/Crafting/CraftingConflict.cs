using System.Collections.Generic;
using Il2Cpp;
using Il2CppInterop.Runtime;
using MelonLoader;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SearchEverything.Crafting
{
    // CraftingSearch and this mod would both put a box on Panel_Crafting. If that other mod is
    // loaded, we leave crafting alone and warn when the panel opens.
    internal static class CraftingConflict
    {
        internal const string WarningText = "SEARCH EVERYTHING: REMOVE CRAFTINGSEARCH TO USE THE BUILT-IN CRAFTING SEARCH";

        private const int FontSize = 16;
        private const string ObjectName = "SearchEverything_CraftingConflictWarning";

        private static bool s_present;
        private static bool s_detected;
        private static bool s_logged;
        private static bool s_bannerErrorLogged;
        private static bool s_loggedPlace;
        private static GameObject s_root;
        private static UILabel s_label;

        internal static bool Present
        {
            get
            {
                if (!s_detected)
                    Detect();
                return s_present;
            }
        }

        internal static void Detect()
        {
            s_detected = true;
            s_present = Find();
            if (s_present)
                LogOnce();
        }

        // a label on the crafting panel, just above the button legend, so it doesn't sit on top of
        // Crafting Search's box in the HUD message strip
        internal static void WarnOnOpen(Panel_Crafting panel)
        {
            if (!Present)
                return;
            LogOnce();
            try
            {
                ShowBanner(panel);
                MelonCoroutines.Start(PlaceNextFrame(panel));
            }
            catch (System.Exception ex)
            {
                LogBannerError("WarnOnOpen", ex);
            }
        }

        internal static void Hide()
        {
            try
            {
                if (s_root != null)
                    s_root.SetActive(false);
            }
            catch (System.Exception ex)
            {
                LogBannerError("Hide", ex);
            }
        }

        private static void ShowBanner(Panel_Crafting panel)
        {
            if (panel == null || panel.transform == null)
                return;

            var parent = panel.transform.childCount > 0 ? panel.transform.GetChild(0) : panel.transform;
            if (parent == null)
                parent = panel.transform;

            if (s_root == null || s_label == null || s_root.transform == null || s_root.transform.parent != parent)
            {
                if (s_root != null)
                    Object.Destroy(s_root);
                s_root = null;
                s_label = null;

                s_label = CreateLabel(parent, panel);
                if (s_label == null)
                {
                    LogBannerError("ShowBanner", new System.InvalidOperationException("could not create a warning label (no usable font)"));
                    return;
                }
                s_root = s_label.gameObject;
            }

            s_root.SetActive(true);
            if (HasFont(s_label))
            {
                s_label.text = WarningText;
                s_label.fontSize = FontSize;
            }
            PlaceBanner(panel);
        }

        // a new UILabel with no font NREs inside ProcessText when alignment or text is set, so clone a
        // real game label (or copy its ambigiousFont) before touching those properties
        private static UILabel CreateLabel(Transform parent, Component fontRoot)
        {
            var source = FindFont(fontRoot) ?? FindFont(null);
            if (source == null || !HasFont(source))
                return null;

            UILabel label = null;
            try
            {
                var go = Object.Instantiate(source.gameObject, parent);
                go.name = ObjectName;
                go.SetActive(true);
                go.layer = parent.gameObject.layer;
                go.transform.localScale = Vector3.one;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localPosition = Vector3.zero;
                StripNonLabels(go);
                label = go.GetComponent<UILabel>();
                if (label == null)
                {
                    foreach (var childLabel in go.GetComponentsInChildren<UILabel>(true))
                    {
                        if (childLabel != null)
                        {
                            label = childLabel;
                            break;
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                SearchEverythingMod.Debug("crafting conflict warning: cloning a label failed: " + ex.Message);
                label = null;
            }

            if (label == null)
            {
                var go = new GameObject(ObjectName);
                go.transform.SetParent(parent, false);
                go.layer = parent.gameObject.layer;
                go.transform.localScale = Vector3.one;
                label = go.AddComponent<UILabel>();
                if (!CopyFont(source, label) || !HasFont(label))
                {
                    Object.Destroy(go);
                    return null;
                }
            }

            try
            {
                if (!HasFont(label) && !CopyFont(source, label))
                {
                    Object.Destroy(label.gameObject);
                    return null;
                }
                label.pivot = UIWidget.Pivot.Center;
                label.alignment = NGUIText.Alignment.Center;
                label.overflowMethod = UILabel.Overflow.ResizeHeight;
                label.maxLineCount = 2;
                label.fontSize = FontSize;
                label.height = FontSize * 3;
                label.depth = 600;
                label.color = Color.white;
                try
                {
                    label.effectStyle = UILabel.Effect.Outline;
                    label.effectColor = new Color(0f, 0f, 0f, 0.85f);
                    label.effectDistance = new Vector2(1f, 1f);
                }
                catch { }
                label.SetAnchor((Transform)null);
                label.text = WarningText;
                label.MarkAsChanged();
            }
            catch (System.Exception ex)
            {
                SearchEverythingMod.Debug("crafting conflict warning: styling the label failed: " + ex.Message);
                if (label != null)
                    Object.Destroy(label.gameObject);
                return null;
            }
            return label;
        }

        private static bool CopyFont(UILabel source, UILabel dest)
        {
            if (source == null || dest == null)
                return false;
            try
            {
                var font = source.ambigiousFont;
                if (font != null)
                {
                    dest.ambigiousFont = font;
                    return HasFont(dest);
                }
            }
            catch { }
            try
            {
                if (source.bitmapFont != null)
                {
                    dest.bitmapFont = source.bitmapFont;
                    return HasFont(dest);
                }
            }
            catch { }
            try
            {
                if (source.trueTypeFont != null)
                {
                    dest.trueTypeFont = source.trueTypeFont;
                    return HasFont(dest);
                }
            }
            catch { }
            return HasFont(dest);
        }

        private static bool HasFont(UILabel label)
        {
            if (label == null)
                return false;
            try
            {
                if (label.ambigiousFont != null)
                    return true;
            }
            catch { }
            try
            {
                if (label.bitmapFont != null || label.trueTypeFont != null)
                    return true;
            }
            catch { }
            return false;
        }

        private static void StripNonLabels(GameObject root)
        {
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null)
                    continue;
                string typeName;
                try { typeName = behaviour.GetIl2CppType().Name; }
                catch { typeName = behaviour.GetType().Name; }
                if (typeName == nameof(UILabel) || typeName == nameof(UIWidget))
                    continue;
                Object.Destroy(behaviour);
            }
        }

        private static System.Collections.IEnumerator PlaceNextFrame(Panel_Crafting panel)
        {
            yield return null;
            try
            {
                if (panel != null && panel.IsEnabled())
                    PlaceBanner(panel);
            }
            catch (System.Exception ex)
            {
                LogBannerError("PlaceNextFrame", ex);
            }
        }

        private static void PlaceBanner(Panel_Crafting panel)
        {
            if (s_root == null || s_label == null || panel == null)
                return;

            var space = s_root.transform.parent;
            if (space == null)
                return;
            float k = UiPlace.ScaleTo(space, space);
            s_root.transform.localScale = new Vector3(k, k, 1f);

            var bottomParts = new List<Rect>();
            try { AddLegend(panel.m_ButtonLegendContainer, space, bottomParts); }
            catch { }
            try { AddLegend(panel.m_FilterButtonLegendContainer, space, bottomParts); }
            catch { }

            float margin = UiPlace.Margin * k;
            float width = 720f * k;
            float viewCenterX = 0f;
            float yBottom = -280f * k;

            if (UiPlace.TryGetViewport(space, out var view))
            {
                viewCenterX = view.center.x;
                width = Mathf.Min(width, Mathf.Max(200f * k, view.width - margin * 2f));
                yBottom = view.yMin + margin;
            }

            if (UiPlace.UnionAll(bottomParts, out var legend))
            {
                // sit just above the button legend, still in the lower part of the panel
                yBottom = legend.yMax + margin;
                if (Mathf.Abs(legend.center.x) > 1f)
                    viewCenterX = legend.center.x;
            }

            if (HasFont(s_label))
            {
                s_label.width = Mathf.Max(200, Mathf.RoundToInt(width / k));
                s_label.MarkAsChanged();
            }
            float labelH = FontSize * 2f * k;
            try { labelH = Mathf.Max(labelH, s_label.height * k); } catch { }
            float y = yBottom + labelH * 0.5f;
            s_root.transform.localPosition = new Vector3(viewCenterX, y, -20f);
            if (!s_loggedPlace)
            {
                s_loggedPlace = true;
                SearchEverythingMod.Debug($"crafting conflict warning placed at ({viewCenterX:0.#},{y:0.#})");
            }
        }

        private static void AddLegend(ButtonLegendContainer legend, Transform space, List<Rect> dest)
        {
            if (legend == null)
                return;
            if (legend.m_ButtonLegendParent != null)
                UiPlace.TryAdd(legend.m_ButtonLegendParent.transform, space, dest);
            else if (legend.m_Parent != null)
                UiPlace.TryAdd(legend.m_Parent.transform, space, dest);
            else if (legend.m_ButtonLegend != null)
                UiPlace.TryAdd(legend.m_ButtonLegend.transform, space, dest);
        }

        private static UILabel FindFont(Component root)
        {
            if (root != null)
            {
                foreach (var label in root.GetComponentsInChildren<UILabel>(true))
                {
                    if (HasFont(label))
                        return label;
                }
            }

            foreach (var label in Resources.FindObjectsOfTypeAll<UILabel>())
            {
                if (HasFont(label))
                    return label;
            }
            return null;
        }

        private static void LogBannerError(string where, System.Exception ex)
        {
            if (s_bannerErrorLogged)
            {
                SearchEverythingMod.Debug($"crafting conflict warning {where}: {ex.GetType().Name}: {ex.Message}");
                return;
            }
            s_bannerErrorLogged = true;
            SearchEverythingMod.Warn($"crafting conflict warning failed in {where} ({ex.GetType().Name}: {ex.Message}). The log already notes that CraftingSearch is loaded; the on-screen warning may be missing.");
            if (s_root != null)
            {
                try { Object.Destroy(s_root); } catch { }
            }
            s_root = null;
            s_label = null;
        }

        private static void LogOnce()
        {
            if (s_logged)
                return;
            s_logged = true;
            SearchEverythingMod.Warn("CraftingSearch is loaded, so Search Everything will not add its own crafting search. " +
                "Remove CraftingSearch if you want the built-in one. In-game message: " + WarningText);
        }

        private static bool Find()
        {
            try
            {
                foreach (var melon in MelonBase.RegisteredMelons)
                {
                    if (IsCraftingSearch(melon))
                        return true;
                }
            }
            catch (System.Exception ex)
            {
                SearchEverythingMod.Debug("RegisteredMelons scan failed: " + ex.Message);
            }

            try
            {
                foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (asm == null)
                        continue;
                    string name = asm.GetName().Name;
                    if (name != null && name.Equals("CraftingSearch", System.StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch (System.Exception ex)
            {
                SearchEverythingMod.Debug("assembly scan failed: " + ex.Message);
            }

            return false;
        }

        private static bool IsCraftingSearch(MelonBase melon)
        {
            if (melon == null)
                return false;

            try
            {
                string infoName = melon.Info != null ? melon.Info.Name : null;
                if (MatchesName(infoName))
                    return true;
            }
            catch { }

            try
            {
                var type = melon.GetType();
                if (type != null)
                {
                    if (MatchesName(type.Name) || MatchesName(type.Namespace))
                        return true;
                    var asm = type.Assembly != null ? type.Assembly.GetName().Name : null;
                    if (MatchesName(asm))
                        return true;
                }
            }
            catch { }

            return false;
        }

        private static bool MatchesName(string name) =>
            !string.IsNullOrEmpty(name) &&
            name.Replace(" ", "").Equals("CraftingSearch", System.StringComparison.OrdinalIgnoreCase);
    }
}
