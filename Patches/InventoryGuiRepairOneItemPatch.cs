using HarmonyLib;

namespace RhythmicRepairs.Patches
{
    [HarmonyPatch(typeof(InventoryGui), "RepairOneItem")]
    public static class InventoryGuiRepairOneItemPatch
    {
        private static bool Prefix(InventoryGui __instance)
        {
            if (Plugin.Instance == null)
            {
                return true;
            }

            if (!Plugin.EnableMod.Value)
            {
                return true;
            }

            if (!Plugin.RepairAllOnClick.Value)
            {
                return true;
            }

            if (Plugin.IsVanillaRepairCallInProgress)
            {
                return true;
            }

            if (Plugin.IsRepairSequenceRunning)
            {
                Plugin.DebugLog("Ignored repair click because repair sequence is already running.");
                return false;
            }

            Plugin.Instance.StartRepairSequence(__instance);

            return false;
        }
    }
}