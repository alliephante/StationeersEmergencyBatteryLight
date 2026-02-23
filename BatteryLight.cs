using System;
using Assets.Scripts;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace BatteryLight.Scripts
{
    [BepInPlugin("net.alliephante.stationeers.BatteryBackupLight.Scripts", "Battery Backup Light", "1.0.0")]
    public class BatteryLightPlugin : BaseUnityPlugin
    {
        public static BatteryLightPlugin Instance;

        private void Awake()
        {
            Instance = this;
            try
            {
                Log("Loading Patches for Battery Backup Light");
                var harmony = new Harmony("net.alliephante.stationeers.BatteryBackupLight.Scripts");
                harmony.PatchAll();
                Log("Patches loaded!");
            }
            catch (Exception e)
            {
                LogError("Patch Failed");
                LogError(e.ToString());
            }
        }

        public void Log(string line)
        {
            ConsoleWindow.PrintAction("[BatteryBackupLight]: " + line);
            Debug.Log("[BatteryBackupLight]: " + line);

        }

        public void LogError(string line)
        {
            ConsoleWindow.PrintError("[BatteryBackupLight]: " + line, false);
            Debug.Log("[BatteryBackupLight]: " + line);
        }
    }
}