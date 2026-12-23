using HarmonyLib;
using System;
using System.Reflection;

namespace ExtendedPresetManagement
{
	/// <summary>
	/// Tracks the visibility of the PropMyItem window so the preset directory UI can follow it.
	/// PropMyItem is an optional third-party plugin and is usually loaded after this plugin, so
	/// its type is resolved lazily (see Main.Update) instead of at Awake time.
	/// Visibility is read in a prefix of PropMyItem.OnGUI, which works for both old (2.x) and new
	/// (2.5) versions (the old transpiler matched Update() IL that no longer exists).
	/// </summary>
	internal static class PMIPatch
	{
		private static FieldInfo _isVisibleField;
		private static MethodInfo _onGuiMethod;
		private static Harmony _harmony;

		internal static bool Applied { get; private set; }

		internal static void Initialize(Harmony harmony)
		{
			_harmony = harmony;
		}

		internal static bool TryApply()
		{
			if (Applied || _harmony == null)
			{
				return Applied;
			}

			Type propMyItemType = AccessTools.TypeByName("COM3D2.PropMyItem.Plugin.PropMyItem");
			if (propMyItemType == null)
			{
				return false;
			}

			_isVisibleField = AccessTools.Field(propMyItemType, "_isVisible");
			_onGuiMethod = AccessTools.Method(propMyItemType, "OnGUI");
			if (_isVisibleField == null || _onGuiMethod == null)
			{
				Main.BepLogger.LogWarning("PropMyItem._isVisible / OnGUI not found; PropMyItem UI integration is skipped.");
				Applied = true; // do not retry every frame
				return true;
			}

			try
			{
				_harmony.Patch(_onGuiMethod, prefix: new HarmonyMethod(typeof(PMIPatch), nameof(OnGUIPrefix)));
				Applied = true;
				Main.BepLogger.LogInfo("PropMyItem UI integration applied.");
			}
			catch (Exception e)
			{
				Main.BepLogger.LogError($"Failed to patch PropMyItem.OnGUI: {e}");
				Applied = true;
			}

			return Applied;
		}

		private static void OnGUIPrefix(object __instance)
		{
			try
			{
				if (__instance != null)
				{
					Main.PMIUIStatus = (bool)_isVisibleField.GetValue(__instance);
				}
			}
			catch
			{
				// Never let the visibility probe break PropMyItem's own UI.
			}
		}
	}
}
