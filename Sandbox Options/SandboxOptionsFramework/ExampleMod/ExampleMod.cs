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
            harmony = new Harmony("com.examplemod.sandboxoptionstest");
            harmony.PatchAll(Assembly.GetExecutingAssembly());

            Log.Out("[ExampleMod] Loaded. Saved sandbox options will be shown in-game when the player enters the world.");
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

            private static MethodBase TargetMethod()
            {
                Type playerType = AccessTools.TypeByName("EntityPlayerLocal");
                if (playerType == null)
                {
                    Log.Error("[ExampleMod] Could not find EntityPlayerLocal.");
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

                notificationShown = true;

                bool enabled = FeatureEnabled;
                string mode = TestMode;
                string message = "Example Mod test - Feature: " +
                    (enabled ? "ON" : "OFF") + " | Mode: " + mode;

                try
                {
                    Type gameManagerType = AccessTools.TypeByName("GameManager");
                    if (gameManagerType == null)
                    {
                        Log.Error("[ExampleMod] Could not find GameManager.");
                        return;
                    }

                    MethodInfo tooltipMethod = null;
                    MethodInfo[] methods = gameManagerType.GetMethods(
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

                    foreach (MethodInfo method in methods)
                    {
                        if (method.Name != "ShowTooltipWithAlert")
                            continue;

                        ParameterInfo[] parameters = method.GetParameters();
                        if (parameters.Length == 3 &&
                            parameters[0].ParameterType.IsInstanceOfType(__instance) &&
                            parameters[1].ParameterType == typeof(string) &&
                            parameters[2].ParameterType == typeof(string))
                        {
                            tooltipMethod = method;
                            break;
                        }
                    }

                    if (tooltipMethod == null)
                    {
                        Log.Warning("[ExampleMod] ShowTooltipWithAlert(EntityPlayer, string, string) was not found. Read values: " + message);
                        return;
                    }

                    tooltipMethod.Invoke(null, new object[]
                    {
                        __instance,
                        message,
                        "levelupplayer"
                    });

                    Log.Out("[ExampleMod] Read saved sandbox options: " + message);
                }
                catch (Exception ex)
                {
                    Log.Error("[ExampleMod] Failed to show sandbox option test notification: " + ex);
                }
            }
        }
    }
}
