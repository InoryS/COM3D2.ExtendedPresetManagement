using System;
using System.Linq;
using UnityEngine;

namespace ExtendedPresetManagement
{
	internal class CountDownText
	{
		private UILabel _screenText;

		internal string Text
		{
			get => _screenText != null ? _screenText.text : string.Empty;
			set
			{
				if (_screenText != null)
				{
					_screenText.text = value;
				}
			}
		}

		internal Color Color
		{
			get => _screenText != null ? _screenText.color : Color.white;
			set
			{
				if (_screenText != null)
				{
					_screenText.color = value;
				}
			}
		}

		internal CountDownText()
		{
			try
			{
				GameObject systemUiRoot = GameObject.Find("SystemUI Root");
				if (systemUiRoot == null)
				{
					return;
				}

				Transform dialog = systemUiRoot.GetComponentsInChildren<Transform>(true)
					.FirstOrDefault(t => t != null && t.gameObject != null && t.name.Equals("SystemDialog"));
				if (dialog == null)
				{
					return;
				}

				UILabel templateLabel = dialog.GetComponentInChildren<UILabel>();
				UIRoot uiRoot = systemUiRoot.GetComponent<UIRoot>();
				if (templateLabel == null || uiRoot == null)
				{
					return;
				}

				Font templateFont = templateLabel.trueTypeFont;

				_screenText = NGUITools.AddChild<UILabel>(uiRoot.gameObject);
				if (_screenText == null)
				{
					return;
				}

				float width = UIRoot.GetPixelSizeAdjustment(_screenText.gameObject) * Screen.width;
				float height = UIRoot.GetPixelSizeAdjustment(_screenText.gameObject) * Screen.height;

				_screenText.trueTypeFont = templateFont;
				_screenText.transform.localPosition = new Vector3(0f, height * 0.45f, 0f);
				_screenText.width = (int)width;
				_screenText.fontSize = 12;
				_screenText.effectStyle = UILabel.Effect.Outline;

				_screenText.gameObject.SetActive(false);
			}
			catch (Exception e)
			{
				Main.BepLogger?.LogWarning($"CountDownText setup failed: {e.Message}");
			}
		}

		internal void SetState(bool active)
		{
			if (_screenText != null)
			{
				_screenText.gameObject.SetActive(active);
			}
		}
	}
}
