
using System;
using System.Collections.Generic;
using System.IO;

namespace SandboxOptionsFramework
{
    public class LoadedModOptions
    {
        public string ModId { get; set; }

        public string ModFolder { get; set; }

        public List<SandboxOptionDefinition> Options { get; set; } =
            new List<SandboxOptionDefinition>();
    }

    public static class SandboxOptionsModLoader
    {
        public static readonly List<LoadedModOptions> LoadedMods =
            new List<LoadedModOptions>();

        public static void LoadAll()
        {
            LoadedMods.Clear();

            string modsDirectory = FindModsDirectory();

            if (modsDirectory == null)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Could not locate the Mods directory.");

                return;
            }

            Log.Out(
                "[SandboxOptionsFramework] Scanning mods: " +
                modsDirectory);

            string[] modFolders =
                Directory.GetDirectories(modsDirectory);

            foreach (string modFolder in modFolders)
            {
                string xmlPath = Path.Combine(
                    modFolder,
                    "Config",
                    "SandboxOptions.xml");

                if (!File.Exists(xmlPath))
                    continue;

                string modId = Path.GetFileName(modFolder);

                List<SandboxOptionDefinition> options =
                    SandboxOptionsXmlReader.Load(xmlPath);

                if (options.Count == 0)
                    continue;

                LoadedMods.Add(
                    new LoadedModOptions
                    {
                        ModId = modId,
                        ModFolder = modFolder,
                        Options = options
                    });

                Log.Out(
                    "[SandboxOptionsFramework] Loaded " +
                    options.Count +
                    " options from mod: " +
                    modId);
            }

            Log.Out(
                "[SandboxOptionsFramework] Mod discovery complete. Mods with options: " +
                LoadedMods.Count);
        }

        private static string FindModsDirectory()
        {
            string currentDirectory =
                Directory.GetCurrentDirectory();

            string result = FindModsDirectoryFrom(currentDirectory);

            if (result != null)
                return result;

            string baseDirectory =
                AppDomain.CurrentDomain.BaseDirectory;

            return FindModsDirectoryFrom(baseDirectory);
        }

        private static string FindModsDirectoryFrom(string startPath)
        {
            DirectoryInfo directory =
                new DirectoryInfo(startPath);

            while (directory != null)
            {
                string candidate =
                    Path.Combine(directory.FullName, "Mods");

                if (Directory.Exists(candidate))
                    return candidate;

                directory = directory.Parent;
            }

            return null;
        }
    }
}
