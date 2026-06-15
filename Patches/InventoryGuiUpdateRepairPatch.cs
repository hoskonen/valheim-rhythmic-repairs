using HarmonyLib;

namespace RhythmicRepairs.Patches
{
    [HarmonyPatch(typeof(InventoryGui), "UpdateRepair")]
    public static class InventoryGuiUpdateRepairPatch
    {
        private static void Postfix(InventoryGui __instance)
        {
            if (Plugin.Instance == null)
            {
                return;
            }

            Plugin.Instance.TryStartAutoRepairOnStationOpen(__instance);
        }
    }
}