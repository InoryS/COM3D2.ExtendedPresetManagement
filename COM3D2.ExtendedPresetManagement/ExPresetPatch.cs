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
	/// </summary>
	internal static class ExPresetPatch
	{
		private static FieldInfo _exsaveNodeNameMapField;
		private static MethodInfo _tryGetXmlMethod;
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

			Type exPresetType = AccessTools.TypeByName("CM3D2.ExternalPreset.Managed.ExPreset");
			if (exPresetType == null)
			{
				return false;
			}

			_exsaveNodeNameMapField = AccessTools.Field(exPresetType, "exsaveNodeNameMap");

			Type exSaveDataType = AccessTools.TypeByName("CM3D2.ExternalSaveData.Managed.ExSaveData");
			if (exSaveDataType != null)
			{
				_tryGetXmlMethod = AccessTools.Method(exSaveDataType, "TryGetXml", new[] { typeof(Maid), typeof(string), typeof(XmlNode) });
			}

			Patch("FindEXPresetFilePath", nameof(FindEXPresetFilePath));
			Patch("Delete", nameof(Delete));
			Patch("PluginsSave", nameof(PluginsSave));

			Applied = true;
			Main.BepLogger.LogInfo("ExternalPreset integration applied.");
			return true;
		}

		private static void Patch(string methodName, string prefixName)
		{
			try
			{
				Type exPresetType = AccessTools.TypeByName("CM3D2.ExternalPreset.Managed.ExPreset");
				MethodInfo target = exPresetType != null ? AccessTools.Method(exPresetType, methodName) : null;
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
			if (exsaveNodeNameMap == null || _tryGetXmlMethod == null)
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
				if ((bool)_tryGetXmlMethod.Invoke(null, new object[] { __0, pluginName, node }))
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
