
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace SandboxOptionsFramework
{
    public class SandboxOptionDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string DefaultValue { get; set; }

        public List<string> Values { get; set; } =
            new List<string>();
    }

    public static class SandboxOptionsXmlReader
    {
        public static List<SandboxOptionDefinition> Load(
            string filePath)
        {
            var options = new List<SandboxOptionDefinition>();

            if (!File.Exists(filePath))
            {
                Log.Warning(
                    "[SandboxOptionsFramework] XML file not found: " +
                    filePath);

                return options;
            }

            try
            {
                XDocument document = XDocument.Load(filePath);

                XElement root = document.Root;

                if (root == null ||
                    root.Name != "SandboxOptions")
                {
                    Log.Error(
                        "[SandboxOptionsFramework] Invalid SandboxOptions XML root: " +
                        filePath);

                    return options;
                }

                foreach (XElement element in root.Elements("Option"))
                {
                    string id = (string)element.Attribute("id");
                    string name = (string)element.Attribute("name");
                    string type = (string)element.Attribute("type");
                    string defaultValue =
                        (string)element.Attribute("default");

                    if (string.IsNullOrWhiteSpace(id) ||
                        string.IsNullOrWhiteSpace(name) ||
                        string.IsNullOrWhiteSpace(type) ||
                        defaultValue == null)
                    {
                        Log.Warning(
                            "[SandboxOptionsFramework] Skipping option with missing attributes.");

                        continue;
                    }

                    type = type.ToLowerInvariant();

                    if (type != "boolean" &&
                        type != "list" &&
                        type != "integer" &&
                        type != "float")
                    {
                        Log.Warning(
                            "[SandboxOptionsFramework] Unsupported option type: " +
                            type);

                        continue;
                    }

                    var definition =
                        new SandboxOptionDefinition
                        {
                            Id = id,
                            Name = name,
                            Type = type,
                            DefaultValue = defaultValue
                        };

                    foreach (XElement valueElement
                        in element.Elements("Value"))
                    {
                        string value = valueElement.Value.Trim();

                        if (!string.IsNullOrEmpty(value))
                            definition.Values.Add(value);
                    }

                    if (!Validate(definition))
                    {
                        Log.Warning(
                            "[SandboxOptionsFramework] Invalid option definition: " +
                            id);

                        continue;
                    }

                    if (options.Any(x =>
                        string.Equals(
                            x.Id,
                            id,
                            StringComparison.OrdinalIgnoreCase)))
                    {
                        Log.Warning(
                            "[SandboxOptionsFramework] Duplicate option ID: " +
                            id);

                        continue;
                    }

                    options.Add(definition);

                    Log.Out(
                        "[SandboxOptionsFramework] Loaded option: " +
                        name + " (" + id + ")");
                }
            }
            catch (Exception ex)
            {
                Log.Error(
                    "[SandboxOptionsFramework] Failed to read XML file: " +
                    filePath + "\n" + ex);
            }

            return options;
        }

        private static bool Validate(
            SandboxOptionDefinition option)
        {
            switch (option.Type)
            {
                case "boolean":
                    return option.DefaultValue == "true" ||
                           option.DefaultValue == "false";

                case "list":
                    return option.Values.Count > 0 &&
                           option.Values.Contains(
                               option.DefaultValue);

                case "integer":
                    int integerValue;

                    return int.TryParse(
                        option.DefaultValue,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out integerValue);

                case "float":
                    float floatValue;

                    return float.TryParse(
                        option.DefaultValue,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out floatValue);

                default:
                    return false;
            }
        }
    }
}
