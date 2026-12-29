using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SandboxOptionsFramework
{
    public sealed class ModSandboxOptionsFrameworkMod : IModApi
    {
        private Harmony harmony;

        public void InitMod(Mod _modInstance)
        {
            try
            {
                harmony = new Harmony("com.sandboxoptionsframework.v35");
                harmony.PatchAll(Assembly.GetExecutingAssembly());

                SandboxOptionsModLoader.LoadAll();

                var patches = Harmony.GetPatchInfo(
                    AccessTools.Method(
                        AccessTools.TypeByName("XUiC_SandboxOptions"),
                         "setupOptions"));

                Log.Out("[SandboxOptionsFramework] setupOptions patch info: " +
                    (patches == null ? "NULL" : patches.Postfixes.Count.ToString()));

                Log.Out("[SandboxOptionsFramework] Harmony patches applied.");

                Type testType = ReflectionHelpers.GetTypeWithPrefix(
                    "XUiC_",
                    "SandboxOptionsFramework.ModsSandboxOptions");

                Log.Out("[SandboxOptionsFramework] Patched lookup: " +
                    (testType == null ? "NOT FOUND" : testType.FullName));

                Log.Out("[SandboxOptionsFramework] V3.5 framework loaded.");
            }
            catch (Exception ex)
            {
                Log.Error("[SandboxOptionsFramework] Failed to initialize: " + ex);
            }
        }
    }
}