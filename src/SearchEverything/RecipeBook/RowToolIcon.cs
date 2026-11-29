using Il2Cpp;
using Il2CppTLD.Cooking;
using UnityEngine;

namespace SearchEverything.RecipeBook
{
    // In the ALL list each row gets the pot / skillet / no tool icon of the tab the recipe belongs to,
    // since the recipe details never say which tool it needs. Rows are recycled, so this runs on every SetCookable.
    internal static class RowToolIcon
    {
        private const string Name = "SearchEverything_ToolIcon";
        private const int NameRoom = 48;
        private static readonly System.Collections.Generic.Dictionary<int, int> s_nameWidths = new();

        internal static void Update(CookableListItem row, CookableItem item)
        {
            // sits just left of the skill level diamond, which is always shown
            var anchor = row.m_SkillLevelNumber.transform;
            var existing = anchor.parent.Find(Name);
            UISprite icon = existing != null ? existing.GetComponent<UISprite>() : null;

            var source = AllTab.IsSelected() ? AllTab.TabIconFor(item) : null;

            // in ALL the name gives up room for the icon and wraps sooner; other tabs get the original width back
            var name = row.m_ItemName;
            int id = name.GetInstanceID();
            if (!s_nameWidths.TryGetValue(id, out int width))
                s_nameWidths[id] = width = name.width;
            name.width = source != null ? width - NameRoom : width;
            if (source == null)
            {
                if (icon != null)
                    icon.gameObject.SetActive(false);
                return;
            }

            if (icon == null)
                icon = Create(row, anchor);

            icon.atlas = source.atlas;
            icon.spriteName = source.spriteName;
            icon.gameObject.SetActive(true);
        }

        private static UISprite Create(CookableListItem row, Transform anchor)
        {
            var go = new GameObject(Name);
            go.layer = anchor.gameObject.layer;
            go.transform.SetParent(anchor.parent, false);
            go.transform.localPosition = anchor.localPosition - new Vector3(38f, 0f, 0f);

            var icon = go.AddComponent<UISprite>();
            icon.width = 34;
            icon.height = 34;
            icon.depth = row.m_ItemName.depth + 1;
            icon.color = row.m_ItemName.color;
            return icon;
        }
    }
}
