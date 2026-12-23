#nullable enable

using T3Framework.Preset.Event;
using T3Framework.Runtime;
using T3Framework.Runtime.Event;
using T3Framework.Runtime.Setting;
using UnityEngine;

namespace MusicGame.ChartEditor.Level
{
	public class ResolutionManager : T3MonoBehaviour
	{
		// Event Registrars
		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new PropertyRegistrar<string>(ISingletonSetting<EditorSetting>.Instance.WindowResolution, resolution =>
			{
				if (!EditorSetting.TryParseResolution(resolution, out var width, out var height))
				{
					ISingletonSetting<EditorSetting>.Instance.WindowResolution.Value = EditorSetting.DefaultWindowResolution;
					return;
				}

				width = Mathf.Max(EditorSetting.MinimumWindowWidth, width);
				height = Mathf.Max(EditorSetting.MinimumWindowHeight, height);
				if (width == Screen.width && height == Screen.height) return;
				Screen.SetResolution(width, height, false);
			})
		};

		// System Functions
		void OnApplicationQuit()
		{
			var width = Mathf.Max(EditorSetting.MinimumWindowWidth, Screen.width);
			var height = Mathf.Max(EditorSetting.MinimumWindowHeight, Screen.height);
			ISingletonSetting<EditorSetting>.Instance.WindowResolution.Value = $"{width}x{height}";
			ISingletonSetting<EditorSetting>.SaveInstance();
		}
	}
}