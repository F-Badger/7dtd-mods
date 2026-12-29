# Sandbox Options Framework

A guide for mod authors who want to add settings to the **Mods** tab in the 7 Days to Die Sandbox Options menu.

**Every setting is a list of strings.** There are no Boolean, integer, or float option types in the XML format. If a setting represents a Boolean, number, or another data type, define its possible values as strings and convert the selected string to the type you need in your own mod code.

The framework discovers option definitions from each mod's `Config/SandboxOptions.xml`, displays them in the Mods tab, and saves the player's selections when they use the normal Sandbox Options **Save** button. Your mod reads the selected string through `ModSandboxOptionStore.GetString`.

## 1. Requirements

Your mod must:

1. Be installed as a normal folder inside the game's `Mods` directory.
2. Include a `Config/SandboxOptions.xml` file.
3. Declare a dependency on `SandboxOptionsFramework` in `ModInfo.xml`.
4. Reference `SandboxOptionsFramework.dll` in your C# project if your code needs to read the selected values.

Install the Sandbox Options Framework mod alongside your mod. The framework must be present for the extra tab and option controls to be available.

## 2. Add the option definition file

Create this folder and file inside your mod:

```text
Mods/
├── SandboxOptionsFramework/
│   └── ...
└── MyExampleMod/
    ├── ModInfo.xml
    ├── MyExampleMod.dll
    └── Config/
        └── SandboxOptions.xml
```

The folder name `MyExampleMod` is important: the framework uses the mod folder name as the mod ID when loading options and saving values. Your C# code must use that exact same ID.

Use this XML structure:

```xml
<?xml version="1.0" encoding="utf-8"?>
<SandboxOptions>
  <Option id="EnableFeature" name="Enable Example Feature" type="list" default="true">
    <Value>true</Value>
    <Value>false</Value>
  </Option>

  <Option id="Difficulty" name="Feature Difficulty" type="list" default="Normal">
    <Value>Easy</Value>
    <Value>Normal</Value>
    <Value>Hard</Value>
  </Option>

  <Option id="SpawnCount" name="Number of spawned entities" type="list" default="5">
    <Value>1</Value>
    <Value>5</Value>
    <Value>10</Value>
    <Value>20</Value>
  </Option>

  <Option id="SpawnMultiplier" name="Spawn multiplier" type="list" default="1.0">
    <Value>0.5</Value>
    <Value>1.0</Value>
    <Value>1.5</Value>
    <Value>2.0</Value>
  </Option>
</SandboxOptions>
```

Each option is shown as a selection list containing the `Value` strings you provide. This applies even when the setting represents a Boolean, integer, or float.

### Option attributes

Every `Option` element must have all four attributes:

| Attribute | Required | Meaning |
| --- | --- | --- |
| `id` | Yes | Stable code-facing identifier. Use it when reading the value in C#. |
| `name` | Yes | Human-readable label displayed in the Sandbox Options tab. |
| `type` | Yes | Must be `list`. |
| `default` | Yes | String selected when no saved value exists, and the fallback if a saved value is not in the current list. |

Keep IDs unique within your mod. IDs are compared without case sensitivity by the XML reader. Avoid changing an ID after players have saved settings against it: the saved value is stored under that ID, so changing it makes the framework treat it as a new option.

### List values

- Every option must use `type="list"`.
- Add one or more `Value` child elements.
- Each `Value` is a string. The framework does not interpret it as a Boolean, integer, float, or any other type.
- The `default` attribute must exactly match one of the `Value` strings.
- Values are trimmed of leading and trailing whitespace when loaded.
- The selected value returned to your code is the text of the selected `Value`.

For a Boolean setting, use strings such as `true` and `false`, or `On` and `Off`. For numeric settings, list the allowed numbers as strings, such as `1`, `5`, and `10`. Your mod performs any conversion after reading the selected string.

## 3. Add the framework dependency

