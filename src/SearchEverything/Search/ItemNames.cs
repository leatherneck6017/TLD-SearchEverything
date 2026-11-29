using Il2Cpp;

namespace SearchEverything
{
    // Plain name matching for backpack and container lists. Prefixes are not used here.
    internal static class ItemNames
    {
        internal static bool Matches(InventoryGridDataItem item, string term)
        {
            if (item == null || string.IsNullOrEmpty(term))
                return true;

            try
            {
                if (Hits(item.DisplayName, term))
                    return true;
            }
            catch (System.Exception ex)
            {
                SearchEverythingMod.Debug("item display name lookup failed: " + ex.Message);
            }

            // asset name is only a fallback when the displayed name didn't match
            try
            {
                if (item.m_GearItem != null && Hits(item.m_GearItem.name, term))
                    return true;
                if (item.m_DecorationItem != null && Hits(item.m_DecorationItem.name, term))
                    return true;
            }
            catch (System.Exception ex)
            {
                SearchEverythingMod.Debug("item asset name lookup failed: " + ex.Message);
            }

            return false;
        }

        internal static void FilterList(Il2CppSystem.Collections.Generic.List<InventoryGridDataItem> list, string term)
        {
            if (list == null || string.IsNullOrEmpty(term))
                return;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (!Matches(list[i], term))
                    list.RemoveAt(i);
            }
        }

        internal static bool Hits(string text, string term) =>
            !string.IsNullOrEmpty(text) &&
            !string.IsNullOrEmpty(term) &&
            text.Contains(term, System.StringComparison.OrdinalIgnoreCase);
    }
}
