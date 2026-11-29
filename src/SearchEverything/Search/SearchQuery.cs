using System.Collections.Generic;
using Il2Cpp;
using Il2CppTLD.Gear;

namespace SearchEverything
{
    // Same parse and match rules as CraftingSearch, shared so every menu behaves the same.
    // A prefix picks the field; the rest of the query is one case-insensitive substring.
    internal enum SearchMode
    {
        Both,
        NameOnly,
        IngredientOnly
    }

    internal readonly struct SearchQuery
    {
        // longer prefixes first isn't required here: none is a prefix of another
        private static readonly string[] s_ingredientPrefixes =
        [
            "ingredient:",
            "ingredient!",
            "ingredient/",
            "ingredient\\",
            "ing:",
            "ing!",
            "ing/",
            "ing\\"
        ];

        private static readonly string[] s_namePrefixes =
        [
            "name:",
            "name!",
            "name/",
            "name\\"
        ];

        internal SearchMode Mode { get; }
        internal string Term { get; }
        internal bool IsEmpty => string.IsNullOrEmpty(Term);

        private SearchQuery(SearchMode mode, string term)
        {
            Mode = mode;
            Term = term ?? "";
        }

        internal static SearchQuery Parse(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return new SearchQuery(SearchMode.Both, "");

            string trimmed = raw.Trim();

            foreach (string prefix in s_ingredientPrefixes)
            {
                if (trimmed.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                    return new SearchQuery(SearchMode.IngredientOnly, trimmed.Substring(prefix.Length).Trim());
            }

            foreach (string prefix in s_namePrefixes)
            {
                if (trimmed.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                    return new SearchQuery(SearchMode.NameOnly, trimmed.Substring(prefix.Length).Trim());
            }

            return new SearchQuery(SearchMode.Both, trimmed);
        }

        internal bool Hits(string text) =>
            !IsEmpty &&
            !string.IsNullOrEmpty(text) &&
            text.Contains(Term, System.StringComparison.OrdinalIgnoreCase);

        // extras is for unprefixed matches that aren't name or ingredients, such as a blueprint's source mod
        internal bool Matches(bool nameHits, bool ingredientHits, bool extraHits = false)
        {
            if (IsEmpty)
                return true;
            if (Mode == SearchMode.NameOnly)
                return nameHits;
            if (Mode == SearchMode.IngredientOnly)
                return ingredientHits;
            return nameHits || ingredientHits || extraHits;
        }

        // displayed / localized ingredient names only; asset names are left out, as in CraftingSearch
        internal static void AddBlueprintIngredients(BlueprintData blueprint, List<string> dest)
        {
            if (blueprint == null || dest == null)
                return;

            var gear = blueprint.m_RequiredGear;
            if (gear != null)
            {
                for (int i = 0; i < gear.Length; i++)
                {
                    var item = gear[i] != null ? gear[i].m_Item : null;
                    if (item != null)
                        AddUnique(dest, item.DisplayName);
                }
            }

            var powders = blueprint.m_RequiredPowder;
            if (powders != null)
            {
                for (int i = 0; i < powders.Length; i++)
                {
                    if (powders[i] != null)
                        AddUnique(dest, TextOf(powders[i].m_Powder != null ? powders[i].m_Powder.PowderName : null));
                }
            }

            var liquids = blueprint.m_RequiredLiquid;
            if (liquids != null)
            {
                for (int i = 0; i < liquids.Length; i++)
                {
                    if (liquids[i] != null)
                        AddUnique(dest, TextOf(liquids[i].m_Liquid != null ? liquids[i].m_Liquid.LiquidName : null));
                }
            }
        }

        internal static void AddUnique(List<string> dest, string name)
        {
            if (!string.IsNullOrEmpty(name) && !dest.Contains(name))
                dest.Add(name);
        }

        internal static string TextOf(LocalizedString loc)
        {
            if (loc == null || !loc.IsSet())
                return null;
            try { return loc.Text(); }
            catch { return null; }
        }
    }
}
