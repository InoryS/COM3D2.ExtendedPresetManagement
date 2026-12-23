# Note

This release ships two builds of the same plugin. **Download the one matching your game:**

- `COM3D2.ExtendedPresetManagement-COM3D2-{{VERSION}}.zip` — for COM3D2 (2.x, Unity 5.6), contains `COM3D2.ExtendedPresetManagement.dll`
- `COM3D2.ExtendedPresetManagement-COM3D25-{{VERSION}}.zip` — for COM3D2.5 (3.x, Unity 2022.3), contains `COM3D2.ExtendedPresetManagement.dll`

Install only one of them. Both packages use the same dll name as the old 1.5.x releases, so extracting one simply replaces the old file.

> **Upgrading from 1.5.x on COM3D2.5?**
> Older versions created a WinForms `SaveFileDialog` at startup, which replaced Unity's synchronization context and broke MagicaCloth2 hair/cloth physics on KCES2-imported outfits. This build creates the dialog lazily and restores the context, and also fixes Save-As ignoring the file name on COM3D2.5.

# Install

Extract the zip into your game root, so that the file ends up at:

```
COM3D2/BepInEx/plugins/COM3D2.ExtendedPresetManagement.dll        (COM3D2 build)
COM3D2.5/BepInEx/plugins/COM3D2.ExtendedPresetManagement.dll      (COM3D2.5 build)
```

Requirements: BepInEx 5.x. The optional integrations (ExternalPreset / ExternalSaveData and PropMyItem) are detected at runtime and skipped when those plugins are not installed.

# Usage

1. Open the preset panel in the edit scene; the "Preset Directory Changer" window appears.
2. Make folders inside your preset folder, put presets in them and pick a folder to browse it.
3. Saving a preset opens a file dialog by default; change `Save As By Default` / `Save Modifier` in `BepInEx/config/ExtendedPresetManagement.cfg` if you prefer the normal save.
4. Autosaves go to `Preset/Autosave` and follow the `[Autosave]` settings in the same config file.

See the [README](https://github.com/{{REPO}}/blob/main/README.md) for build instructions and fork details.

# Changes

{{CHANGELOG}}

**Full Changelog**: {{FULL_CHANGELOG_URL}}

<br>
<br>
<br>

# 说明

本次发布提供同一插件的两个版本，**请下载与你的游戏对应的那个**：

- `COM3D2.ExtendedPresetManagement-COM3D2-{{VERSION}}.zip` — 对应 COM3D2（2.x，Unity 5.6），内含 `COM3D2.ExtendedPresetManagement.dll`
- `COM3D2.ExtendedPresetManagement-COM3D25-{{VERSION}}.zip` — 对应 COM3D2.5（3.x，Unity 2022.3），内含 `COM3D2.ExtendedPresetManagement.dll`

只需安装其中一个。两个包的 dll 名与旧版 1.5.x 相同，解压覆盖即可升级。

> **COM3D2.5 从 1.5.x 升级注意**
> 旧版在启动时创建 WinForms `SaveFileDialog`，会把 Unity 的同步上下文替换掉，导致 KCES2 导入的头发/服装的 MagicaCloth2 物理失效。本版本改为懒创建对话框并恢复同步上下文，同时修复了 COM3D2.5 上「另存为」忽略文件名的问题。

# 安装

把 zip 解压到游戏根目录，最终文件位置应为：

```
COM3D2/BepInEx/plugins/COM3D2.ExtendedPresetManagement.dll        （COM3D2 版）
COM3D2.5/BepInEx/plugins/COM3D2.ExtendedPresetManagement.dll      （COM3D2.5 版）
```

前置条件：BepInEx 5.x。可选联动（ExternalPreset / ExternalSaveData、PropMyItem）在运行时探测，未安装时自动跳过。

# 使用

1. 在编辑场景打开预设面板，会出现「Preset Directory Changer」窗口。
2. 在预设目录里新建文件夹、放入预设，选择文件夹即可切换浏览。
3. 默认保存预设时会弹出文件对话框；可在 `BepInEx/config/ExtendedPresetManagement.cfg` 中修改 `Save As By Default` / `Save Modifier` 恢复普通保存。
4. 自动保存写入 `Preset/Autosave`，行为由同一配置文件的 `[Autosave]` 节控制。

构建说明与 fork 改动见 [README](https://github.com/{{REPO}}/blob/main/README.md)。

# 更改

{{CHANGELOG_ZH}}

**完整提交记录**：{{FULL_CHANGELOG_URL}}
