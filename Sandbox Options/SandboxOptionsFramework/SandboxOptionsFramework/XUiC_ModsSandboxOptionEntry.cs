
using System;
using System.Collections.Generic;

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

                CurrentValue =
                    definition.DefaultValue == "true"
                        ? "On"
                        : "Off";
            }
            else if (definition.Type == "list")
            {
                foreach (string value in definition.Values)
                    controlCombo.Elements.Add(value);

                CurrentValue = definition.DefaultValue;
            }

            controlCombo.Value = CurrentValue;

            Log.Out(
                "[SandboxOptionsFramework] Created option: " +
                ModId + "/" + OptionId +
                " = " + CurrentValue);
        }

        [XuiBindEvent("OnValueChanged", "controlCombo")]
        public void ControlCombo_OnValueChanged(
            XUiController sender,
            string oldValue,
            string newValue)
        {
            CurrentValue = newValue;

            IsDirty = true;

            Log.Out(
                "[SandboxOptionsFramework] Option changed: " +
                ModId + "/" + OptionId +
                " = " + CurrentValue);
        }
    }
}