Add the framework dependency to your mod's `ModInfo.xml`:

```xml
<xml>
    <Name value="MyExampleMod" />
    <DisplayName value="My Example Mod" />
    <Description value="Description of your mod." />
    <Author value="Your Name" />
    <Version value="1.0.0" />
    <Dependencies>
        <Dependency name="SandboxOptionsFramework" />
    </Dependencies>
</xml>
```

The dependency name must match the installed framework mod's folder/name.

## 4. Reference the framework from your C# project

If your mod is written in C#, add a reference to `SandboxOptionsFramework.dll` and make sure the compiler can find it.

For an MSBuild project, the reference is conceptually:

```xml
<Reference Include="SandboxOptionsFramework">
  <HintPath>PATH_TO_GAME_MODS\SandboxOptionsFramework\SandboxOptionsFramework.dll</HintPath>
  <Private>False</Private>
</Reference>
```

Replace the hint path with the actual location of the framework DLL on your development machine. Keep `Private` set to `False` so your mod build does not bundle a second copy of the framework assembly. The framework itself must be installed in the game's Mods directory.

In source files that access the store, add:

```csharp
using SandboxOptionsFramework;
```

## 5. Read and convert the selected value in C#

Use the static `ModSandboxOptionStore.GetString` method. Pass your mod folder name, the option's XML `id`, and a fallback string:

```csharp
string difficulty = ModSandboxOptionStore.GetString(
    "MyExampleMod",
    "Difficulty",
    "Normal");
```

The framework always returns a string. It does not convert the value for you. Your mod is responsible for parsing or interpreting it.

### Convert a Boolean string

If the XML list contains `true` and `false`:

```csharp
string rawEnabled = ModSandboxOptionStore.GetString(
    "MyExampleMod", "EnableFeature", "true");

bool enabled;
if (!Boolean.TryParse(rawEnabled, out enabled))
    enabled = true; // Safe fallback for invalid text.
```

### Convert an integer string

If the XML list contains values such as `1`, `5`, and `10`:

```csharp
using System.Globalization;

string rawCount = ModSandboxOptionStore.GetString(
    "MyExampleMod", "SpawnCount", "5");

int spawnCount;
if (!Int32.TryParse(rawCount, NumberStyles.Integer,
    CultureInfo.InvariantCulture, out spawnCount))
{
    spawnCount = 5;
}
```

### Convert a float string

If the XML list contains values such as `0.5`, `1.0`, and `2.0`:

```csharp
using System.Globalization;

string rawMultiplier = ModSandboxOptionStore.GetString(
    "MyExampleMod", "SpawnMultiplier", "1.0");

float multiplier;
if (!Single.TryParse(rawMultiplier, NumberStyles.Float,
    CultureInfo.InvariantCulture, out multiplier))
{
    multiplier = 1.0f;
}
```

Use invariant culture for numeric values so that the decimal separator is interpreted consistently, regardless of the player's locale.

### Complete example

```csharp
using System;
using System.Globalization;
using SandboxOptionsFramework;

namespace MyExampleMod
{
    public static class MyModSettings
    {
        private const string ModId = "MyExampleMod";

        public static bool FeatureEnabled
        {
            get
            {
                string raw = ModSandboxOptionStore.GetString(
                    ModId, "EnableFeature", "true");
                bool value;
                return Boolean.TryParse(raw, out value) && value;
            }
        }

        public static string Difficulty
        {
            get
            {
                return ModSandboxOptionStore.GetString(
                    ModId, "Difficulty", "Normal");
            }
        }

        public static int SpawnCount
        {
            get
            {
                string raw = ModSandboxOptionStore.GetString(
                    ModId, "SpawnCount", "5");
                int value;
                return Int32.TryParse(raw, NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out value) ? value : 5;
            }
        }

        public static float SpawnMultiplier
        {
            get
            {
                string raw = ModSandboxOptionStore.GetString(
                    ModId, "SpawnMultiplier", "1.0");
                float value;
                return Single.TryParse(raw, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out value) ? value : 1.0f;
            }
        }
    }
}
```

