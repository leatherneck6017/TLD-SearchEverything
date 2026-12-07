using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SearchEverything
{
    // The NGUI search box from CraftingSearch, shared so every menu looks the same.
    // Placement, filtering and the placeholder string stay with the menu that uses it.
    internal sealed class SearchBox
    {
        internal const int Width = 380;
        internal const int Height = 36;
        internal const int PlaceholderFontSize = 13;
        internal const int TypedFontSize = 16;

        private static readonly Color s_textColor = Color.white;
        private static readonly Color s_clearColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        private static readonly Color s_boxColor = new Color(0.15f, 0.17f, 0.17f, 0.95f);

        private static readonly System.Collections.Generic.List<SearchBox> s_live = new();
        private static UIInput s_template;
        private static UIAtlas s_atlas;
        private static string s_spriteName;
        private static UIBasicSprite.Type s_spriteType;

        private readonly System.Action s_onChange;
        private bool s_suppress;
        private bool s_pendingTabFocus;

        internal GameObject Root { get; }
        internal UIInput Input { get; }
        internal GameObject ClearButton { get; }

        internal string Query => Input != null && Input.value != null ? Input.value.Trim() : "";

        internal bool IsTyping =>
            Input != null && (Input.isSelected || UICamera.selectedObject == Input.gameObject);

        internal bool IsFocused =>
            Input != null && (UIInput.selection == Input || Input.isSelected);

        internal static bool AnyFocused
        {
            get
            {
                for (int i = s_live.Count - 1; i >= 0; i--)
                {
                    var box = s_live[i];
                    if (box == null || box.Input == null || box.Root == null)
                    {
                        s_live.RemoveAt(i);
                        continue;
                    }
                    if (box.IsFocused)
                        return true;
                }
                return false;
            }
        }

        // any search box currently shown, focused or not — used so Tab can be stolen from the game
        internal static bool AnyOpen
        {
            get
            {
                for (int i = s_live.Count - 1; i >= 0; i--)
                {
                    var box = s_live[i];
                    if (box == null || box.Input == null || box.Root == null)
                    {
                        s_live.RemoveAt(i);
                        continue;
                    }
                    if (box.Root.activeInHierarchy)
                        return true;
                }
                return false;
            }
        }

        private SearchBox(GameObject root, UIInput input, GameObject clearButton, System.Action onChange)
        {
            Root = root;
            Input = input;
            ClearButton = clearButton;
            s_onChange = onChange;
            s_live.Add(this);
        }

        internal static SearchBox Create(Transform parent, string name, string placeholder, Component searchRoot, UISprite backgroundHint, System.Action onChange, System.Action onClear)
        {
            if (s_template == null)
                s_template = FindTemplateInput();

            GameObject clone;
            if (s_template != null)
            {
                clone = Object.Instantiate(s_template.gameObject, parent);
                // strip gameplay, localization and tween scripts so nothing overwrites the text or blocks NGUI
                StripNonUiMonoBehaviours(clone, nameof(UIInput), nameof(UISprite), nameof(UILabel), nameof(UIWidget), nameof(BoxCollider));
                foreach (var widget in clone.GetComponentsInChildren<UIWidget>(true))
                {
                    widget.alpha = 1f;
                    widget.gameObject.SetActive(true);
                }
            }
            else
            {
                SearchEverythingMod.Warn("could not find a game UIInput to copy, using a plain one");
                clone = new GameObject();
                clone.transform.SetParent(parent, false);
            }

            clone.name = name;
            SetLayerRecursively(clone, parent.gameObject.layer);
            clone.SetActive(true);
            clone.transform.localScale = Vector3.one;
            clone.transform.localRotation = Quaternion.identity;

            var input = clone.GetComponent<UIInput>() ?? clone.AddComponent<UIInput>();
            var fontSource = FindFontSource(searchRoot);

            DestroyExistingWidgets<UISprite>(clone);
            CreateBackground(clone, searchRoot, backgroundHint);
            DestroyExistingWidgets<UILabel>(clone);

            var label = CreateClonedOrNewLabel("SearchLabel", clone.transform, fontSource);
            ApplyLabelVisibilityAndColor(label, s_textColor);
            label.pivot = UIWidget.Pivot.Left;
            label.alignment = NGUIText.Alignment.Left;
            label.overflowMethod = UILabel.Overflow.ClampContent;
            label.maxLineCount = 1;
            label.fontSize = PlaceholderFontSize;
            label.width = 360;
            label.height = label.fontSize * 2;
            label.depth = 500;
            label.transform.localScale = Vector3.one;
            label.transform.localPosition = new Vector3(-185f, 0f, -2f);
            label.text = placeholder;
            // a cloned header may still be anchored to something in the panel; this label is placed by hand
            label.SetAnchor((Transform)null);
            label.MarkAsChanged();

            input.label = label;
            input.enabled = true;
            input.onChange.Clear();
            input.onSubmit.Clear();
            input.defaultText = placeholder;
            // UIInput cached the template's gray at Init and reapplies it on deselect
            input.mDefaultColor = s_textColor;
            input.value = "";
            input.activeTextColor = s_textColor;
            input.caretColor = s_textColor;
            input.characterLimit = 40;
            input.inputType = UIInput.InputType.Standard;
            input.validation = UIInput.Validation.None;
            input.hideInput = false;
            // a cloned UIInput may point Tab at another widget; we handle Tab ourselves
            input.selectOnTab = null;

            var collider = clone.GetComponent<BoxCollider>() ?? clone.AddComponent<BoxCollider>();
            collider.size = new Vector3(Width, Height, 1f);
            collider.center = Vector3.zero;
            collider.enabled = true;

            var box = new SearchBox(clone, input, CreateClearButton(clone, fontSource, onClear), onChange);
            box.SyncPlaceholderFontSize();

            EventDelegate.Add(input.onChange, DelegateSupport.ConvertDelegate<EventDelegate.Callback>(
                new System.Action(box.OnInputChanged)));

            return box;
        }

        // used when a menu doesn't have room for the usual 380-unit width (backpack vs mini-nav)
        internal void SetOuterWidth(int width)
        {
            if (Root == null)
                return;

            width = Mathf.Max(180, width);
            var collider = Root.GetComponent<BoxCollider>();
            if (collider != null)
                collider.size = new Vector3(width, Height, 1f);

            foreach (var widget in Root.GetComponentsInChildren<UIWidget>(true))
            {
                if (widget == null || widget is UILabel)
                    continue;
                if (ClearButton != null && (widget.gameObject == ClearButton || widget.transform.IsChildOf(ClearButton.transform)))
                    continue;
                if (widget is UISprite || widget is UITexture)
                {
                    widget.pivot = UIWidget.Pivot.Center;
                    widget.width = width;
                    widget.MarkAsChanged();
                }
            }

            if (Input != null && Input.label != null)
            {
                Input.label.width = Mathf.Max(80, width - 40);
                Input.label.transform.localPosition = new Vector3(-width * 0.5f + 5f, 0f, -2f);
                Input.label.MarkAsChanged();
            }
            if (ClearButton != null)
                ClearButton.transform.localPosition = new Vector3(width * 0.5f - 13f, 0f, -3f);
        }

        internal void SetText(string value)
        {
            if (Input == null)
                return;
            s_suppress = true;
            try { Input.value = value ?? ""; }
            finally { s_suppress = false; }
            ApplyValueStyle();
        }

        internal void Focus()
        {
            if (Input == null)
                return;
            KeyBlock.EnsureApplied();
            Input.isSelected = true;
            UICamera.selectedObject = Input.gameObject;
            Input.cursorPosition = Input.value != null ? Input.value.Length : 0;
            SyncPlaceholderFontSize();
        }

        internal void Unfocus()
        {
            if (Input == null)
                return;
            s_pendingTabFocus = false;
            Input.isSelected = false;
            if (UICamera.selectedObject == Input.gameObject)
                UICamera.selectedObject = null;
            SyncPlaceholderFontSize();
        }

        // used by Tab and by auto-focus: wait until the next Tick so the key that opened the
        // panel (I, G, Tab, ...) is not typed into the box or also handled as a close
        internal void RequestFocusNextFrame()
        {
            KeyBlock.EnsureApplied();
            s_pendingTabFocus = true;
            KeyBlock.HoldThisFrame();
        }

        // re-apply a Tab or auto-focus on a later frame, after NGUI or the game has finished with the opening key
        internal void ApplyPendingTabFocus()
        {
            if (!s_pendingTabFocus)
                return;
            // wait out the key that opened the panel so it isn't typed into the box
            if (!string.IsNullOrEmpty(UnityEngine.Input.inputString) || UnityEngine.Input.anyKeyDown)
            {
                KeyBlock.HoldThisFrame();
                return;
            }
            s_pendingTabFocus = false;
            if (Root != null && Root.activeInHierarchy)
                Focus();
            KeyBlock.HoldThisFrame();
        }

        // Tab focuses the box, or leaves it if it's already focused. Returns true when Tab was consumed.
        internal bool ToggleFocusOnTab()
        {
            if (Input == null || Root == null || !Root.activeInHierarchy)
                return false;
            KeyBlock.EnsureApplied();
            if (!KeyBlock.TabDown())
                return false;

            if (IsTyping)
            {
                Unfocus();
            }
            else
            {
                Focus();
                s_pendingTabFocus = true;
            }
            KeyBlock.HoldThisFrame();
            return true;
        }

        // drop the instance without destroying the object, for when the panel is already going away
        internal void Detach()
        {
            s_live.Remove(this);
        }

        internal void Destroy()
        {
            Detach();
            if (Root != null)
                Object.Destroy(Root);
        }

        // UIInput rewrites the label when it loses focus, so the menu should call this from Update
        internal void SyncPlaceholderFontSize()
        {
            if (Input == null || Input.label == null)
                return;

            bool isFocused = false;
            try { isFocused = Input.isSelected; } catch { }

            bool showingPlaceholder = !isFocused && string.IsNullOrEmpty(Input.value);
            int targetSize = showingPlaceholder ? PlaceholderFontSize : TypedFontSize;

            if (Input.label.fontSize != targetSize)
            {
                Input.label.fontSize = targetSize;
                Input.label.height = targetSize * 2;
                Input.label.MarkAsChanged();
            }

            if (showingPlaceholder && Input.label.color != s_textColor)
            {
                Input.label.color = s_textColor;
                Input.label.MarkAsChanged();
            }
        }

        private void OnInputChanged()
        {
            if (s_suppress || Input == null)
                return;
            ApplyValueStyle();
            s_onChange?.Invoke();
        }

        private void ApplyValueStyle()
        {
            if (Input == null)
                return;

            string value = Input.value ?? "";
            ClearButton?.SetActive(value.Length > 0);

            if (Input.label != null)
            {
                ApplyLabelVisibilityAndColor(Input.label, s_textColor);
                if (string.IsNullOrEmpty(value) && !Input.isSelected)
                    Input.label.text = Input.defaultText ?? "";
                Input.label.MarkAsChanged();
            }

            SyncPlaceholderFontSize();
        }

        private static void CreateBackground(GameObject clone, Component searchRoot, UISprite hint)
        {
            // the atlas is the same for every box, so only the first box pays for the search
            var source = s_atlas != null ? null : FindBackgroundSource(searchRoot, hint);
            if (source != null)
            {
                s_atlas = source.atlas;
                s_spriteName = source.spriteName;
                s_spriteType = source.type;
            }

            if (s_atlas == null)
            {
                // last resort so the box is still visible if no atlas sprite was found
                SearchEverythingMod.Warn("search box: no vanilla list-row sprite found, falling back to a flat fill");
                var go = new GameObject("SearchBg");
                go.transform.SetParent(clone.transform, false);
                go.layer = clone.layer;
                go.transform.localPosition = Vector3.zero;
                go.transform.localScale = Vector3.one;
                var texture = go.AddComponent<UITexture>();
                texture.pivot = UIWidget.Pivot.Center;
                texture.mainTexture = Texture2D.whiteTexture;
                texture.color = s_boxColor;
                texture.width = Width;
                texture.height = Height;
                texture.depth = 499;
                texture.MarkAsChanged();
                return;
            }

            var bgGo = new GameObject("SearchBg");
            bgGo.transform.SetParent(clone.transform, false);
            bgGo.layer = clone.layer;
            bgGo.transform.localPosition = Vector3.zero;
            bgGo.transform.localScale = Vector3.one;

            var sprite = bgGo.AddComponent<UISprite>();
            sprite.pivot = UIWidget.Pivot.Center;
            sprite.atlas = s_atlas;
            sprite.spriteName = s_spriteName;
            sprite.type = s_spriteType;
            sprite.alpha = 1f;
            sprite.color = s_boxColor;
            sprite.width = Width;
            sprite.height = Height;
            sprite.depth = 499;
            sprite.MarkAsChanged();
        }

        // prefer the exact CraftingSearch source (BG under BlueprintListPrefab) so every menu uses the same sprite
        private static UISprite FindBackgroundSource(Component searchRoot, UISprite hint)
        {
            var match = FindBlueprintRowBackground(searchRoot);
            if (match != null)
                return match;

            foreach (var sprite in Resources.FindObjectsOfTypeAll<UISprite>())
            {
                if (IsBlueprintRowBackground(sprite))
                    return sprite;
            }

            if (IsUsable(hint))
                return hint;

            if (searchRoot != null)
            {
                foreach (var sprite in searchRoot.GetComponentsInChildren<UISprite>(true))
                {
                    if (IsNamedBackground(sprite))
                        return sprite;
                }
                foreach (var sprite in searchRoot.GetComponentsInChildren<UISprite>(true))
                {
                    if (IsUsable(sprite))
                        return sprite;
                }
            }

            return null;
        }

        private static UISprite FindBlueprintRowBackground(Component root)
        {
            if (root == null)
                return null;
            foreach (var sprite in root.GetComponentsInChildren<UISprite>(true))
            {
                if (IsBlueprintRowBackground(sprite))
                    return sprite;
            }
            return null;
        }

        private static bool IsBlueprintRowBackground(UISprite sprite) =>
            IsNamedBackground(sprite) &&
            sprite.transform.parent != null &&
            sprite.transform.parent.name.Contains("BlueprintListPrefab", System.StringComparison.OrdinalIgnoreCase);

        private static bool IsNamedBackground(UISprite sprite) =>
            IsUsable(sprite) && sprite.gameObject.name.Equals("BG", System.StringComparison.OrdinalIgnoreCase);

        private static bool IsUsable(UISprite sprite) =>
            sprite != null && sprite.atlas != null && !string.IsNullOrEmpty(sprite.spriteName);

        private static GameObject CreateClearButton(GameObject clone, UILabel fontSource, System.Action onClear)
        {
            var go = new GameObject("ClearButton");
            go.transform.SetParent(clone.transform, false);
            go.layer = clone.layer;
            go.transform.localPosition = new Vector3(177f, 0f, -3f);
            go.transform.localScale = Vector3.one;

            var clearLabel = CreateClonedOrNewLabel("ClearLabel", go.transform, fontSource);
            ApplyLabelVisibilityAndColor(clearLabel, s_clearColor);
            clearLabel.pivot = UIWidget.Pivot.Center;
            clearLabel.alignment = NGUIText.Alignment.Center;
            clearLabel.overflowMethod = UILabel.Overflow.ResizeFreely;
            clearLabel.maxLineCount = 1;
            clearLabel.fontSize = TypedFontSize;
            clearLabel.width = 24;
            clearLabel.height = 24;
            clearLabel.depth = 505;
            clearLabel.transform.localScale = Vector3.one;
            clearLabel.transform.localPosition = Vector3.zero;
            clearLabel.SetAnchor((Transform)null);
            clearLabel.text = "X";
            clearLabel.MarkAsChanged();

            var clearCollider = go.GetComponent<BoxCollider>() ?? go.AddComponent<BoxCollider>();
            clearCollider.size = new Vector3(26f, 26f, 1f);
            clearCollider.center = Vector3.zero;
            clearCollider.enabled = true;

            var listener = go.GetComponent<UIEventListener>() ?? go.AddComponent<UIEventListener>();
            listener.onClick = DelegateSupport.ConvertDelegate<UIEventListener.VoidDelegate>(
                new System.Action<GameObject>((_) => onClear?.Invoke()));

            go.SetActive(false);
            return go;
        }

        private static UILabel CreateClonedOrNewLabel(string name, Transform parent, UILabel sourceLabel)
        {
            UILabel created = null;

            if (sourceLabel != null)
            {
                var go = Object.Instantiate(sourceLabel.gameObject, parent);
                go.name = name;
                SetLayerRecursively(go, parent.gameObject.layer);
                StripNonUiMonoBehaviours(go, nameof(UILabel));
                created = go.GetComponent<UILabel>();
            }

            if (created == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.layer = parent.gameObject.layer;
                created = go.AddComponent<UILabel>();
            }

            return created;
        }

        private static UILabel FindFontSource(Component searchRoot)
        {
            if (searchRoot != null)
            {
                foreach (var label in searchRoot.GetComponentsInChildren<UILabel>(true))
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

        private static bool HasFont(UILabel label) =>
            label != null && (label.bitmapFont != null || label.trueTypeFont != null);

        private static UIInput FindTemplateInput()
        {
            var inputs = Resources.FindObjectsOfTypeAll<UIInput>();
            UIInput fallback = null;

            for (int i = 0; i < inputs.Length; i++)
            {
                var input = inputs[i];
                if (input == null || IsOurInput(input))
                    continue;

                if (input.label != null && HasFont(input.label))
                {
                    fallback ??= input;
                    string rootName = input.transform.root != null ? input.transform.root.name : "null";
                    if (rootName.Contains("Custom") || input.name.Contains("Input") || input.name.Contains("Code"))
                        return input;
                }
            }

            return fallback;
        }

        private static bool IsOurInput(UIInput input) =>
            input.name.StartsWith("SearchEverything") ||
            input.name == "CraftingSearchInput" ||
            input.name == "ModSettingsSearchInput";

        private static void StripNonUiMonoBehaviours(GameObject root, params string[] allowedTypeNames)
        {
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null)
                    continue;

                string typeName = behaviour.GetIl2CppType().Name;
                bool allowed = false;
                for (int i = 0; i < allowedTypeNames.Length; i++)
                {
                    if (typeName == allowedTypeNames[i])
                    {
                        allowed = true;
                        break;
                    }
                }

                if (!allowed)
                    Object.Destroy(behaviour);
            }
        }

        private static void DestroyExistingWidgets<T>(GameObject root) where T : Component
        {
            foreach (var comp in root.GetComponentsInChildren<T>(true))
            {
                if (comp != null)
                    Object.Destroy(comp.gameObject == root ? (Object)comp : comp.gameObject);
            }
        }

        private static void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            int childCount = obj.transform.childCount;
            for (int i = 0; i < childCount; i++)
            {
                var child = obj.transform.GetChild(i);
                if (child != null)
                    SetLayerRecursively(child.gameObject, layer);
            }
        }

        private static void ApplyLabelVisibilityAndColor(UILabel label, Color color)
        {
            if (label == null)
                return;
            label.gameObject.SetActive(true);
            label.enabled = true;
            label.alpha = 1f;
            label.color = color;
        }
    }
}
