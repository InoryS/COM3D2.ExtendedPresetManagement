using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml;

namespace ExtendedPresetManagement
{
	/// <summary>
	/// Optional integration with COM3D2.ExternalPreset.Managed (Sybaris plugin). The assembly is
	/// resolved by name at runtime so this plugin does not need to reference it at compile time.
	/// It is loaded on demand (SybarisLoader resolves the name) or picked up later through the
	/// AssemblyLoad event when the game loads it first.
	/// </summary>
	internal static class ExPresetPatch
	{
		private const string ExPresetTypeName = "CM3D2.ExternalPreset.Managed.ExPreset";
		private const string ExSaveDataTypeName = "CM3D2.ExternalSaveData.Managed.ExSaveData";
		private static readonly string[] ExPresetAssemblyNames = { "COM3D2.ExternalPreset.Managed" };
		private static readonly string[] ExSaveDataAssemblyNames = { "COM3D2.ExternalSaveData.Managed" };

		private static FieldInfo _exsaveNodeNameMapField;
		private static MethodInfo _tryGetXmlMethod;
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

			Type exPresetType = TypeLookup.FindType(ExPresetTypeName, ExPresetAssemblyNames);
			if (exPresetType == null)
			{
				return false;
			}

			return ApplyTo(exPresetType);
		}

		private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
		{
			if (Applied)
			{
				StopListening();
				return;
			}

			Type exPresetType = TypeLookup.FindTypeInAssembly(args.LoadedAssembly, ExPresetTypeName, ExPresetAssemblyNames);
			if (exPresetType != null)
			{
				ApplyTo(exPresetType);
			}
		}

		private static bool ApplyTo(Type exPresetType)
		{
			if (Applied)
			{
				return true;
			}

			_exsaveNodeNameMapField = AccessTools.Field(exPresetType, "exsaveNodeNameMap");
			ResolveExSaveData();

			Patch(exPresetType, "FindEXPresetFilePath", nameof(FindEXPresetFilePath));
			Patch(exPresetType, "Delete", nameof(Delete));
			Patch(exPresetType, "PluginsSave", nameof(PluginsSave));

			Applied = true;
			StopListening();
			Main.BepLogger.LogInfo("ExternalPreset integration applied.");
			return true;
		}

		private static void ResolveExSaveData()
		{
			if (_tryGetXmlMethod != null)
			{
				return;
			}

			Type exSaveDataType = TypeLookup.FindType(ExSaveDataTypeName, ExSaveDataAssemblyNames);
			if (exSaveDataType != null)
			{
				_tryGetXmlMethod = AccessTools.Method(exSaveDataType, "TryGetXml", new[] { typeof(Maid), typeof(string), typeof(XmlNode) });
			}
		}

		private static void Patch(Type exPresetType, string methodName, string prefixName)
		{
			try
			{
				MethodInfo target = AccessTools.Method(exPresetType, methodName);
				if (target == null)
				{
					Main.BepLogger.LogWarning($"ExPreset.{methodName} not found; patch skipped.");
					return;
				}

				_harmony.Patch(target, prefix: new HarmonyMethod(typeof(ExPresetPatch), prefixName));
			}
			catch (Exception e)
			{
				Main.BepLogger.LogError($"Failed to patch ExPreset.{methodName}: {e}");
			}
		}

		private static void StopListening()
		{
			if (_listening)
			{
				_listening = false;
				AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
			}
		}

		private static bool FindEXPresetFilePath(ref string __0, ref string __result)
		{
			string path = Main.this4.PresetDirectory + "\\" + __0;

			if (File.Exists(path))
			{
				__result = path;
				return false;
			}

			__result = null;
			return false;
		}

		private static bool Delete(ref CharacterMgr.Preset __0)
		{
			string path = Main.this4.PresetDirectory + "\\" + __0.strFileName + ".expreset.xml";

			if (File.Exists(path))
			{
				File.Delete(path);
			}

			return false;
		}

		private static bool PluginsSave(ref Maid __0, ref string __1, ref CharacterMgr.PresetType __2)
		{
			if (__2 == CharacterMgr.PresetType.Wear)
			{
				return false;
			}

			HashSet<string> exsaveNodeNameMap = _exsaveNodeNameMapField != null ? _exsaveNodeNameMapField.GetValue(null) as HashSet<string> : null;
			ResolveExSaveData();
			MethodInfo tryGetXml = _tryGetXmlMethod;
			if (exsaveNodeNameMap == null || tryGetXml == null)
			{
				// Missing dependency: let the original implementation run instead of dropping the data.
				return true;
			}

			XmlDocument xml = new XmlDocument();
			bool nodeExist = false;
			XmlNode rootNode = xml.AppendChild(xml.CreateElement("plugins"));

			foreach (string pluginName in exsaveNodeNameMap)
			{
				XmlElement node = xml.CreateElement("plugin");
				if ((bool)tryGetXml.Invoke(null, new object[] { __0, pluginName, node }))
				{
					rootNode.AppendChild(node);
					nodeExist = true;
				}
			}

			if (!nodeExist)
			{
				return false;
			}

			xml.Save(Main.this4.PresetDirectory + "\\" + __1 + ".expreset.xml");
			return false;
		}
	}
}
