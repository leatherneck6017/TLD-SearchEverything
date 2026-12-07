using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace SearchEverything
{
    // Open, close, focus and typing refresh for one search box on a game panel.
    internal sealed class PanelSearch
    {
        private readonly string s_objectName;
        private readonly string s_placeholder;
        private readonly string s_logName;
        private readonly System.Action s_onRefresh;

        private bool s_refreshQueued;
        private bool s_wasTyping;
        private bool s_closeHeld;

        internal SearchBox Box { get; private set; }
        internal string Query { get; private set; } = "";
        internal bool IsTyping => Box != null && Box.IsTyping;
        internal bool HasQuery => !string.IsNullOrEmpty(Query);

        internal PanelSearch(string objectName, string placeholder, string logName, System.Action onRefresh)
        {
            s_objectName = objectName;
            s_placeholder = placeholder;
            s_logName = logName;
            s_onRefresh = onRefresh;
        }

        // runs before Enable(true), so the first list the game builds already sees this search
        internal void Prepare(bool visible, string preserved = null)
        {
            if (Box != null)
            {
                Box.Unfocus();
                Box.SetText(preserved ?? "");
                Box.Root.SetActive(visible);
            }
            Query = preserved ?? "";
        }

        internal void Open(Transform parent, Component searchRoot, UISprite backgroundHint, System.Action place, string preserved = null)
        {
            if (parent == null)
            {
                SearchEverythingMod.Warn(s_logName + ": no parent for the search box");
                return;
            }

            if (Box == null || Box.Root == null || Box.Root.transform.parent != parent)
            {
                Box?.Destroy();
                Box = SearchBox.Create(parent, s_objectName, s_placeholder, searchRoot, backgroundHint, OnTextChanged, OnClearClicked);
            }
            if (Box == null)
                return;

            Box.Root.SetActive(true);
            Box.SetText(preserved ?? "");
            Query = preserved ?? "";
            place?.Invoke();
        }

        // builds the box ahead of the first open and leaves it hidden until Open shows it.
        // true only if it was built this call
        internal bool Prebuild(Transform parent, Component searchRoot, UISprite backgroundHint)
        {
            if (Box != null && Box.Root != null && Box.Root.transform.parent == parent)
                return false;
            Box?.Destroy();
            Box = SearchBox.Create(parent, s_objectName, s_placeholder, searchRoot, backgroundHint, OnTextChanged, OnClearClicked);
            if (Box == null)
                return false;
            Box.Root.SetActive(false);
            return true;
        }

        internal void MaybeAutoFocus(bool enabled)
        {
            if (enabled)
                Box?.RequestFocusNextFrame();
        }

        // returns false when the postfix ran after HoldOpen skipped Enable(false)
        internal bool Close()
        {
            // Harmony still runs the postfix when the prefix skipped Enable(false), and then the panel is still open
            if (s_closeHeld)
            {
                s_closeHeld = false;
                return false;
            }
            if (Box != null)
            {
                Box.Unfocus();
                Box.SetText("");
            }
            Query = "";
            s_wasTyping = false;
            InputLock.Set(false);
            return true;
        }

        // closing the panel while the player is typing would eat Escape/Enter, so keep it open until the box is left
        internal bool HoldOpen()
        {
            if (!IsTyping)
                return false;
            s_closeHeld = true;
            return true;
        }

        internal void OnDestroyed()
        {
            InputLock.Set(false);
            Box?.Detach();
            Box = null;
            Query = "";
            s_wasTyping = false;
            s_closeHeld = false;
        }

        internal void Tick(bool active)
        {
            if (Box == null || !active)
                return;

            Box.SyncPlaceholderFontSize();
            Box.ApplyPendingTabFocus();
            Box.ToggleFocusOnTab();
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
                Box.Unfocus();
                KeyBlock.HoldThisFrame();
            }
        }

        // same path as the X button
        private void Clear()
        {
            Box.SetText("");
            Query = "";
            MelonCoroutines.Start(ClearAndRefocus());
        }

        private void OnTextChanged()
        {
            if (Box == null)
                return;

            Query = Box.Query;

            if (!s_refreshQueued)
            {
                s_refreshQueued = true;
                MelonCoroutines.Start(RefreshNextFrame());
            }
        }

        private void OnClearClicked() => Clear();

        private System.Collections.IEnumerator RefreshNextFrame()
        {
            yield return null;
            s_refreshQueued = false;
            if (Box == null)
                yield break;

            bool wasTyping = IsTyping;
            s_onRefresh?.Invoke();
            if (wasTyping && !IsTyping)
            {
                Box.Focus();
            }
        }

        // clicking X selects the X button and deselects the input, so refresh and focus again once NGUI is done with the click
        private System.Collections.IEnumerator ClearAndRefocus()
        {
            yield return null;
            s_onRefresh?.Invoke();
            yield return null;
            Box?.Focus();
        }
    }
}
