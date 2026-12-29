using System;
using System.Reflection;
using HarmonyLib;
using SandboxOptionsFramework;

namespace ExampleMod
{
    public sealed class ExampleMod : IModApi
    {
        private const string ModId = "ExampleMod";
        private static Harmony harmony;

        public void InitMod(Mod modInstance)
        {
            try
            {
                Log.Out("[ExampleMod] InitMod started.");
                harmony = new Harmony("com.examplemod.sandboxoptionstest");
                harmony.PatchAll(Assembly.GetExecutingAssembly());
                Log.Out("[ExampleMod] Harmony patches applied.");
            }
            catch (Exception ex)
            {
                Log.Error("[ExampleMod] Initialization failed: " + ex);
            }
        }

        // The framework always returns strings. This mod converts "true"/"false"
        // to bool itself to demonstrate the intended usage.
        public static bool FeatureEnabled
        {
            get
            {
                string value = ModSandboxOptionStore.GetString(
                    ModId, "EnableFeature", "true");

                bool parsed;
                return Boolean.TryParse(value, out parsed) && parsed;
            }
        }

        public static string TestMode
        {
            get
            {
                return ModSandboxOptionStore.GetString(
                    ModId, "TestMode", "Standard");
            }
        }

        [HarmonyPatch]
        private static class PlayerUpdatePatch
        {
            private static bool valuesLogged;

            private static MethodBase TargetMethod()
            {
                Type playerType = AccessTools.TypeByName("EntityPlayerLocal");
                if (playerType == null)
                {
                    Log.Error("[ExampleMod] Could not find EntityPlayerLocal for option read test.");
                    return null;
                }

                MethodBase method = AccessTools.Method(playerType, "Update");
                if (method == null)
                    Log.Error("[ExampleMod] Could not find EntityPlayerLocal.Update.");

                return method;
            }

            [HarmonyPostfix]
            private static void Postfix(object __instance)
            {
                if (valuesLogged || __instance == null)
                    return;

                Log.Out("[ExampleMod] Successfully read Sandbox Options: " +
                    "EnableFeature=" + FeatureEnabled + ", TestMode=" + TestMode);

                valuesLogged = true;
            }
        }
    }
}
