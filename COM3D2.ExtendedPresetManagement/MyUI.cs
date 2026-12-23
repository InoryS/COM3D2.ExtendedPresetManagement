using System.Diagnostics;
using UnityEngine;

namespace ExtendedPresetManagement
{
	internal static class MyUI
	{
		private const int WindowID = 7777777;
		private static Rect windowRect;
		private static Rect windowRectPMI;
		private static bool rectsInitialized;
		private static Vector2 scrollPosition = Vector2.zero;

		private static void EnsureRects()
		{
			if (rectsInitialized)
			{
				return;
			}

			rectsInitialized = true;

			float width = (Screen.width / 12f) * Main.UIWidthMult.Value;
			float height = (Screen.height / 6f) * Main.UIHeightMult.Value;

			windowRect = new Rect(Screen.width / 2.10f, Screen.height / 1.5f, width, height);
			windowRectPMI = new Rect(Screen.width * 0.275f, 0f, width, height);
		}

		public static void Start(bool PMI = false)
		{
			EnsureRects();

			if (PMI)
			{
				windowRectPMI = GUILayout.Window(WindowID, windowRectPMI, GuiWindowControls, "Preset Directory Changer");
			}
			else
			{
				windowRect = GUILayout.Window(WindowID, windowRect, GuiWindowControls, "Preset Directory Changer");
			}
		}

		private static void GuiWindowControls(int windowID)
		{
			GUI.DragWindow(new Rect(0, 0, 10000, 20));

			scrollPosition = GUILayout.BeginScrollView(scrollPosition);

			GUILayout.BeginHorizontal();

			if (Main.CustomPresetDirectory != null)
			{
				if (GUILayout.Button("Select"))
				{
					Main.CustomPresetDirectory = null;

					if (Main.this3 != null)
					{
						Main.this3.UpdatePresetList();
					}
				}
				GUILayout.Label("Root");
			}
			else
			{
				GUILayout.Toggle(true, "Root");
			}

			GUILayout.EndHorizontal();

			if (Main.PresetFolders != null)
			{
				foreach (string path in Main.PresetFolders)
				{
					string shortpath = Main.OriginalPresetDirectory != null
						? path.Replace(Main.OriginalPresetDirectory + "\\", "")
						: path;

					GUILayout.BeginHorizontal();

					if (Main.CustomPresetDirectory != path)
					{
						if (GUILayout.Button("Select"))
						{
							Main.CustomPresetDirectory = path;
							if (Main.this3 != null)
							{
								Main.this3.UpdatePresetList();
							}
						}
						GUILayout.Label(shortpath);
					}
					else
					{
						GUILayout.Toggle(true, shortpath);
					}

					GUILayout.EndHorizontal();
				}
			}

			GUILayout.EndScrollView();

			if (GUILayout.Button("Open Current Folder") && Main.this4 != null)
			{
				Process.Start(Main.this4.PresetDirectory);
			}
			if (GUILayout.Button("Refresh"))
			{
				Main.RunOnce = true;
				if (Main.this3 != null)
				{
					Main.this3.UpdatePresetList();
				}
			}
		}
	}
}
