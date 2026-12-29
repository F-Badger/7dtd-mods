# Sandbox Options Framework

A guide for mod authors who want to add settings to the **Mods** tab in the 7 Days to Die Sandbox Options menu.

The framework discovers option definitions from each mod's `Config/SandboxOptions.xml`, displays supported options in the Mods tab, and saves the player's selections when they use the normal Sandbox Options **Save** button. Your mod reads those saved selections through `ModSandboxOptionStore`.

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
  <Option
    id="EnableFeature"
    name="Enable Example Feature"
    type="boolean"
    default="true" />

  <Option
    id="Difficulty"
    name="Feature Difficulty"
    type="list"
    default="Normal">
    <Value>Easy</Value>
    <Value>Normal</Value>
    <Value>Hard</Value>
  </Option>
</SandboxOptions>
```

### Option attributes

Every `Option` element must have all four attributes:

| Attribute | Required | Meaning |
| --- | --- | --- |
| `id` | Yes | Stable code-facing identifier. Use it when reading the value in C#. |
| `name` | Yes | Human-readable label displayed in the Sandbox Options tab. |
| `type` | Yes | The option type. See supported types below. |
| `default` | Yes | Value used when no saved value exists, and when a saved list value is no longer valid. |

Keep IDs unique within your mod. IDs are compared without case sensitivity by the XML reader. Avoid changing an ID after players have saved settings against it: the saved value is stored under that ID, so changing it makes the framework treat it as a new option.

### Boolean options

A Boolean option appears as an On/Off selection.

```xml
<Option
  id="EnableFeature"
  name="Enable Example Feature"
  type="boolean"
  default="true" />
```

The default must be exactly lowercase `true` or `false`.

Read it in C# with `GetBoolean`:

```csharp
bool enabled = ModSandboxOptionStore.GetBoolean(
    "MyExampleMod",
    "EnableFeature",
    true);
```

### List options

A list option appears as a selection containing the values you define. Put one or more `Value` elements inside the option.

```xml
<Option
  id="Difficulty"
  name="Feature Difficulty"
  type="list"
  default="Normal">
  <Value>Easy</Value>
  <Value>Normal</Value>
  <Value>Hard</Value>
</Option>
```

The default must exactly match one of the listed values. Read the selected item with `GetString`:

```csharp
string difficulty = ModSandboxOptionStore.GetString(
    "MyExampleMod",
    "Difficulty",
    "Normal");
```

The returned string is the selected `Value` text.

### Integer and float options — current limitation

The XML reader recognizes and validates `integer` and `float` definitions, and the store has `GetInteger` and `GetFloat` methods. However, the current Mods tab UI does **not** render integer or float controls. The UI currently supports only `boolean` and `list`. Integer and float entries are skipped with a warning in the game log.

Do not add integer or float options expecting them to appear in the menu until UI support for those control types has been implemented.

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

## 5. Read the player's selected values

Use the static `ModSandboxOptionStore` class. Pass:

1. Your mod folder name as the first argument.
2. The option's XML `id` as the second argument.
3. A fallback value as the third argument.

Available read methods:

| Method | Return type | Use |
| --- | --- | --- |
| `GetBoolean(modId, id, fallback)` | `bool` | Boolean setting |
| `GetString(modId, id, fallback)` | `string` | List selection |
| `GetInteger(modId, id, fallback)` | `int` | Integer value in the store API |
| `GetFloat(modId, id, fallback)` | `float` | Float value in the store API |

For the XML-driven menu in the current framework version, use `GetBoolean` and `GetString` for the supported Boolean and list controls.

### Complete example

For the XML above, a simple helper class in your mod could look like this:

```csharp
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
                return ModSandboxOptionStore.GetBoolean(
                    ModId,
                    "EnableFeature",
                    true);
            }
        }

        public static string Difficulty
        {
            get
            {
                return ModSandboxOptionStore.GetString(
                    ModId,
                    "Difficulty",
                    "Normal");
            }
        }
    }
}
```

Your mod can then use the settings wherever its own feature logic runs:

```csharp
if (MyModSettings.FeatureEnabled)
{
    string difficulty = MyModSettings.Difficulty;

    if (difficulty == "Hard")
    {
        // Apply your mod's hard-mode behaviour.
    }
}
```

The framework does not automatically change your mod's gameplay. It provides the UI and stores the player's choices; your mod is responsible for reading those choices and applying the corresponding behaviour.

## 6. How saving and loading work

- When the Sandbox Options UI is set up, the framework scans the game's `Mods` directory for each mod's `Config/SandboxOptions.xml`.
- It creates the Mods tab entries from valid Boolean and list definitions.
- When the menu opens, each entry loads its saved value. If there is no saved value, the XML `default` is used.
- Changing an option marks the Sandbox Options menu as having unsaved changes.
- The player's normal Sandbox Options **Save** button saves the framework's mod-option entries. Changing an option without pressing Save does not persist that change.
- Your mod reads the stored value by calling the appropriate `ModSandboxOptionStore.Get...` method.

The framework stores values separately from vanilla sandbox preset data, in one config file per mod:

```text
Mods/
└── SandboxOptionsFramework/
    └── Config/
        └── MyExampleMod.cfg
```

The filename is based on your mod folder name. Do not edit this file directly; use the store API to read values.

## 7. Validation rules and troubleshooting

If an option does not appear, check the following:

- The mod is installed directly under the game's `Mods` directory.
- The file path is exactly `YourModFolder/Config/SandboxOptions.xml`.
- The XML root element is exactly `SandboxOptions`.
- Each option has non-empty `id`, `name`, `type`, and `default` attributes.
- The type is one of `boolean`, `list`, `integer`, or `float`. Remember that only Boolean and list controls currently appear in the UI.
- A Boolean default is lowercase `true` or `false`.
- A list has at least one non-empty `Value`, and its default exactly matches one of those values.
- There are no duplicate option IDs within the same XML file.
- Your mod folder name used in the C# `ModId` constant matches the actual folder name exactly.
- The framework mod is installed and enabled, and your `ModInfo.xml` declares its dependency.

The framework writes diagnostic messages to the game log with the `[SandboxOptionsFramework]` prefix. These messages can help identify XML files that were found, options that were loaded, invalid definitions, and unsupported UI types.

## 8. Example mod

The repository includes an `ExampleMod` that demonstrates the XML format and reading saved values:

- `ExampleMod/Config/SandboxOptions.xml` defines a Boolean and a list option.
- `ExampleMod/ExampleMod.cs` reads them using `ModSandboxOptionStore.GetBoolean` and `GetString`.

Use it as a small working reference when adding options to your own mod.

---

## Quick checklist

- [ ] Install Sandbox Options Framework.
- [ ] Create `YourMod/Config/SandboxOptions.xml`.
- [ ] Add Boolean and/or list options with unique IDs and valid defaults.
- [ ] Add the framework dependency to `ModInfo.xml`.
- [ ] Reference `SandboxOptionsFramework.dll` if your C# code reads options.
- [ ] Read values using your exact mod folder name and option IDs.
- [ ] Use the values in your mod's gameplay logic.
- [ ] Test changing an option, pressing the vanilla Save button, and reopening Sandbox Options to confirm it persists.
