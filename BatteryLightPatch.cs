using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection.Emit;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
using Assets.Scripts.Objects.Pipes;
using Assets.Scripts.Objects.Structures;
using HarmonyLib;
using JetBrains.Annotations;

namespace BatteryLight.Scripts
{
    [HarmonyPatch(typeof(Prefab))]
    public static class PrefabPatch
    {
        [HarmonyPatch("LoadAll")]
        [HarmonyPrefix]
        [UsedImplicitly]
        private static void WallLightBatteryAddStorageInteractable()
        {
            var shortfallLastTickInteractable = new Interactable();
            shortfallLastTickInteractable.Action = InteractableType.Button17;
            shortfallLastTickInteractable.JoinInProgressSync = true;
            shortfallLastTickInteractable.ActionName = "ShortfallLastTick";

            var shortfallTwoTickInteractable = new Interactable();
            shortfallTwoTickInteractable.Action = InteractableType.Button16;
            shortfallTwoTickInteractable.JoinInProgressSync = true;
            shortfallTwoTickInteractable.ActionName = "ShortfallTwoTickAgo";

            try
            {
                Thing wallLightBatteryPrefab = null;
                foreach (var thing in WorldManager.Instance.SourcePrefabs.Where(t => t != null))
                {
                    if (thing.PrefabName == "StructureWallLightBattery")
                        wallLightBatteryPrefab = thing;
                }

                shortfallLastTickInteractable.Parent = wallLightBatteryPrefab;
                shortfallTwoTickInteractable.Parent = wallLightBatteryPrefab;
                if (wallLightBatteryPrefab == null)
                {
                    BatteryLightPlugin.Instance.Log("Error: StructureWallLightBattery Prefab is null. This is going to break some code later!");
                    return;
                }

                wallLightBatteryPrefab.Interactables.Add(shortfallLastTickInteractable);
                wallLightBatteryPrefab.Interactables.Add(shortfallTwoTickInteractable);
                BatteryLightPlugin.Instance.Log("Added Shortfall Tracking Interactables to StructureWallLightBattery");
            }
            catch (ArgumentNullException)
            {
                BatteryLightPlugin.Instance.Log("Unable to find StructureWallLightBattery Prefab in WorldManager Source Prefabs list");
            }
        }
    }

    [HarmonyPatch(typeof(WallLightBattery))]
    [SuppressMessage("ReSharper", "InconsistentNaming")]
    public static class WallLightBatteryPatch
    {
        [HarmonyPatch("OnPowerTick")]
        [HarmonyTranspiler]
        [UsedImplicitly]
        private static IEnumerable<CodeInstruction> OnPowerTickTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            return new CodeMatcher(instructions).MatchForward(false,
                    new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Device), "OnPowerTick")))
                .Advance(1)
                .InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0))
                .InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0))
                .InsertAndAdvance(new CodeInstruction(OpCodes.Call, AccessTools.PropertyGetter(typeof(WallLightBattery), "WasPoweredByCableLastTick")))
                .InsertAndAdvance(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(WallLightBatteryPatch), nameof(PatchedCheckPowerState))))
                .MatchForward(false, new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(WallLightBattery), "CheckPowerState")))
                .RemoveInstructions(2)
                .InstructionEnumeration().ToList();
        }

        private static void PatchedCheckPowerState(WallLightBattery __instance, bool wasPoweredByCableLastTick)
        {
            if (!__instance.BatterySlot.Contains<BatteryCell>(out _))
                return;

            Interactable shortfallLastTickInteractable;
            try
            {
                shortfallLastTickInteractable = __instance.Interactables.First(i => i.Action == InteractableType.Button17);
            }
            catch (ArgumentNullException)
            {
                BatteryLightPlugin.Instance.Log("Error fetching ShortfallLastTick storage interactable: predicate was null");
                return;
            }
            catch (InvalidOperationException)
            {
                // Prefab does not have interactable, should add ourselves
                shortfallLastTickInteractable = new Interactable();
                shortfallLastTickInteractable.Action = InteractableType.Button17;
                shortfallLastTickInteractable.JoinInProgressSync = true;
                shortfallLastTickInteractable.ActionName = "ShortfallLastTick";
                shortfallLastTickInteractable.Parent = __instance;
                __instance.Interactables.Add(shortfallLastTickInteractable);
            }

            Interactable shortfallTwoTickAgoInteractable;
            try
            {
                shortfallTwoTickAgoInteractable = __instance.Interactables.First(i => i.Action == InteractableType.Button16);
            }
            catch (ArgumentNullException)
            {
                BatteryLightPlugin.Instance.Log("Error fetching shortfallTwoTickAgo storage interactable: predicate was null");
                return;
            }
            catch (InvalidOperationException)
            {
                // Prefab does not have interactable, should add ourselves
                shortfallTwoTickAgoInteractable = new Interactable();
                shortfallTwoTickAgoInteractable.Action = InteractableType.Button16;
                shortfallTwoTickAgoInteractable.JoinInProgressSync = true;
                shortfallTwoTickAgoInteractable.ActionName = "ShortfallTwoTickAgo";
                shortfallTwoTickAgoInteractable.Parent = __instance;
                __instance.Interactables.Add(shortfallTwoTickAgoInteractable);
            }

            var shortfallLastTick = shortfallLastTickInteractable.State > 0;
            var shortfallTwoTickAgo = shortfallTwoTickAgoInteractable.State > 0;
            var hasCable = __instance.PowerCableNetwork != null;
            var shortFall = hasCable && __instance.PowerCableNetwork.RequiredLoad > __instance.PowerCableNetwork.PotentialLoad;

            if (__instance.OnOff && wasPoweredByCableLastTick && hasCable && !shortFall && !shortfallLastTick && !shortfallTwoTickAgo)
                OnServer.Interact(__instance.InteractOnOff, 0, true);
            else if (!__instance.OnOff && !wasPoweredByCableLastTick && (shortFall || shortfallLastTick || shortfallTwoTickAgo || __instance.PowerCableNetwork == null))
                OnServer.Interact(__instance.InteractOnOff, 1, true);

            shortfallTwoTickAgoInteractable.State = shortfallLastTick ? 1 : 0;
            shortfallLastTickInteractable.State = shortFall ? 1 : 0;
        }
    }
}