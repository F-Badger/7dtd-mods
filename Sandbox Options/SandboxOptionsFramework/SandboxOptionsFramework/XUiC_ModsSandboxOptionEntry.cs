using System;

namespace SandboxOptionsFramework
{
    public class XUiC_ModsSandboxOptionEntry : XUiController
    {
        [XuiBindComponent(true)]
        public readonly XUiC_ComboBoxList<string> controlCombo;

        public string ModId { get; private set; }
        public string OptionId { get; private set; }
        public string CurrentValue { get; private set; }

        private SandboxOptionDefinition definition;

        public void Configure(
            string modId,
            SandboxOptionDefinition option)
        {
            ModId = modId;
            OptionId = option.Id;
            definition = option;
        }

        public override void Init()
        {
            base.Init();

            if (definition == null || controlCombo == null)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Option entry is not configured.");
                return;
            }

            controlCombo.Elements.Clear();

            if (definition.Type == "boolean")
            {
                controlCombo.Elements.Add("Off");
                controlCombo.Elements.Add("On");

                bool defaultValue = String.Equals(
                    definition.DefaultValue, "true",
                    System.StringComparison.OrdinalIgnoreCase);
                bool savedValue = ModSandboxOptionStore.GetBoolean(
                    ModId, OptionId, defaultValue);

                CurrentValue = savedValue ? "On" : "Off";
            }
            else if (definition.Type == "list")
            {
                foreach (string value in definition.Values)
                    controlCombo.Elements.Add(value);

                string savedValue = ModSandboxOptionStore.GetString(
                    ModId, OptionId, definition.DefaultValue);

                CurrentValue = definition.Values.Contains(savedValue)
                    ? savedValue
                    : definition.DefaultValue;
            }

            controlCombo.Value = CurrentValue;

            Log.Out(
                "[SandboxOptionsFramework] Created option: " +
                ModId + "/" + OptionId +
                " = " + CurrentValue);
        }

        public void SaveValue()
        {
            if (definition == null || String.IsNullOrEmpty(CurrentValue))
                return;

            if (definition.Type == "boolean")
            {
                ModSandboxOptionStore.SetBoolean(
                    ModId, OptionId,
                    String.Equals(CurrentValue, "On",
                        System.StringComparison.OrdinalIgnoreCase));
            }
            else if (definition.Type == "list")
            {
                ModSandboxOptionStore.SetString(
                    ModId, OptionId, CurrentValue);
            }

            IsDirty = false;
        }

        [XuiBindEvent("OnValueChanged", "controlCombo")]
        public void ControlCombo_OnValueChanged(
            XUiController sender,
            string oldValue,
            string newValue)
        {
            CurrentValue = newValue;

            IsDirty = true;

            XUiC_SandboxOptions sandboxOptions =
                GetParentByType<XUiC_SandboxOptions>();

            if (sandboxOptions != null)
                sandboxOptions.IsDirty = true;

            Log.Out(
                "[SandboxOptionsFramework] Option changed: " +
                ModId + "/" + OptionId +
                " = " + CurrentValue);
        }
    }
}