Your mod can then use these properties in its own gameplay logic. The framework does not automatically change your mod's gameplay. It provides the UI and stores the player's string selections; your mod is responsible for reading, converting, validating, and applying those choices.

## 6. Store API

The option store exposes string-based methods:

| Method | Return type | Purpose |
| --- | --- | --- |
| `GetString(modId, id, fallback)` | `string` | Read the saved selection, or return the fallback if none is saved. |
| `SetString(modId, id, value)` | `void` | Write a string value to the mod's config file. |

For normal Sandbox Options use, the framework calls `SetString` when the player presses the vanilla Save button. Mod authors generally only need `GetString` to read the selection. If you call `SetString` yourself, ensure the value is one of the strings declared for that option.

## 7. How saving and loading work

- When the Sandbox Options UI is set up, the framework scans the game's `Mods` directory for each mod's `Config/SandboxOptions.xml`.
- It loads valid list definitions and creates a selection control for each one.
- When the menu opens, each entry loads its saved string. If there is no saved value, the XML `default` is used.
- If a previously saved value is no longer present in the list, the framework displays the option's current default.
- Changing an option marks the Sandbox Options menu as having unsaved changes.
- The player's normal Sandbox Options **Save** button saves the framework's mod-option entries. Changing an option without pressing Save does not persist that change.
- Your mod reads the stored string by calling `ModSandboxOptionStore.GetString`.

The framework stores values separately from vanilla sandbox preset data, in one config file per mod:

```text
Mods/
└── SandboxOptionsFramework/
    └── Config/
        └── MyExampleMod.cfg
```

The filename is based on your mod folder name. Do not edit this file directly; use the store API to read values.

## 8. Validation and troubleshooting

If an option does not appear, check the following:

- The mod is installed directly under the game's `Mods` directory.
- The file path is exactly `YourModFolder/Config/SandboxOptions.xml`.
- The XML root element is exactly `SandboxOptions`.
- Each option has non-empty `id`, `name`, `type`, and `default` attributes.
- Every option uses `type="list"`. Other types such as `boolean`, `integer`, and `float` are rejected.
- Each option contains at least one non-empty `Value` element.
- The `default` string exactly matches one of that option's `Value` strings.
- There are no duplicate option IDs within the same XML file.
- Your mod folder name used in the C# `ModId` constant matches the actual folder name exactly.
- The framework mod is installed and enabled, and your `ModInfo.xml` declares its dependency.

The framework writes diagnostic messages to the game log with the `[SandboxOptionsFramework]` prefix. These messages can help identify XML files that were found, options that were loaded, and invalid definitions.

## 9. Example mod

The repository includes an `ExampleMod` that demonstrates the list-only format and string conversion:

- `ExampleMod/Config/SandboxOptions.xml` defines the feature toggle as the string list `true`/`false`, and the test mode as a list of named strings.
- `ExampleMod/ExampleMod.cs` reads both settings with `GetString` and converts the Boolean string in the mod code.

Use it as a working reference when adding options to your own mod.

---

## Quick checklist

- [ ] Install Sandbox Options Framework.
- [ ] Create `YourMod/Config/SandboxOptions.xml`.
- [ ] Define every option using `type="list"`.
- [ ] Add one or more `Value` strings to each option.
- [ ] Set `default` to exactly one of the listed values.
- [ ] Add the framework dependency to `ModInfo.xml`.
- [ ] Reference `SandboxOptionsFramework.dll` if your C# code reads options.
- [ ] Read selections using `ModSandboxOptionStore.GetString`.
- [ ] Convert strings to Boolean, integer, float, enum, or other types inside your own mod code as needed.
- [ ] Test changing an option, pressing the vanilla Save button, and reopening Sandbox Options to confirm it persists.
