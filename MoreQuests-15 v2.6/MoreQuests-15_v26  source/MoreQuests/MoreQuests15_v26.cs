using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace MoreQuests15_v26
{
    public class MoreQuests15_v26 : IModApi
    {
        // Default configuration used if the XML configuration is invalid.
        private static int[] CustomDistanceIndices =
        {
            0, 0, 0, 0, 0, 0,
            1, 1, 1, 1, 1,
            2, 2, 2, 2
        };

        private const int DefaultCloseQuests = 6;
        private const int DefaultMediumQuests = 5;
        private const int DefaultFarQuests = 4;

        public void InitMod(Mod modInstance)
        {
            Log.Out("[MoreQuests15_v26] Loading configuration...");

            var config = new DynamicProperties();

            config.Load(
                System.IO.Path.Combine(modInstance.Path, "Config"),
                "MoreQuests"
            );

            int closeQuests = config.GetInt("NumCloseQuests");
            int mediumQuests = config.GetInt("NumMediumQuests");
            int farQuests = config.GetInt("NumFarQuests");

            bool valid =
                closeQuests >= 0 &&
                mediumQuests >= 0 &&
                farQuests >= 0 &&
                closeQuests + mediumQuests + farQuests >= 1 &&
                closeQuests + mediumQuests + farQuests <= 15;

            if (valid)
            {
                List<int> distanceIndices = new List<int>();

                for (int i = 0; i < closeQuests; i++)
                    distanceIndices.Add(0);

                for (int i = 0; i < mediumQuests; i++)
                    distanceIndices.Add(1);

                for (int i = 0; i < farQuests; i++)
                    distanceIndices.Add(2);

                CustomDistanceIndices = distanceIndices.ToArray();

                Log.Out(
                    "[MoreQuests15_v26] Loaded configuration: " +
                    closeQuests + " close, " +
                    mediumQuests + " medium, " +
                    farQuests + " far."
                );
            }
            else
            {
                Log.Warning(
                    "[MoreQuests15_v26] Invalid quest configuration. " +
                    "Using default: " +
                    DefaultCloseQuests + " close, " +
                    DefaultMediumQuests + " medium, " +
                    DefaultFarQuests + " far."
                );

                List<int> distanceIndices = new List<int>();

                for (int i = 0; i < DefaultCloseQuests; i++)
                    distanceIndices.Add(0);

                for (int i = 0; i < DefaultMediumQuests; i++)
                    distanceIndices.Add(1);

                for (int i = 0; i < DefaultFarQuests; i++)
                    distanceIndices.Add(2);

                CustomDistanceIndices = distanceIndices.ToArray();
            }

            int loadedCloseQuests = 0;
            int loadedMediumQuests = 0;
            int loadedFarQuests = 0;

            foreach (int distance in CustomDistanceIndices)
            {
                if (distance == 0)
                    loadedCloseQuests++;
                else if (distance == 1)
                    loadedMediumQuests++;
                else if (distance == 2)
                    loadedFarQuests++;
            }

            var harmony = new Harmony("com.hecutthechicken.morequests15.v26");
            harmony.PatchAll();

            Log.Out(
                "[MoreQuests15_v26] Loaded successfully: " +
                CustomDistanceIndices.Length + " quests " +
                "(" + loadedCloseQuests + " close, " +
                loadedMediumQuests + " medium, " +
                loadedFarQuests + " far)."
            );
        }

        public static int[] GetDistanceIndices(EntityTrader trader)
        {
            return CustomDistanceIndices;
        }
    }

    [HarmonyPatch(typeof(EntityTrader), "PopulateActiveQuests")]
    public class PopulateActiveQuestsPatch_v26
    {
        static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            var distanceIndicesField =
                AccessTools.Field(typeof(EntityTrader), "distanceIndices");

            var getDistanceIndices =
                AccessTools.Method(
                    typeof(MoreQuests15_v26),
                    nameof(MoreQuests15_v26.GetDistanceIndices));

            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldfld &&
                    Equals(instruction.operand, distanceIndicesField))
                {
                    yield return new CodeInstruction(
                        OpCodes.Call,
                        getDistanceIndices);
                }
                else
                {
                    yield return instruction;
                }
            }
        }
    }
}