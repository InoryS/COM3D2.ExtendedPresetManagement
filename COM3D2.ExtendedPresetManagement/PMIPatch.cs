using HarmonyLib;
using System;
using System.Reflection;

namespace ExtendedPresetManagement
{
	/// <summary>
	/// Tracks the visibility of the PropMyItem window so the preset directory UI can follow it.
	/// PropMyItem is an optional third-party plugin that is usually loaded after this plugin, so
	/// its type is resolved lazily: once at Awake, then whenever a matching assembly is loaded
	/// (no per-frame polling, no AccessTools.TypeByName warning spam).
	/// Visibility is read in a prefix of PropMyItem.OnGUI, which works for both old (2.x) and new
	/// (2.5) versions (the old transpiler matched Update() IL that no longer exists).
	/// </summary>
	internal static class PMIPatch
	{
		private const string TypeName = "COM3D2.PropMyItem.Plugin.PropMyItem";
		private static readonly string[] AssemblyNames = { "COM3D2.PropMyItem.Plugin", "COM3D25.PropMyItem.Plugin" };

		private static FieldInfo _isVisibleField;
		private static MethodInfo _onGuiMethod;
		private static Harmony _harmony;
		private static bool _listening;

		internal static bool Applied { get; private set; }

		internal static void Initialize(Harmony harmony)
		{
			_harmony = harmony;
			if (!Applied && !_listening)
			{
				_listening = true;
				AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
			}
		}

		internal static bool TryApply()
		{
			if (Applied || _harmony == null)
			{
				return Applied;
			}

			Type propMyItemType = TypeLookup.FindType(TypeName, AssemblyNames);
			if (propMyItemType == null)
			{
				return false;
			}

			return ApplyTo(propMyItemType);
		}

		private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
		{
			if (Applied)
			{
				StopListening();
				return;
			}

			Type propMyItemType = TypeLookup.FindTypeInAssembly(args.LoadedAssembly, TypeName, AssemblyNames);
			if (propMyItemType != null)
			{
				ApplyTo(propMyItemType);
			}
		}

		private static bool ApplyTo(Type propMyItemType)
		{
			if (Applied)
			{
				return true;
			}

			_isVisibleField = AccessTools.Field(propMyItemType, "_isVisible");
			_onGuiMethod = AccessTools.Method(propMyItemType, "OnGUI");
			if (_isVisibleField == null || _onGuiMethod == null)
			{
				Main.BepLogger.LogWarning("PropMyItem._isVisible / OnGUI not found; PropMyItem UI integration is skipped.");
				Applied = true;
				StopListening();
				return true;
			}

			try
			{
				_harmony.Patch(_onGuiMethod, prefix: new HarmonyMethod(typeof(PMIPatch), nameof(OnGUIPrefix)));
				Main.BepLogger.LogInfo("PropMyItem UI integration applied.");
			}
			catch (Exception e)
			{
				Main.BepLogger.LogError($"Failed to patch PropMyItem.OnGUI: {e}");
			}

			Applied = true;
			StopListening();
			return true;
		}

		private static void StopListening()
		{
			if (_listening)
			{
				_listening = false;
				AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
			}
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
