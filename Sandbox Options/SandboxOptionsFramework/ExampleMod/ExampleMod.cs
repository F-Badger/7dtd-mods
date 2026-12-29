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
                Log.Out("[ExampleMod] Current saved values: EnableFeature=" +
                    FeatureEnabled + ", TestMode=" + TestMode);
            }
            catch (Exception ex)
            {
                Log.Error("[ExampleMod] Initialization failed: " + ex);
            }
        }

        public static bool FeatureEnabled
        {
            get { return ModSandboxOptionStore.GetBoolean(ModId, "EnableFeature", true); }
        }

        public static string TestMode
        {
            get { return ModSandboxOptionStore.GetString(ModId, "TestMode", "Standard"); }
        }

        [HarmonyPatch]
        private static class PlayerUpdatePatch
        {
            private static bool notificationShown;
            private static bool lookupWarningShown;

            private static MethodBase TargetMethod()
            {
                Type playerType = AccessTools.TypeByName("EntityPlayerLocal");
                if (playerType == null)
                {
                    Log.Error("[ExampleMod] Could not find EntityPlayerLocal for notification patch.");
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
                if (notificationShown || __instance == null)
                    return;

                bool enabled = FeatureEnabled;
                string mode = TestMode;
                string message = "Example Mod test - Feature: " +
                    (enabled ? "ON" : "OFF") + " | Mode: " + mode;

                Log.Out("[ExampleMod] Player update reached. Read values: " + message);

                try
                {
                    Type gameManagerType = AccessTools.TypeByName("GameManager");
                    if (gameManagerType == null)
                    {
                        if (!lookupWarningShown)
                            Log.Warning("[ExampleMod] GameManager type not found; values were still read: " + message);
                        lookupWarningShown = true;
                        return;
                    }

                    MethodInfo[] methods = gameManagerType.GetMethods(
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

                    MethodInfo tooltipMethod = null;
                    foreach (MethodInfo method in methods)
                    {
                        if (method.Name != "ShowTooltipWithAlert" &&
                            method.Name != "ShowTooltip")
                            continue;

                        ParameterInfo[] parameters = method.GetParameters();
                        if (parameters.Length < 2 || parameters.Length > 3)
                            continue;

                        if (!parameters[0].ParameterType.IsInstanceOfType(__instance) ||
                            parameters[1].ParameterType != typeof(string))
                            continue;

                        if (parameters.Length == 3 &&
                            parameters[2].ParameterType != typeof(string))
                            continue;

                        tooltipMethod = method;
                        if (method.Name == "ShowTooltipWithAlert")
                            break;
                    }

                    if (tooltipMethod == null)
                    {
                        if (!lookupWarningShown)
                            Log.Warning("[ExampleMod] No compatible GameManager tooltip method found. Values read: " + message);
                        lookupWarningShown = true;
                        return;
                    }

                    object[] args = tooltipMethod.GetParameters().Length == 2
                        ? new object[] { __instance, message }
                        : new object[] { __instance, message, "levelupplayer" };

                    tooltipMethod.Invoke(null, args);
                    notificationShown = true;
                    Log.Out("[ExampleMod] Notification displayed. " + message);
                }
                catch (Exception ex)
                {
                    Log.Error("[ExampleMod] Notification attempt failed; values read were: " +
                        message + ". Exception: " + ex);
                }
            }
        }
    }
}
