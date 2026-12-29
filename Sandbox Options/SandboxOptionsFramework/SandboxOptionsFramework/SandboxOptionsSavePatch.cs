using System;
using System.Reflection;
using HarmonyLib;

namespace SandboxOptionsFramework
{
    [HarmonyPatch]
    public static class SandboxOptionsSavePatch
    {
        private static MethodBase TargetMethod()
        {
            Type sandboxOptionsType =
                AccessTools.TypeByName("XUiC_SandboxOptions");

            if (sandboxOptionsType == null)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Could not find XUiC_SandboxOptions for save patch.");
                return null;
            }

            MethodBase method =
                AccessTools.Method(sandboxOptionsType, "BtnSave_OnPressed");

            if (method == null)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Could not find BtnSave_OnPressed.");
            }

            return method;
        }

        [HarmonyPrefix]
        public static void Prefix(object __instance, ref bool __state)
        {
            __state = false;

            if (__instance == null)
                return;

            try
            {
                FieldInfo saveButtonField =
                    AccessTools.Field(__instance.GetType(), "btnSavePreset");

                XUiC_Button saveButton = saveButtonField == null
                    ? null
                    : saveButtonField.GetValue(__instance) as XUiC_Button;

                __state = saveButton != null &&
                    saveButton.ViewComponent != null &&
                    saveButton.ViewComponent.Enabled;
            }
            catch (Exception ex)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Could not check Save button state: " + ex);
            }
        }

        [HarmonyPostfix]
        public static void Postfix(object __instance, bool __state)
        {
            if (!__state || __instance == null)
                return;

            try
            {
                FieldInfo tabsField =
                    AccessTools.Field(__instance.GetType(), "tabs");

                Array tabs = tabsField == null
                    ? null
                    : tabsField.GetValue(__instance) as Array;

                if (tabs == null)
                    return;

                for (int i = 0; i < tabs.Length; i++)
                {
                    XUiC_TabSelectorTab tab =
                        tabs.GetValue(i) as XUiC_TabSelectorTab;

                    if (tab == null ||
                        !String.Equals(
                            tab.TabKey, "Mods",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    int savedCount = SaveEntries(tab);
                    Log.Out(
                        "[SandboxOptionsFramework] Saved mod options: " +
                        savedCount);
                    return;
                }
            }
            catch (Exception ex)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Failed to save mod options: " + ex);
            }
        }

        private static int SaveEntries(XUiController parent)
        {
            if (parent == null)
                return 0;

            int savedCount = 0;

            foreach (XUiController child in parent.Children)
            {
                XUiC_ModsSandboxOptionEntry entry =
                    child as XUiC_ModsSandboxOptionEntry;

                if (entry != null)
                {
                    try
                    {
                        entry.SaveValue();
                        savedCount++;
                    }
                    catch (Exception ex)
                    {
                        Log.Error(
                            "[SandboxOptionsFramework] Failed to save option " +
                            entry.ModId + "/" + entry.OptionId + ": " + ex);
                    }
                }
                else
                {
                    savedCount += SaveEntries(child);
                }
            }

            return savedCount;
        }
    }
}


namespace SandboxOptionsFramework
{
    [HarmonyPatch]
    public static class SandboxOptionsHasChangesPatch
    {
        private static MethodBase TargetMethod()
        {
            Type sandboxOptionsType =
                AccessTools.TypeByName("XUiC_SandboxOptions");

            return sandboxOptionsType == null
                ? null
                : AccessTools.PropertyGetter(sandboxOptionsType, "HasChanges");
        }

        [HarmonyPostfix]
        public static void Postfix(object __instance, ref bool __result)
        {
            if (__result || __instance == null)
                return;

            try
            {
                XUiController sandboxOptions =
                    __instance as XUiController;

                __result = HasDirtyModEntries(sandboxOptions);
            }
            catch (Exception ex)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Failed to check mod option changes: " + ex);
            }
        }

        internal static bool HasDirtyModEntries(XUiController parent)
        {
            if (parent == null)
                return false;

            foreach (XUiController child in parent.Children)
            {
                XUiC_ModsSandboxOptionEntry entry =
                    child as XUiC_ModsSandboxOptionEntry;

                if (entry != null && entry.IsDirty)
                    return true;

                if (HasDirtyModEntries(child))
                    return true;
            }

            return false;
        }
    }
}


namespace SandboxOptionsFramework
{
    [HarmonyPatch]
    public static class SandboxOptionsUserPresetBindingPatch
    {
        private static MethodBase TargetMethod()
        {
            Type sandboxOptionsType =
                AccessTools.TypeByName("XUiC_SandboxOptions");

            return sandboxOptionsType == null
                ? null
                : AccessTools.PropertyGetter(
                    sandboxOptionsType, "CurrentIsUserPreset");
        }

        [HarmonyPostfix]
        public static void Postfix(
            object __instance,
            ref bool __result)
        {
            if (__result || __instance == null)
                return;

            try
            {
                __result = SandboxOptionsHasChangesPatch
                    .HasDirtyModEntries(__instance as XUiController);
            }
            catch (Exception ex)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Failed to update user-preset binding for mod changes: " + ex);
            }
        }
    }
}
