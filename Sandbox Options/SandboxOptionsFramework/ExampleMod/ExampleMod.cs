using SandboxOptionsFramework;

namespace ExampleMod
{
    public sealed class ExampleMod : IModApi
    {
        private const string ModId = "ExampleMod";

        public void InitMod(Mod modInstance)
        {
            ModSandboxOptionRegistry.RegisterBoolean(
                ModId, "EnableFeature", "Enable Example Feature", true,
                "Turns the example feature on or off.");

            ModSandboxOptionRegistry.RegisterInteger(
                ModId, "SpawnCount", "Spawn Count", 5, 0, 20, 1,
                "Number of entities spawned by this mod.");

            ModSandboxOptionRegistry.RegisterFloat(
                ModId, "SpawnMultiplier", "Spawn Multiplier", 1.0f, 0.1f, 5.0f, 0.1f,
                "Scales the example mod's spawn amount.");
        }

        // Call these from the owning mod's feature code.
        public static bool FeatureEnabled
        {
            get { return ModSandboxOptionStore.GetBoolean(ModId, "EnableFeature", true); }
        }

        public static int SpawnCount
        {
            get { return ModSandboxOptionStore.GetInteger(ModId, "SpawnCount", 5); }
        }

        public static float SpawnMultiplier
        {
            get { return ModSandboxOptionStore.GetFloat(ModId, "SpawnMultiplier", 1.0f); }
        }
    }
}
