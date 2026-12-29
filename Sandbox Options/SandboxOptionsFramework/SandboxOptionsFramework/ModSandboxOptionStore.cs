using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace SandboxOptionsFramework
{
    // One file per owning mod. Values are deliberately not written to SandboxCode or
    // SandboxOptionPreset; the owner mod opts in by reading its own namespaced values.
    public static class ModSandboxOptionStore
    {
        private static readonly object Sync = new object();
        private static string RootDirectory = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "Mods", "SandboxOptionsFramework", "Config");

        public static void SetConfigDirectory(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentException("path");
            lock (Sync) RootDirectory = path;
        }

        public static bool GetBoolean(string modId, string id, bool fallback)
        {
            string raw;
            bool value;
            return TryRead(modId, id, out raw) && Boolean.TryParse(raw, out value) ? value : fallback;
        }

        public static string GetString(string modId, string id, string fallback)
        {
            string raw;
            return TryRead(modId, id, out raw) ? raw : fallback;
        }

        public static void SetString(string modId, string id, string value)
        {
            Write(modId, id, value ?? String.Empty);
        }

        public static int GetInteger(string modId, string id, int fallback)
        {
            string raw;
            int value;
            return TryRead(modId, id, out raw) &&
                Int32.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : fallback;
        }

        public static float GetFloat(string modId, string id, float fallback)
        {
            string raw;
            float value;
            return TryRead(modId, id, out raw) &&
                Single.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ? value : fallback;
        }

        public static void SetBoolean(string modId, string id, bool value) { Write(modId, id, value ? "true" : "false"); }
        public static void SetInteger(string modId, string id, int value) { Write(modId, id, value.ToString(CultureInfo.InvariantCulture)); }
        public static void SetFloat(string modId, string id, float value) { Write(modId, id, value.ToString("R", CultureInfo.InvariantCulture)); }

        public static void ResetToDefault(ModSandboxOption option)
        {
            if (option == null) throw new ArgumentNullException("option");
            Write(option.ModId, option.Id, Convert.ToString(option.DefaultValue, CultureInfo.InvariantCulture));
        }

        private static bool TryRead(string modId, string id, out string value)
        {
            lock (Sync)
            {
                Dictionary<string, string> data = ReadFile(modId);
                return data.TryGetValue(id, out value);
            }
        }

        private static void Write(string modId, string id, string value)
        {
            ValidatePart(modId);
            ValidatePart(id);
            lock (Sync)
            {
                Directory.CreateDirectory(RootDirectory);
                Dictionary<string, string> data = ReadFile(modId);
                data[id] = value;
                string path = GetPath(modId);
                string temp = path + ".tmp";
                StringBuilder output = new StringBuilder();
                foreach (KeyValuePair<string, string> pair in data)
                    output.Append(Escape(pair.Key)).Append('=').Append(Escape(pair.Value)).AppendLine();
                File.WriteAllText(temp, output.ToString(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
            }
        }

        private static Dictionary<string, string> ReadFile(string modId)
        {
            Dictionary<string, string> data = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string path = GetPath(modId);
            if (!File.Exists(path)) return data;
            foreach (string line in File.ReadAllLines(path))
            {
                int split = line.IndexOf('=');
                if (split <= 0) continue;
                data[Unescape(line.Substring(0, split))] = Unescape(line.Substring(split + 1));
            }
            return data;
        }

        private static string GetPath(string modId)
        {
            ValidatePart(modId);
            return Path.Combine(RootDirectory, modId + ".cfg");
        }

        private static void ValidatePart(string value)
        {
            if (String.IsNullOrWhiteSpace(value) || value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                value.Contains("/") || value.Contains("\\"))
                throw new ArgumentException("Invalid mod or option identifier.");
        }

        private static string Escape(string value)
        {
            return (value ?? String.Empty).Replace("%", "%25").Replace("\\r", "%0D")
                .Replace("\\n", "%0A").Replace("=", "%3D");
        }

        private static string Unescape(string value)
        {
            return (value ?? String.Empty).Replace("%3D", "=").Replace("%0A", "\\n")
                .Replace("%0D", "\\r").Replace("%25", "%");
        }
    }
}
