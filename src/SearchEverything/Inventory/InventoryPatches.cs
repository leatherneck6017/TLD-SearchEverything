using HarmonyLib;
using Il2Cpp;

namespace SearchEverything.Inventory
{
    [HarmonyPatch(typeof(Panel_Inventory), nameof(Panel_Inventory.Enable), typeof(bool), typeof(bool))]
    internal static class Panel_Inventory_Enable
    {
        private static bool Prefix(Panel_Inventory __instance, bool enable, bool resetFilter)
        {
            Patcher.EnsureInventory();
            if (!enable && BackpackSearch.HoldOpen())
                return false;
            if (enable)
                BackpackSearch.Prepare(__instance, keepQuery: !resetFilter);
            return true;
        }

        private static void Postfix(Panel_Inventory __instance, bool enable, bool resetFilter)
        {
            if (enable)
                BackpackSearch.Open(__instance, keepQuery: !resetFilter);
            else
                BackpackSearch.Close();
        }
    }

    [HarmonyPatch(typeof(Panel_Inventory), nameof(Panel_Inventory.Enable), typeof(bool))]
    internal static class Panel_Inventory_EnableSimple
    {
        private static bool Prefix(Panel_Inventory __instance, bool enable)
        {
            Patcher.EnsureInventory();
            if (!enable && BackpackSearch.HoldOpen())
                return false;
            if (enable)
                BackpackSearch.Prepare(__instance);
            return true;
        }

        private static void Postfix(Panel_Inventory __instance, bool enable)
        {
            if (enable)
                BackpackSearch.Open(__instance);
            else
                BackpackSearch.Close();
        }
    }

    [HarmonyPatch(typeof(Panel_Inventory), "Update")]
    internal static class Panel_Inventory_Update
    {
        private static void Prefix(Panel_Inventory __instance) => BackpackSearch.Tick(__instance);
    }

    [HarmonyPatch(typeof(Panel_Inventory), nameof(Panel_Inventory.UpdateFilteredInventoryList))]
    internal static class Panel_Inventory_UpdateFilteredInventoryList
    {
        private static void Postfix(Panel_Inventory __instance) => BackpackSearch.Apply(__instance);
    }

    [HarmonyPatch(typeof(Panel_Container), nameof(Panel_Container.Enable), typeof(bool), typeof(bool), typeof(Il2CppSystem.Action))]
    internal static class Panel_Container_EnableDetailed
    {
        private static bool Prefix(Panel_Container __instance, bool enable)
        {
            Patcher.EnsureContainer();
            if (!enable && ContainerSearch.HoldOpen())
                return false;
            if (enable)
                ContainerSearch.Prepare(__instance);
            return true;
        }

        private static void Postfix(Panel_Container __instance, bool enable)
        {
            if (enable)
                ContainerSearch.Open(__instance);
            else
                ContainerSearch.Close();
        }
    }

    [HarmonyPatch(typeof(Panel_Container), nameof(Panel_Container.Enable), typeof(bool))]
    internal static class Panel_Container_Enable
    {
        private static bool Prefix(Panel_Container __instance, bool enable)
        {
            Patcher.EnsureContainer();
            if (!enable && ContainerSearch.HoldOpen())
                return false;
            if (enable)
                ContainerSearch.Prepare(__instance);
            return true;
        }

        private static void Postfix(Panel_Container __instance, bool enable)
        {
            if (enable)
                ContainerSearch.Open(__instance);
            else
                ContainerSearch.Close();
        }
    }

    [HarmonyPatch(typeof(Panel_Container), "Update")]
    internal static class Panel_Container_Update
    {
        private static void Prefix(Panel_Container __instance) => ContainerSearch.Tick(__instance);
    }

    [HarmonyPatch(typeof(Panel_Container), nameof(Panel_Container.UpdateFilteredInventoryList))]
    internal static class Panel_Container_UpdateFilteredInventoryList
    {
        private static void Postfix(Panel_Container __instance) => ContainerSearch.ApplyInventory(__instance);
    }

    [HarmonyPatch(typeof(Panel_Container), nameof(Panel_Container.UpdateFilteredContainerList))]
    internal static class Panel_Container_UpdateFilteredContainerList
    {
        private static void Postfix(Panel_Container __instance) => ContainerSearch.ApplyContainer(__instance);
    }
}
