using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;
using System.Windows.Forms;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExtendedPresetManagement
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Main : BaseUnityPlugin
	{
		public const string PluginGuid = "ExtendedPresetManagement";
		public const string PluginName = "ExtendedPresetManagement";
		public const string PluginVersion = "1.6.0";

		public static Harmony harmony;
		public static Main @this2;
		public static PresetMgr @this3;
		public static CharacterMgr @this4;
		public static PresetButtonCtrl @this5;
		public static string CustomPresetDirectory = null;
		public static string OriginalPresetDirectory = null;
		public static string PreviousPresetDirectory = null;
		public static bool PresetPanelOpen = false;
		public static bool RunOnce = true;
		public static string[] PresetFolders;

		public static bool PMIUIStatus = false;
		private static bool ViewMode;

		private static bool IsAutoSaving;

		// Full path (directory + file name) chosen for the save that is currently running.
		// Set by PresetSavePrefix, consumed by PresetSaveTranspiler, cleared when PresetSave returns.
		private static string PendingSavePath;

		internal static ManualLogSource BepLogger;

		private static ConfigEntry<bool> SaveAsDefault;
		private static ConfigEntry<KeyboardShortcut> SaveModifier;
		private static ConfigEntry<bool> AutoSave;
		private static ConfigEntry<bool> AutoSaveText;
		private static ConfigEntry<float> AutoSaveInterval;
		private static ConfigEntry<int> MaximumAutoSaves;

		internal static ConfigEntry<float> UIWidthMult;
		internal static ConfigEntry<float> UIHeightMult;

		private static IEnumerator AutoSaver;
		private static CountDownText ScreenText;
		private static Maid CurrentMaid;

		void Awake()
		{
			@this2 = this;
			BepLogger = Logger;

			SaveAsDefault = Config.Bind("General", "Save As By Default", true, "This denotes whether the save as prompt (save file dialog) is opened by default when you save a preset. Setting it to false will save presets normally unless you hold the Save Modifer key.");

			SaveModifier = Config.Bind("General", "Save Modifier", new KeyboardShortcut(KeyCode.LeftControl), "Holding this key while saving will cause the game to save normally if Save as By Default is true. Otherwise, it will do the opposite.");

			AutoSave = Config.Bind("Autosave", "Use Autosaves", true, "Whether or not the system will autosave.");

			AutoSave.SettingChanged += (obj, arg) =>
			{
				if (!AutoSave.Value)
				{
					if (AutoSaver != null)
					{
						StopCoroutine(AutoSaver);
						AutoSaver = null;
					}

					if (ScreenText != null)
					{
						ScreenText.SetState(false);
					}
				}
				else
				{
					if (SceneManager.GetActiveScene().name.Equals("SceneEdit"))
					{
						AutoSaver = AutoSaveCo();
						StartCoroutine(AutoSaver);

						if (ScreenText == null)
						{
							ScreenText = new CountDownText();
						}
					}
				}
			};

			AutoSaveInterval = Config.Bind("Autosave", "Save Interval", 300f, "The time between auto saves in seconds! The lowest possible value is 60, values below 60 will be ignored and 60 will be used. The save interval is only used after the current save wait interval has finished.");

			MaximumAutoSaves = Config.Bind("Autosave", "Max Number of Autosaves Kept", 50, "When the number of autosaves breaches this limit, we'll delete the oldest presets until we are once again under the limit.");

			AutoSaveText = Config.Bind("Autosave", "Show Autosave Text", true, "Whether the autosave countdown text will appear on screen.");

			UIWidthMult = Config.Bind("UI", "UI Width Multiplier (Requires Restart)", 1f, "Incase the size of your UI isn't ideal.");
			UIHeightMult = Config.Bind("UI", "UI Height Multiplier (Requires Restart)", 1f, "Incase the size of your UI isn't ideal.");

			SceneManager.sceneLoaded += (s, e) =>
			{
				if (s.name.Equals("SceneEdit"))
				{
					if (AutoSave.Value)
					{
						AutoSaver = AutoSaveCo();
						StartCoroutine(AutoSaver);

						if (ScreenText == null)
						{
							ScreenText = new CountDownText();
						}
					}
				}
				else
				{
					if (AutoSave.Value)
					{
						if (AutoSaver != null)
						{
							StopCoroutine(AutoSaver);
							AutoSaver = null;
						}

						if (ScreenText != null)
						{
							ScreenText.SetState(false);
						}
					}
				}
			};

			// We set our patcher so we can call it back and patch dynamically as needed.
			harmony = Harmony.CreateAndPatchAll(typeof(Main), PluginGuid);

			// Optional integrations: resolve the third-party plugin types at runtime so the
			// plugin keeps working (and building) when they are missing or loaded later.
			PMIPatch.Initialize(harmony);
			ExPresetPatch.Initialize(harmony);
			PMIPatch.TryApply();
			ExPresetPatch.TryApply();

			BepLogger.LogInfo($"{PluginName} {PluginVersion} loaded.");
		}

		void Update()
		{
			// PropMyItem is often loaded after this plugin; keep retrying until its type is available.
			if (!PMIPatch.Applied)
			{
				PMIPatch.TryApply();
			}

			if (!ExPresetPatch.Applied)
			{
				ExPresetPatch.TryApply();
			}
		}

		void OnGUI()
		{
			if (PresetPanelOpen == true && ViewMode == false)
			{
				if (RunOnce)
				{
					if (Main.OriginalPresetDirectory == null)
					{
						_ = this4.PresetDirectory;
					}

					PresetFolders = Directory.GetDirectories(Main.OriginalPresetDirectory, "*", SearchOption.AllDirectories);

					RunOnce = false;
				}

				MyUI.Start();
			}
			else if (PMIUIStatus)
			{
				if (RunOnce)
				{
					if (Main.OriginalPresetDirectory == null)
					{
						_ = this4.PresetDirectory;
					}

					PresetFolders = Directory.GetDirectories(Main.OriginalPresetDirectory, "*", SearchOption.AllDirectories);
				}

				MyUI.Start(true);
			}
			else
			{
				if (!RunOnce)
				{
					RunOnce = true;
				}
			}
		}

		private static IEnumerator AutoSaveCo()
		{
#if DEBUG
			BepLogger.LogDebug("CoRoutine Engaged...");
#endif

			while (true)
			{
				yield return new WaitForSecondsRealtime(Math.Max(AutoSaveInterval.Value, 60) - 6);

				if (AutoSaveText.Value && ScreenText != null)
				{
					ScreenText.SetState(true);

					int i = 6;

					while (i-- != 0)
					{
						ScreenText.Text = $"Autosaving in {i + 1} seconds...";

						if (i + 1 > 4)
						{
							ScreenText.Color = Color.green;
						}
						else if (i + 1 > 2)
						{
							ScreenText.Color = Color.yellow;
						}
						else
						{
							ScreenText.Color = Color.red;
						}

						yield return new WaitForSecondsRealtime(1);
					}
				}
				else
				{
					yield return new WaitForSecondsRealtime(6);
				}

				if (this4 != null && CurrentMaid != null)
				{
					IsAutoSaving = true;
					try
					{
						this4.PresetSave(CurrentMaid, CharacterMgr.PresetType.All);
					}
					catch (Exception e)
					{
						BepLogger.LogError($"Autosave failed: {e}");
					}
					finally
					{
						IsAutoSaving = false;
					}
				}

				if (ScreenText != null)
				{
					ScreenText.SetState(false);
				}
			}
		}

		[HarmonyPatch(typeof(PresetMgr), "OpenPresetPanel")]
		[HarmonyPatch(typeof(PresetMgr), "ClosePresetPanel")]
		[HarmonyPostfix]
		static void PresetPanelStatusChanged(PresetMgr __instance)
		{
			GameObject presetPanel = AccessTools.Field(typeof(PresetMgr), "m_goPresetPanel").GetValue(__instance) as GameObject;
			PresetPanelOpen = presetPanel != null && presetPanel.activeSelf;

			this3 = __instance;
		}

		[HarmonyPatch(typeof(SceneEdit), "FromView")]
		[HarmonyPostfix]
		static void FromView()
		{
			ViewMode = false;
		}

		[HarmonyPatch(typeof(SceneEdit), "ToView")]
		[HarmonyPostfix]
		static void ToView()
		{
			ViewMode = true;
		}

		[HarmonyPatch(typeof(SceneEdit), "OnDestroy")]
		[HarmonyPrefix]
		static void ExitingEditMode()
		{
			PresetPanelOpen = false;
			ViewMode = false;
		}

		[HarmonyPatch(typeof(CharacterMgr), "Awake")]
		[HarmonyPostfix]
		static void InstanceSaver(CharacterMgr __instance)
		{
			this4 = __instance;
		}

		[HarmonyPatch(typeof(PresetButtonCtrl), "Init")]
		[HarmonyPostfix]
		static void InstanceSaver2(PresetButtonCtrl __instance, Maid __1)
		{
			this5 = __instance;
			// PresetButtonCtrl.m_maid is private in the game assembly, so remember the maid
			// from Init() instead of reading the field directly.
			CurrentMaid = __1;
		}

		[HarmonyPatch(typeof(CharacterMgr), "PresetDirectory", MethodType.Getter)]
		[HarmonyPrefix]
		static bool PatchPresetDirectoryGetter(CharacterMgr __instance, ref string __result)
		{
			this4 = __instance;

			if (OriginalPresetDirectory == null)
			{
				OriginalPresetDirectory = Path.Combine(GameMain.Instance.SerializeStorageManager.StoreDirectoryPath, "Preset");
			}

			if (CustomPresetDirectory == null || CustomPresetDirectory == "")
			{
				return true;
			}

			__result = CustomPresetDirectory;
			return false;
		}

		/// <summary>
		/// Decides where the preset goes before the game writes it. When "save as" is active the
		/// dialog is shown here; when the user cancels, the original PresetSave is skipped.
		/// </summary>
		[HarmonyPatch(typeof(CharacterMgr), nameof(CharacterMgr.PresetSave))]
		[HarmonyPrefix]
		static bool PresetSavePrefix(CharacterMgr __instance, Maid __0, CharacterMgr.PresetType __1, ref CharacterMgr.Preset __result)
		{
			PendingSavePath = null;

			bool saveAsActive = (SaveAsDefault.Value ^ SaveModifier.Value.IsPressed()) || IsAutoSaving;
			if (!saveAsActive)
			{
				return true;
			}

			try
			{
				string currentDirectory = __instance.PresetDirectory;

				if (IsAutoSaving)
				{
					string baseDirectory = IsNullOrWhiteSpace(OriginalPresetDirectory) ? currentDirectory : OriginalPresetDirectory;
					string autoSaveDirectory = Path.Combine(baseDirectory, "Autosave");
					CleanupAutoSaves(autoSaveDirectory);

					PendingSavePath = Path.Combine(autoSaveDirectory, BuildDefaultPresetFileName(__0));
					PreviousPresetDirectory = currentDirectory;
					CustomPresetDirectory = autoSaveDirectory;
					return true;
				}

				string defaultFileName = BuildDefaultPresetFileName(__0);
				string chosenPath = ShowSaveDialog(defaultFileName, currentDirectory);
				if (IsNullOrWhiteSpace(chosenPath))
				{
					// Cancelled: do not save anything.
					__result = null;
					return false;
				}

				string directory = Path.GetDirectoryName(chosenPath);
				if (IsNullOrWhiteSpace(directory))
				{
					chosenPath = Path.Combine(currentDirectory, Path.GetFileName(chosenPath));
					directory = currentDirectory;
				}

				PendingSavePath = chosenPath;
				PreviousPresetDirectory = currentDirectory;
				CustomPresetDirectory = directory;
				return true;
			}
			catch (Exception e)
			{
				BepLogger.LogError($"PresetSavePrefix failed, falling back to a normal save: {e}");
				PendingSavePath = null;
				PreviousPresetDirectory = null;
				return true;
			}
		}

		/// <summary>
		/// Restores the preset directory if PresetSave throws before reaching its return sequence.
		/// </summary>
		[HarmonyPatch(typeof(CharacterMgr), nameof(CharacterMgr.PresetSave))]
		[HarmonyFinalizer]
		static Exception PresetSaveFinalizer(Exception __exception)
		{
			RestorePresetDirectoryAfterSave();
			return __exception;
		}

		/// <summary>
		/// Rewrites the two locals that hold the generated file name and the preset directory so
		/// the game writes the file to the path chosen in <see cref="PresetSavePrefix"/>.
		/// Works with both COM3D2 (Unity 5.6) and COM3D2.5 (Unity 2022.3) local layouts: the
		/// local indexes are read from the matched instructions instead of being hardcoded.
		/// </summary>
		[HarmonyPatch(typeof(CharacterMgr), nameof(CharacterMgr.PresetSave))]
		[HarmonyTranspiler]
		static IEnumerable<CodeInstruction> CodeTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			var matcher = new CodeMatcher(instructions);

			MethodInfo presetDirectoryGetter = AccessTools.PropertyGetter(typeof(CharacterMgr), nameof(CharacterMgr.PresetDirectory));
			if (presetDirectoryGetter == null)
			{
				BepLogger.LogError("PresetSave transpiler: CharacterMgr.PresetDirectory getter not found; save-as disabled.");
				return instructions;
			}

			// In PresetSave:
			//   string f_strSrc = ...;                     // stloc.s <fileNameLocal>  (instruction right before the match)
			//   string presetDirectory = PresetDirectory;  // ldarg.0; call get_PresetDirectory; stloc.s <directoryLocal>
			matcher.MatchForward(false,
				new CodeMatch(OpCodes.Ldarg_0),
				new CodeMatch(OpCodes.Call, presetDirectoryGetter),
				new CodeMatch(OpCodes.Stloc_S));

			if (matcher.IsInvalid || matcher.Pos < 1)
			{
				BepLogger.LogError("PresetSave transpiler: could not locate the PresetDirectory assignment; save-as disabled.");
				return instructions;
			}

			CodeInstruction directoryStore = matcher.InstructionAt(2);
			CodeInstruction fileNameStore = matcher.InstructionAt(-1);

			if ((fileNameStore.opcode != OpCodes.Stloc_S && fileNameStore.opcode != OpCodes.Stloc) || fileNameStore.operand == null)
			{
				BepLogger.LogError("PresetSave transpiler: could not locate the generated preset file name local; save-as disabled.");
				return instructions;
			}

			object directoryLocal = directoryStore.operand;
			object fileNameLocal = fileNameStore.operand;

			// Insert right after "stloc.s <directoryLocal>":
			//   fullPath = GetPendingSavePath(fileNameLocal, this)       // null when not saving as
			//   directoryLocal = ResolveSaveDirectory(fullPath, directoryLocal)
			//   fileNameLocal  = ResolveSaveFileName(fullPath, fileNameLocal)
			matcher.Advance(3).Insert(
				new CodeInstruction(OpCodes.Ldloc_S, fileNameLocal),
				new CodeInstruction(OpCodes.Ldarg_0),
				Transpilers.EmitDelegate<Func<string, CharacterMgr, string>>(GetPendingSavePath),
				new CodeInstruction(OpCodes.Dup),
				new CodeInstruction(OpCodes.Ldloc_S, directoryLocal),
				Transpilers.EmitDelegate<Func<string, string, string>>(ResolveSaveDirectory),
				new CodeInstruction(OpCodes.Stloc_S, directoryLocal),
				new CodeInstruction(OpCodes.Ldloc_S, fileNameLocal),
				Transpilers.EmitDelegate<Func<string, string, string>>(ResolveSaveFileName),
				new CodeInstruction(OpCodes.Stloc_S, fileNameLocal));

			// Restore the previous preset directory right before the preset is returned.
			var restoreMatcher = new CodeMatcher(matcher.InstructionEnumeration())
				.MatchForward(false,
					new CodeMatch(OpCodes.Ldloc_0),
					new CodeMatch(OpCodes.Ret));

			if (restoreMatcher.IsInvalid)
			{
				BepLogger.LogError("PresetSave transpiler: could not locate the return sequence; preset directory restore disabled.");
				return matcher.InstructionEnumeration();
			}

			restoreMatcher.Insert(Transpilers.EmitDelegate<Action>(RestorePresetDirectoryAfterSave));
			return restoreMatcher.InstructionEnumeration();
		}

		private static string GetPendingSavePath(string defaultFileName, CharacterMgr characterMgr)
		{
			return PendingSavePath;
		}

		private static string ResolveSaveDirectory(string fullPath, string fallbackDirectory)
		{
			if (string.IsNullOrEmpty(fullPath))
			{
				return fallbackDirectory;
			}

			string directory = Path.GetDirectoryName(fullPath);
			return string.IsNullOrEmpty(directory) ? fallbackDirectory : directory;
		}

		private static string ResolveSaveFileName(string fullPath, string fallbackFileName)
		{
			if (string.IsNullOrEmpty(fullPath))
			{
				return fallbackFileName;
			}

			string fileName = Path.GetFileName(fullPath);
			return string.IsNullOrEmpty(fileName) ? fallbackFileName : fileName;
		}

		private static void RestorePresetDirectoryAfterSave()
		{
			if (PreviousPresetDirectory != OriginalPresetDirectory && PreviousPresetDirectory != null)
			{
				CustomPresetDirectory = PreviousPresetDirectory;
				PreviousPresetDirectory = null;
			}
			else if (PreviousPresetDirectory == OriginalPresetDirectory)
			{
				CustomPresetDirectory = null;
				PreviousPresetDirectory = null;
			}

			PendingSavePath = null;
		}

		private static string BuildDefaultPresetFileName(Maid maid)
		{
			string name = "pre_" + maid.status.lastName + maid.status.firstName + "_" + DateTime.Now.ToString("yyyyMMddHHmmss");
			name = UTY.FileNameEscape(name);
			return name + ".preset";
		}

		private static void CleanupAutoSaves(string directory)
		{
			try
			{
				if (IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
				{
					return;
				}

				List<string> autoSavedFiles = Directory.GetFiles(directory, "*.preset")
					.OrderByDescending(file => File.GetCreationTimeUtc(file))
					.ToList();

				while (autoSavedFiles.Count > MaximumAutoSaves.Value)
				{
					string oldest = autoSavedFiles[autoSavedFiles.Count - 1];
					autoSavedFiles.RemoveAt(autoSavedFiles.Count - 1);

					if (File.Exists(oldest))
					{
						File.Delete(oldest);
					}

					string extraData = oldest + ".expreset.xml";
					if (File.Exists(extraData))
					{
						File.Delete(extraData);
					}
				}
			}
			catch (Exception e)
			{
				BepLogger.LogWarning($"Autosave cleanup failed: {e.Message}");
			}
		}

		private static string ShowSaveDialog(string defaultFileName, string initialDirectory)
		{
			// Mono's WinForms replaces UnitySynchronizationContext with
			// WindowsFormsSynchronizationContext as soon as any Control (FileDialog included) is
			// constructed. That breaks await continuations on the main thread (MagicaCloth2
			// cloth builds on COM3D2.5 never finish), so always restore the previous context.
			SynchronizationContext previousContext = SynchronizationContext.Current;
			try
			{
				using (SaveFileDialog dialog = new SaveFileDialog())
				{
					dialog.AddExtension = true;
					dialog.DefaultExt = ".preset";
					dialog.OverwritePrompt = true;
					dialog.ValidateNames = true;
					dialog.Filter = "Preset Files |*.preset";
					dialog.InitialDirectory = initialDirectory;
					dialog.FileName = defaultFileName;

					if (dialog.ShowDialog() != DialogResult.OK)
					{
						return null;
					}

					return dialog.FileName;
				}
			}
			finally
			{
				SynchronizationContext.SetSynchronizationContext(previousContext);
			}
		}

		private static bool IsNullOrWhiteSpace(string value)
		{
			return value == null || value.Trim().Length == 0;
		}
	}
}
