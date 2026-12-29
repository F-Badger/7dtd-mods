using System;
using System.Reflection;
using HarmonyLib;

namespace SandboxOptionsFramework
{
    [HarmonyPatch(typeof(ReflectionHelpers), nameof(ReflectionHelpers.GetTypeWithPrefix))]
    public static class ControllerTypeLookupPatch
    {
        [HarmonyPostfix]
        public static void Postfix(
            string _prefix,
            string _name,
            ref Type __result)
        {
            if (__result != null)
                return;

            int marker = _name.IndexOfAny(new char[] { '[', '<' });
            if (marker < 0)
                marker = _name.Length - 1;

            int dot = _name.LastIndexOf('.', marker);

            string typeName = dot < 0
                ? _prefix + _name
                : _name.Insert(dot + 1, _prefix);

            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type foundType = assembly.GetType(typeName, false);

                if (foundType != null)
                {
                    __result = foundType;
                    Log.Out("[SandboxOptionsFramework] Resolved controller: " + typeName);
                    return;
                }
            }
        }
    }
}