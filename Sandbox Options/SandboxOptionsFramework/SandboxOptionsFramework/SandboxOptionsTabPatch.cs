
using System;
using System.Reflection;
using System.Linq;
using System.Xml.Linq;
using HarmonyLib;

namespace SandboxOptionsFramework
{
    [HarmonyPatch]
    public static class SandboxOptionsTabPatch
    {
        private static MethodBase TargetMethod()
        {
            Type sandboxOptionsType =
                AccessTools.TypeByName("XUiC_SandboxOptions");

            if (sandboxOptionsType == null)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Could not find XUiC_SandboxOptions.");
                return null;
            }

            MethodBase method =
                AccessTools.Method(sandboxOptionsType, "setupOptions");

            if (method == null)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Could not find setupOptions.");
            }

            return method;
        }

        [HarmonyPostfix]
        public static void Postfix(object __instance)
        {
            try
            {
                Log.Out(
                    "[SandboxOptionsFramework] SandboxOptionsTabPatch Postfix reached.");

                if (__instance == null)
                    return;

                FieldInfo tabsField =
                    AccessTools.Field(__instance.GetType(), "tabs");

                if (tabsField == null)
                {
                    Log.Error(
                        "[SandboxOptionsFramework] Could not find tabs field.");
                    return;
                }

                Array tabs = tabsField.GetValue(__instance) as Array;

                if (tabs == null)
                {
                    Log.Error(
                        "[SandboxOptionsFramework] tabs field is null or is not an array.");
                    return;
                }

                // Find the Misc tab.
                int miscIndex = -1;

                for (int i = 0; i < tabs.Length; i++)
                {
                    object tab = tabs.GetValue(i);

                    if (tab == null)
                        continue;

                    string tabKey = ReadString(tab, "TabKey");

                    if (string.Equals(
                        tabKey,
                        "Misc",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        miscIndex = i;
                        break;
                    }
                }

                if (miscIndex < 0)
                {
                    Log.Error(
                        "[SandboxOptionsFramework] Could not find the Misc tab.");
                    return;
                }

                // The Mods tab is immediately after Misc.
                int modsIndex = miscIndex + 1;

                if (modsIndex >= tabs.Length)
                {
                    Log.Error(
                        "[SandboxOptionsFramework] No spare tab exists after Misc.");
                    return;
                }

                XUiController modsTab =
                    tabs.GetValue(modsIndex) as XUiController;

                if (modsTab == null)
                {
                    Log.Error(
                        "[SandboxOptionsFramework] Could not get the tab after Misc.");
                    return;
                }

                // Locate the V3.5 GetChildControllers method.
                MethodInfo getChildrenMethod = modsTab.GetType()
                    .GetMethods(
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic)
                    .FirstOrDefault(m =>
                    {
                        if (m.Name != "GetChildControllers")
                            return false;

                        ParameterInfo[] parameters = m.GetParameters();

                        return parameters.Length == 3 &&
                               parameters[0].ParameterType == typeof(Type) &&
                               parameters[1].ParameterType.Name == "ReadOnlyMemory`1" &&
                               parameters[2].IsOptional;
                    });

                if (getChildrenMethod == null)
                {
                    Log.Error(
                        "[SandboxOptionsFramework] Could not find the V3.5 GetChildControllers method.");
                    return;
                }

                // Create an empty ReadOnlyMemory<char>.
                Type memoryType =
                    getChildrenMethod.GetParameters()[1].ParameterType;

                object emptyReadOnlyMemory =
                    Activator.CreateInstance(memoryType);

                // Retrieve vanilla option entries.
                XUiController[] childControllers =
                    getChildrenMethod.Invoke(
                        modsTab,
                        new object[]
                        {
                            typeof(XUiC_SandBoxOptionEntry),
                            emptyReadOnlyMemory,
                            null
                        }) as XUiController[];

                // Clear vanilla options from the spare tab.
                if (childControllers != null)
                {
                    foreach (XUiController child in childControllers)
                    {
                        XUiC_SandBoxOptionEntry entry =
                            child as XUiC_SandBoxOptionEntry;

                        if (entry != null)
                        {
                            entry.setupOption(null);
                        }
                    }

                    Log.Out(
                        "[SandboxOptionsFramework] Cleared vanilla option entries: " +
                        childControllers.Length);
                }

                // Configure the tab as Mods.
                WriteMember(modsTab, "TabKey", "Mods");
                WriteMember(modsTab, "TabHeaderText", "Mods");
                WriteMember(modsTab, "TabVisible", true);

                // Find the actual grid controller by its view type.
                XUiController gridController =
                    FindGridController(modsTab);

                if (gridController == null)
                {
                    Log.Error(
                        "[SandboxOptionsFramework] Could not find XUiV_Grid.");
                    return;
                }

                Log.Out(
                    "[SandboxOptionsFramework] Found Mods tab grid controller.");

                // Create option rows from the loaded XML definitions.
                AttachXmlOptionRows(gridController);

                Log.Out(
                    "[SandboxOptionsFramework] Mods tab configured.");
            }
            catch (Exception ex)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Failed to configure Mods tab: " + ex);
            }
        }

        private static XUiController FindGridController(
            XUiController parent)
        {
            if (parent == null)
                return null;

            if (parent.ViewComponent != null &&
                parent.ViewComponent.GetType().Name == "XUiV_Grid")
            {
                return parent;
            }

            foreach (XUiController child in parent.Children)
            {
                XUiController result = FindGridController(child);

                if (result != null)
                    return result;
            }

            return null;
        }


        private static void AttachXmlOptionRows(
            XUiController gridController)
        {
            int createdCount = 0;

            if (gridController == null)
                return;

            foreach (XUiController child in gridController.Children)
            {
                if (child is XUiC_ModsSandboxOptionEntry)
                {
                    Log.Out(
                        "[SandboxOptionsFramework] XML option rows already exist.");
                    return;
                }
            }

            foreach (LoadedModOptions mod in SandboxOptionsModLoader.LoadedMods)
            {
                // Add a mod heading.
                XElement headingElement = new XElement(
                    "rect",
                    new XAttribute("name", "ModsHeading" + createdCount),
                    new XAttribute("width", "670"),
                    new XAttribute("height", "40"),

                    new XElement(
                        "label",
                        new XAttribute("name", "ModHeadingLabel"),
                        new XAttribute("pos", "75,-22"),
                        new XAttribute("width", "670"),
                        new XAttribute("height", "40"),
                        new XAttribute("text", mod.ModId),
                        new XAttribute("font_size", "30"),
                        new XAttribute("color", "255,200,100,255"),
                        new XAttribute("justify", "left"),
                        new XAttribute("pivot", "left")
                    )
                );

                AttachLayoutElement(gridController, headingElement);

                // Reserve the second grid column so the next
                // mod heading starts on a new row.
                XElement spacerElement = new XElement(
                    "rect",
                    new XAttribute("name", "ModsHeadingSpacer" + createdCount),
                    new XAttribute("width", "670"),
                    new XAttribute("height", "40")
                );

                AttachLayoutElement(gridController, spacerElement);

                int modOptionCount = 0;

                foreach (SandboxOptionDefinition option in mod.Options)
                {
                    if (option.Type != "boolean" &&
                        option.Type != "list")
                    {
                        Log.Warning(
                            "[SandboxOptionsFramework] UI does not yet support: " +
                            option.Type + " (" + option.Id + ")");

                        continue;
                    }

                    XElement rowElement = new XElement(
                        "rect",
                        new XAttribute(
                            "name",
                            "ModsFrameworkOption" + createdCount),
                        new XAttribute("width", "670"),
                        new XAttribute("height", "40"),
                        new XAttribute(
                            "controller",
                            "SandboxOptionsFramework.ModsSandboxOptionEntry"),

                        new XElement(
                            "label",
                            new XAttribute("name", "ControlLabel"),
                            new XAttribute("depth", "4"),
                            new XAttribute("pos", "0,-22"),
                            new XAttribute("width", "320"),
                            new XAttribute("height", "40"),
                            new XAttribute("style", "hover"),
                            new XAttribute("text", option.Name),
                            new XAttribute("font_size", "28"),
                            new XAttribute("color", "255,255,255,255"),
                            new XAttribute("justify", "right"),
                            new XAttribute("pivot", "left")
                        ),

                        new XElement(
                            "combobox",
                            new XAttribute("name", "ControlCombo"),
                            new XAttribute("pos", "330,0"),
                            new XAttribute("width", "320"),
                            new XAttribute("height", "40"),
                            new XAttribute(
                                "type",
                                "ComboBoxList`1[System.String]"),
                            new XAttribute("value_wrap", "false"),
                            new XAttribute("border_color", "64,64,64,255"),
                            new XAttribute(
                                "enabled_color",
                                "255,255,255,255"),
                            new XAttribute(
                                "disabled_color",
                                "160,160,160,255")
                        )
                    );

                    XUiView rowView =
                        XUiFromXml.parseViewComponents(
                            rowElement,
                            gridController.WindowGroup,
                            gridController);

                    if (rowView == null || rowView.Controller == null)
                    {
                        Log.Error(
                            "[SandboxOptionsFramework] Failed to create option: " +
                            option.Id);

                        continue;
                    }

                    XUiC_ModsSandboxOptionEntry entry =
                        rowView.Controller as XUiC_ModsSandboxOptionEntry;

                    if (entry == null)
                    {
                        Log.Error(
                            "[SandboxOptionsFramework] Incorrect controller for: " +
                            option.Id);

                        continue;
                    }

                    entry.Configure(mod.ModId, option);

                    entry.AutoBindComponents();
                    entry.Init();
                    entry.AutoBindEvents();

                    createdCount++;
                    modOptionCount++;
                }

                // If the mod has an odd number of options,
                // reserve the second column before the next heading.
                if (modOptionCount % 2 != 0)
                {
                    XElement spacer = new XElement(
                        "rect",
                        new XAttribute("name", "ModsOptionSpacer" + createdCount),
                        new XAttribute("width", "670"),
                        new XAttribute("height", "40")
                    );

                    AttachLayoutElement(gridController, spacer);
                }
            }

            Log.Out(
                "[SandboxOptionsFramework] XML option rows created: " +
                createdCount);
        }

        private static void AttachLayoutElement(
            XUiController parent,
            XElement element)
        {
            XUiView view =
                XUiFromXml.parseViewComponents(
                    element,
                    parent.WindowGroup,
                    parent);

            if (view == null || view.Controller == null)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Failed to create layout element: " +
                    element.Attribute("name"));

                return;
            }

            view.Controller.AutoBindComponents();
            view.Controller.Init();
            view.Controller.AutoBindEvents();
        }

        private static string ReadString(
            object instance,
            string name)
        {
            object value = ReadMember(instance, name);

            return value == null ? null : value.ToString();
        }

        private static object ReadMember(
            object instance,
            string name)
        {
            if (instance == null)
                return null;

            Type type = instance.GetType();

            PropertyInfo property =
                AccessTools.Property(type, name);

            if (property != null && property.CanRead)
                return property.GetValue(instance, null);

            FieldInfo field =
                AccessTools.Field(type, name);

            if (field != null)
                return field.GetValue(instance);

            return null;
        }

        private static void WriteMember(
            object instance,
            string name,
            object value)
        {
            if (instance == null)
                return;

            Type type = instance.GetType();

            PropertyInfo property =
                AccessTools.Property(type, name);

            if (property != null && property.CanWrite)
            {
                property.SetValue(instance, value, null);
                return;
            }

            FieldInfo field =
                AccessTools.Field(type, name);

            if (field != null)
            {
                field.SetValue(instance, value);
            }
        }
    }
}
