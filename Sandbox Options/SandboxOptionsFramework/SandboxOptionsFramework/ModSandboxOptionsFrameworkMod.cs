using System;
using System.Reflection;
using HarmonyLib;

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
                Log.Out("[SandboxOptionsFramework] V3.5 framework loaded.");
            }
            catch (Exception ex)
            {
                Log.Error("[SandboxOptionsFramework] Failed to initialize: " + ex);
            }
        }
    }
}