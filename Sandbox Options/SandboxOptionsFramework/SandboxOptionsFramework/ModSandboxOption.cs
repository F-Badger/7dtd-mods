using System;
using System.Collections.Generic;
using System.Linq;

namespace SandboxOptionsFramework
{
    public sealed class ModSandboxOption
    {
        public string ModId { get; private set; }
        public string Id { get; private set; }
        public string DisplayName { get; private set; }
        public string Description { get; private set; }
        public string DefaultValue { get; private set; }
        public IList<string> Values { get; private set; }

        internal ModSandboxOption(
            string modId,
            string id,
            string displayName,
            string description,
            string defaultValue,
            IEnumerable<string> values)
        {
            ModId = modId;
            Id = id;
            DisplayName = displayName ?? id;
            Description = description ?? String.Empty;
            DefaultValue = defaultValue;
            Values = new List<string>(values).AsReadOnly();
        }

        public string Key { get { return ModId + "." + Id; } }
    }

    // Optional programmatic registry. Like XML-defined settings, every option
    // is a list of strings and consumers perform their own type conversion.
    public static class ModSandboxOptionRegistry
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, ModSandboxOption> Options =
            new Dictionary<string, ModSandboxOption>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, List<ModSandboxOption>> ByMod =
            new Dictionary<string, List<ModSandboxOption>>(StringComparer.OrdinalIgnoreCase);

        public static event Action OptionsChanged;

        public static void RegisterList(
            string modId,
            string id,
            string displayName,
            string defaultValue,
            IEnumerable<string> values,
            string description = null)
        {
            ValidateId(modId, "modId");
            ValidateId(id, "id");

            if (values == null)
                throw new ArgumentNullException("values");

            List<string> valueList = values
                .Where(value => !String.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .ToList();

            if (valueList.Count == 0)
                throw new ArgumentException("A list option must contain at least one value.", "values");

            if (!valueList.Contains(defaultValue))
                throw new ArgumentException("The default value must be present in the values list.", "defaultValue");

            var option = new ModSandboxOption(
                modId, id, displayName, description, defaultValue, valueList);

            lock (Sync)
            {
                if (Options.ContainsKey(option.Key))
                    throw new InvalidOperationException(
                        "Duplicate mod sandbox option: " + option.Key);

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
            if (changed != null)
                changed();
        }

        public static IList<ModSandboxOption> GetAll()
        {
            lock (Sync)
                return new List<ModSandboxOption>(Options.Values).AsReadOnly();
        }

        public static IList<ModSandboxOption> GetForMod(string modId)
        {
            lock (Sync)
            {
                List<ModSandboxOption> list;
                if (!ByMod.TryGetValue(modId, out list))
                    return new List<ModSandboxOption>().AsReadOnly();

                return new List<ModSandboxOption>(list).AsReadOnly();
            }
        }

        public static bool TryGet(
            string modId,
            string id,
            out ModSandboxOption option)
        {
            lock (Sync)
                return Options.TryGetValue(modId + "." + id, out option);
        }

        private static void ValidateId(string value, string parameter)
        {
            if (String.IsNullOrWhiteSpace(value) ||
                value.IndexOf('.') >= 0 ||
                value.IndexOf('/') >= 0 ||
                value.IndexOf('\\') >= 0)
            {
                throw new ArgumentException(
                    "Use a non-empty identifier without dots or path separators.",
                    parameter);
            }
        }
    }
}
