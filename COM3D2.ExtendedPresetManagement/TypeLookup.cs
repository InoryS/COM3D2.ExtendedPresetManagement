using System;
using System.Reflection;

namespace ExtendedPresetManagement
{
	/// <summary>
	/// Type lookup for optional third-party plugins.
	/// Does not use Harmony's AccessTools.TypeByName: on a miss that method logs a warning and
	/// enumerates every type of every loaded assembly (causing ReflectionTypeLoadException log
	/// spam and a full scan on each call).
	/// </summary>
	internal static class TypeLookup
	{
		internal static Type FindType(string typeName, params string[] assemblyNames)
		{
			foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
			{
				Type type = FindTypeInAssembly(assembly, typeName, assemblyNames);
				if (type != null)
				{
					return type;
				}
			}

			// Not loaded yet: try loading by assembly name. This goes through the regular
			// AssemblyResolve handlers (SybarisLoader resolves Sybaris managed DLLs, BepInEx
			// resolves plugin DLLs), so it also works before the owning plugin is loaded.
			foreach (string assemblyName in assemblyNames)
			{
				try
				{
					Assembly assembly = Assembly.Load(assemblyName);
					Type type = SafeGetType(assembly, typeName);
					if (type != null)
					{
						return type;
					}
				}
				catch
				{
					// Not installed or not resolvable; caller decides what to do.
				}
			}

			return null;
		}

		internal static Type FindTypeInAssembly(Assembly assembly, string typeName, params string[] assemblyNames)
		{
			if (assembly == null || !IsWantedAssembly(assembly, assemblyNames))
			{
				return null;
			}

			return SafeGetType(assembly, typeName);
		}

		internal static bool IsWantedAssembly(Assembly assembly, string[] assemblyNames)
		{
			if (assembly == null)
			{
				return false;
			}

			string name;
			try
			{
				name = assembly.GetName().Name;
			}
			catch
			{
				return false;
			}

			foreach (string wanted in assemblyNames)
			{
				if (string.Equals(name, wanted, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}

			return false;
		}

		private static Type SafeGetType(Assembly assembly, string typeName)
		{
			try
			{
				return assembly.GetType(typeName, false);
			}
			catch
			{
				return null;
			}
		}
	}
}
