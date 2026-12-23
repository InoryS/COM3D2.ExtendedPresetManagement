# COM3D2.ExtendedPresetManagement
This is a simple plugin for COM3D2 / COM3D2.5 that allows users to organize presets into folders and switch into them on the fly and allows the saving of presets to anywhere, with any name.

# Highlights #

- Allows the usage of folders within the Preset folder to organize presets
- Small In-game UI that shows up when you're on the preset panel that allows you to easily and quickly change folders
- Robust saving allowing you to overwrite, rename and replace presets to wherever you want (the default, can be changed in the configuration).
- Works on both COM3D2 (2.x, Unity 5.6.4) and COM3D2.5 (3.x, Unity 2022.3)

# Installation #
This is a BepInEx plugin, so the dll file found in the release section goes into `BepInEx/plugins`.

- COM3D2 (2.x): use the `COM3D2` build (`bin/Release/COM3D2/net35/COM3D2.ExtendedPresetManagement.dll`)
- COM3D2.5 (3.x): use the `COM3D25` build (`bin/Release/COM3D25/net48/COM3D2.ExtendedPresetManagement.dll`)

# Usage # 

1. Make new folders in your preset folder (pressing the button from the directory changer will take you there)
2. Place or save your presets inside.
3. Press the Refresh button to load new folders and presets.
4. Enjoy.

# Build #

Requires the .NET SDK (10.x recommended). Dependencies are restored from NuGet
(`COM3D2.GameLibs`, `UnityEngine.Modules`, `BepInEx.Core`); no local game DLLs are needed.

| Configuration | Game | Target |
| --- | --- | --- |
| `COM3D2-Debug` / `COM3D2-Release` | COM3D2 2.x (Unity 5.6.4) | `net35` |
| `COM3D25_UNITY_2022-Debug` / `COM3D25_UNITY_2022-Release` | COM3D2.5 3.x (Unity 2022.3) | `net48` |

```bash
dotnet build COM3D2.ExtendedPresetManagement.sln -c COM3D2-Release
dotnet build COM3D2.ExtendedPresetManagement.sln -c COM3D25_UNITY_2022-Release
```

Outputs:

- `COM3D2.ExtendedPresetManagement/bin/Release/COM3D2/net35/COM3D2.ExtendedPresetManagement.dll`
- `COM3D2.ExtendedPresetManagement/bin/Release/COM3D25/net48/COM3D2.ExtendedPresetManagement.dll`

The GitHub Actions workflow (`.github/workflows/auto_build.yml`) builds both configurations and uploads the DLLs as artifacts.

# Release #

The version number lives in one place: the `PluginVersion` constant in `Main.cs`. The csproj derives the
assembly version from it, and the release workflow refuses to publish if the tag does not match it.

1. Bump `PluginVersion` in `COM3D2.ExtendedPresetManagement/Main.cs` and commit.
2. Tag and push: `git tag v1.6.0 && git push origin v1.6.0`.
3. `.github/workflows/release.yml` builds both configurations, packages
   `COM3D2.ExtendedPresetManagement-COM3D2-<version>.zip` and
   `COM3D2.ExtendedPresetManagement-COM3D25-<version>.zip` (each containing
   `BepInEx/plugins/COM3D2.ExtendedPresetManagement.dll` + `README.md`) and creates a GitHub release.

Re-running an existing tag (or an old tag without these files) is possible from the Actions tab via
`workflow_dispatch`; `regenerate_notes` controls whether the release body is overwritten.
A hand-written release body can be placed at `.github/release-notes/<tag>.md` and takes precedence over the template.

# Changes in this fork (1.6.1) #

- **Fixed: COM3D2.5 physics breakage (UnitySynchronizationContext replacement)**
  The plugin used to keep a static `SaveFileDialog` instance. Mono's WinForms installs
  `WindowsFormsSynchronizationContext` as soon as a Control (FileDialog included) is constructed,
  which replaces Unity's `UnitySynchronizationContext` and breaks `await` continuations on the main
  thread (e.g. MagicaCloth2 cloth builds on COM3D2.5 never finish, so KCES2 hair/cloth physics dies).
  The dialog is now created lazily and `SynchronizationContext.Current` is saved/restored around it.
- **Fixed: `CharacterMgr.PresetSave` transpiler on COM3D2.5**
  The old transpiler hardcoded local variable index 5 (the generated file name in 2.x). In 3.x the
  locals shifted (file name = 4, preset directory = 5), so the chosen file name was overwritten and
  Save-As ignored the name typed in the dialog. The transpiler now reads both local operands from the
  matched instructions, and the dialog / cancel handling moved to a `PresetSave` prefix (cancel now
  skips saving instead of writing an invalid path). The property getter lookup was also fixed
  (`PresetDirectory` instead of `get_PresetDirectory`, which made the old matcher match any call).
- **Fixed: PropMyItem integration**
  The old transpiler matched `PropMyItem.Update()` IL that no longer exists in current PropMyItem
  versions, and PropMyItem is usually loaded after this plugin. The plugin now resolves
  `COM3D2.PropMyItem.Plugin.PropMyItem` lazily and reads `_isVisible` in an `OnGUI` prefix.
- **ExternalPreset / ExternalSaveData integration**
  Now resolved at runtime by assembly/type name instead of compile-time references, so the project builds
  with NuGet packages only and keeps working if the Sybaris plugin is missing.
- **1.6.1: no per-frame type polling**
  Optional integrations are resolved once at Awake (`Assembly.Load` by name, which lets SybarisLoader
  resolve the Sybaris managed DLLs) and afterwards only on `AppDomain.AssemblyLoad`, instead of
  calling `AccessTools.TypeByName` every frame. The old retry loop spammed
  `AccessTools.TypeByName: Could not find type named ...` warnings and triggered
  `ReflectionTypeLoadException` logs from scanning every type of every loaded assembly.
- **Project modernization**
  SDK-style project with dual build matrix (COM3D2 2.x / COM3D2.5), NuGet game libs, GitHub Actions
  workflow; removed the old `.NET 3.5` project, hardcoded assembly paths and the unused
  `SecurityPermission` / `UnverifiableCode` attributes.

Enjoy and don't abuse your meidos!
