
namespace SandboxOptionsFramework
{
    public class XUiC_ModsSandboxOptions : XUiController
    {
        private bool testOptionEnabled = false;

        [XuiXmlBinding("test_option_text")]
        public string TestOptionText =>
            "Test Option: " + (testOptionEnabled ? "ON" : "OFF");

        [XuiBindEvent("OnPress", "ModsFrameworkTestLabel")]
        public void TestOption_OnPressed(
            XUiController sender,
            int mouseButton)
        {
            testOptionEnabled = !testOptionEnabled;

            IsDirty = true;

            Log.Out(
                "[SandboxOptionsFramework] Test option changed: " +
                testOptionEnabled);
        }
    }
}
