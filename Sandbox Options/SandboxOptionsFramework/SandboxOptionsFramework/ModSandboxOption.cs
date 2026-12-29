using System;
using System.Collections.Generic;
using System.Globalization;

namespace SandboxOptionsFramework
{
    public enum ModSandboxOptionType
    {
        Boolean,
        Integer,
        Float
    }

    public sealed class ModSandboxOption
    {
        public string ModId { get; private set; }
        public string Id { get; private set; }
        public string DisplayName { get; private set; }
        public string Description { get; private set; }
        public ModSandboxOptionType Type { get; private set; }
        public object DefaultValue { get; private set; }
        public object Minimum { get; private set; }
        public object Maximum { get; private set; }
        public object Step { get; private set; }

        internal ModSandboxOption(string modId, string id, string displayName,
            string description, ModSandboxOptionType type, object defaultValue,
            object minimum, object maximum, object step)
        {
            ModId = modId;
            Id = id;
            DisplayName = displayName ?? id;
            Description = description ?? String.Empty;
            Type = type;
            DefaultValue = defaultValue;
            Minimum = minimum;
            Maximum = maximum;
            Step = step;
        }

        public string Key { get { return ModId + "." + Id; } }
    }

    public static class ModSandboxOptionRegistry
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, ModSandboxOption> Options =
            new Dictionary<string, ModSandboxOption>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, List<ModSandboxOption>> ByMod =
            new Dictionary<string, List<ModSandboxOption>>(StringComparer.OrdinalIgnoreCase);

        public static event Action OptionsChanged;

        public static void RegisterBoolean(string modId, string id, string displayName,
            bool defaultValue, string description = null)
        {
            Register(new ModSandboxOption(modId, id, displayName, description,
                ModSandboxOptionType.Boolean, defaultValue, null, null, null));
        }

        public static void RegisterInteger(string modId, string id, string displayName,
            int defaultValue, int minimum, int maximum, int step = 1, string description = null)
        {
            if (minimum > maximum || step <= 0) throw new ArgumentOutOfRangeException("minimum/maximum/step");
            Register(new ModSandboxOption(modId, id, displayName, description,
                ModSandboxOptionType.Integer, Clamp(defaultValue, minimum, maximum),
                minimum, maximum, step));
        }

        public static void RegisterFloat(string modId, string id, string displayName,
            float defaultValue, float minimum, float maximum, float step = 0.1f, string description = null)
        {
            if (Single.IsNaN(minimum) || Single.IsNaN(maximum) || minimum > maximum || step <= 0f)
                throw new ArgumentOutOfRangeException("minimum/maximum/step");
            Register(new ModSandboxOption(modId, id, displayName, description,
                ModSandboxOptionType.Float, Clamp(defaultValue, minimum, maximum),
                minimum, maximum, step));
        }

        private static void Register(ModSandboxOption option)
        {
            ValidateId(option.ModId, "modId");
            ValidateId(option.Id, "id");
            lock (Sync)
            {
                if (Options.ContainsKey(option.Key))
                    throw new InvalidOperationException("Duplicate mod sandbox option: " + option.Key);

                Options.Add(option.Key, option);
                List<ModSandboxOption> list;
                if (!ByMod.TryGetValue(option.ModId, out list))
                {
                    list = new List<ModSandboxOption>();
                    ByMod.Add(option.ModId, list);
                }
                list.Add(option);
            }
            Action changed = OptionsChanged;
            if (changed != null) changed();
        }

        public static IList<ModSandboxOption> GetAll()
        {
            lock (Sync) return new List<ModSandboxOption>(Options.Values).AsReadOnly();
        }

        public static IList<ModSandboxOption> GetForMod(string modId)
        {
            lock (Sync)
            {
                List<ModSandboxOption> list;
                if (!ByMod.TryGetValue(modId, out list)) return new List<ModSandboxOption>().AsReadOnly();
                return new List<ModSandboxOption>(list).AsReadOnly();
            }
        }

        public static bool TryGet(string modId, string id, out ModSandboxOption option)
        {
            lock (Sync) return Options.TryGetValue(modId + "." + id, out option);
        }

        private static void ValidateId(string value, string parameter)
        {
            if (String.IsNullOrWhiteSpace(value) || value.IndexOf('.') >= 0 ||
                value.IndexOf('/') >= 0 || value.IndexOf('\\') >= 0)
                throw new ArgumentException("Use a non-empty identifier without dots or path separators.", parameter);
        }

        private static int Clamp(int value, int min, int max) { return Math.Max(min, Math.Min(max, value)); }
        private static float Clamp(float value, float min, float max) { return Math.Max(min, Math.Min(max, value)); }
    }
}
