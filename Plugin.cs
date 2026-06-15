using System;
using System.Collections;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace RhythmicRepairs
{
    [BepInPlugin(ModGuid, ModName, ModVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string ModGuid = "petri.valheim.rhythmicrepairs";
        public const string ModName = "Rhythmic Repairs";
        public const string ModVersion = "1.0.0";


        internal static Plugin Instance { get; private set; }
        internal enum RepairTriggerMode
        {
            OnClick,
            OnOpen,
            Both
        }

        internal static ConfigEntry<bool> EnableMod;
        internal static ConfigEntry<RepairTriggerMode> RepairTrigger;
        internal static ConfigEntry<float> RepairDelaySeconds;
        internal static ConfigEntry<int> MaxRepairsPerClick;
        internal static ConfigEntry<bool> DebugLogging;

        private static MethodInfo haveRepairableItemsMethod;
        private static MethodInfo repairOneItemMethod;

        private Harmony harmony;
        private Coroutine repairRoutine;

        internal static bool IsVanillaRepairCallInProgress { get; private set; }

        internal static bool IsRepairSequenceRunning
        {
            get
            {
                return Instance != null && Instance.repairRoutine != null;
            }
        }

        private void Awake()
        {
            Instance = this;

            EnableMod = Config.Bind(
                "General",
                "EnableMod",
                true,
                "Enable or disable the mod."
            );

            RepairTrigger = Config.Bind(
                "Repair",
                "RepairTrigger",
                RepairTriggerMode.OnClick,
                "Controls when repair-all is triggered."
            );

            RepairDelaySeconds = Config.Bind(
                "Repair",
                "RepairDelaySeconds",
                0.12f,
                "Delay in seconds between each repaired item. Higher values preserve a clearer repair rhythm."
            );

            MaxRepairsPerClick = Config.Bind(
                "Repair",
                "MaxRepairsPerClick",
                100,
                "Safety limit for how many items can be repaired from one repair action."
            );

            DebugLogging = Config.Bind(
                "Debug",
                "DebugLogging",
                false,
                "Enable debug logging."
            );

            haveRepairableItemsMethod = AccessTools.Method(typeof(InventoryGui), "HaveRepairableItems");
            repairOneItemMethod = AccessTools.Method(typeof(InventoryGui), "RepairOneItem");

            if (haveRepairableItemsMethod == null)
            {
                Logger.LogWarning("Rhythmic Repairs: could not find InventoryGui.HaveRepairableItems.");
            }

            if (repairOneItemMethod == null)
            {
                Logger.LogWarning("Rhythmic Repairs: could not find InventoryGui.RepairOneItem.");
            }

            harmony = new Harmony(ModGuid);
            harmony.PatchAll();

            Logger.LogInfo($"{ModName} {ModVersion} loaded.");
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();

            if (Instance == this)
            {
                Instance = null;
            }
        }

        internal void StartRepairSequence(InventoryGui inventoryGui)
        {
            if (inventoryGui == null)
            {
                return;
            }

            if (repairRoutine != null)
            {
                DebugLog("Repair sequence already running.");
                return;
            }

            repairRoutine = StartCoroutine(RepairAllRoutine(inventoryGui));
        }

        private IEnumerator RepairAllRoutine(InventoryGui inventoryGui)
        {
            int repairedCount = 0;
            int maxRepairs = Mathf.Max(1, MaxRepairsPerClick.Value);

            DebugLog("Repair sequence started.");

            while (
                EnableMod.Value &&
                inventoryGui != null &&
                repairedCount < maxRepairs &&
                HaveRepairableItems(inventoryGui)
            )
            {
                bool repairCallSucceeded = InvokeVanillaRepairOneItem(inventoryGui);

                if (!repairCallSucceeded)
                {
                    break;
                }

                repairedCount++;

                float delay = Mathf.Max(0f, RepairDelaySeconds.Value);

                if (delay > 0f)
                {
                    yield return new WaitForSeconds(delay);
                }
                else
                {
                    yield return null;
                }
            }

            if (repairedCount >= maxRepairs)
            {
                Logger.LogWarning($"Rhythmic Repairs: stopped after safety limit of {maxRepairs} repair(s).");
            }

            DebugLog($"Repair sequence finished. Repaired {repairedCount} item(s).");

            repairRoutine = null;
        }

        private static bool HaveRepairableItems(InventoryGui inventoryGui)
        {
            if (inventoryGui == null || haveRepairableItemsMethod == null)
            {
                return false;
            }

            try
            {
                return (bool)haveRepairableItemsMethod.Invoke(inventoryGui, null);
            }
            catch (Exception exception)
            {
                Instance?.Logger.LogError($"Rhythmic Repairs: HaveRepairableItems failed: {exception}");
                return false;
            }
        }

        private static bool InvokeVanillaRepairOneItem(InventoryGui inventoryGui)
        {
            if (inventoryGui == null || repairOneItemMethod == null)
            {
                return false;
            }

            try
            {
                IsVanillaRepairCallInProgress = true;
                repairOneItemMethod.Invoke(inventoryGui, null);
                return true;
            }
            catch (Exception exception)
            {
                Instance?.Logger.LogError($"Rhythmic Repairs: RepairOneItem failed: {exception}");
                return false;
            }
            finally
            {
                IsVanillaRepairCallInProgress = false;
            }
        }

        internal void TryStartAutoRepairOnStationOpen(InventoryGui inventoryGui)
        {
            if (inventoryGui == null)
            {
                return;
            }

            if (!EnableMod.Value)
            {
                return;
            }

            if (!ShouldRepairOnOpen())
            {
                return;
            }

            if (IsVanillaRepairCallInProgress)
            {
                return;
            }

            if (IsRepairSequenceRunning)
            {
                return;
            }

            if (!HaveRepairableItems(inventoryGui))
            {
                return;
            }

            DebugLog("Auto repair trigger detected from station UI.");
            StartRepairSequence(inventoryGui);
        }

        internal static void DebugLog(string message)
        {
            if (DebugLogging?.Value == true)
            {
                Instance?.Logger.LogInfo($"Rhythmic Repairs: {message}");
            }
        }

        internal static bool ShouldRepairOnClick()
        {
            return RepairTrigger.Value == RepairTriggerMode.OnClick ||
                   RepairTrigger.Value == RepairTriggerMode.Both;
        }

        internal static bool ShouldRepairOnOpen()
        {
            return RepairTrigger.Value == RepairTriggerMode.OnOpen ||
                   RepairTrigger.Value == RepairTriggerMode.Both;
        }
    }
}