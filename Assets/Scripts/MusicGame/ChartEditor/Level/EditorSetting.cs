#nullable enable

using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using T3Framework.Runtime;
using T3Framework.Runtime.Setting;
using T3Framework.Static.Event;
using T3Framework.Static.Setting;
using UnityEngine;

namespace MusicGame.ChartEditor.Level
{
	[Description("Header")]
	public class EditorSetting : ISingletonSetting<EditorSetting>
	{
		[Description("ScrollSensitivity")]
		[MinValue(-10)]
		[MaxValue(10)]
		public NotifiableProperty<int> ScrollSensitivity { get; set; } = new(1);

		[Description("ShouldForcePause")]
		public NotifiableProperty<bool> ShouldForcePause { get; set; } = new(true);

		[Description("AutoSaveInterval")]
		[MinValue(30000)]
		public NotifiableProperty<T3Time> AutoSaveInterval { get; set; } = new(180000);

		[Description("DefaultCustomDifficultyColor")]
		public NotifiableProperty<Color> DefaultCustomDifficultyColor { get; set; } = new(new Color(0.25f, 0.7f, 0.225f));

		[Description("PluginPath")]
		public NotifiableProperty<string> PluginPath { get; set; } =
			new(Path.Combine(Application.persistentDataPath, "Plugins"));

		[Description("RemoteBridgeEnabled")]
		[HideInGame]
		public NotifiableProperty<bool> RemoteBridgeEnabled { get; set; } = new(false);

		[Description("RemoteBridgePort")]
		[HideInGame]
		[MinValue(1024)]
		[MaxValue(65535)]
		public NotifiableProperty<int> RemoteBridgePort { get; set; } = new(57333);

		[Description("SaveIndented")]
		public NotifiableProperty<bool> SaveIndented { get; set; } = new(true);

		public const int MinimumWindowWidth = 800;
		public const int MinimumWindowHeight = 450;
		public const string DefaultWindowResolution = "1920x1080";

		[Description("WindowResolution")]
		public NotifiableProperty<string> WindowResolution { get; set; } = new(DefaultWindowResolution)
		{
			Clamp = text =>
			{
				if (!TryParseResolution(text, out var width, out var height)) return DefaultWindowResolution;
				width = Mathf.Max(MinimumWindowWidth, width);
				height = Mathf.Max(MinimumWindowHeight, height);
				return $"{width}x{height}";
			}
		};

		[Description("ResolutionChoices")]
		public NotifiableProperty<List<string>> ResolutionChoices { get; set; } = new(new()
		{
			"2560x1440",
			"1920x1080",
			"1600x900"
		});

		public static bool TryParseResolution(string? text, out int width, out int height)
		{
			width = 0;
			height = 0;
			if (string.IsNullOrWhiteSpace(text)) return false;
			var parts = text!.Split('x', 'X', '*');
			if (parts.Length != 2) return false;
			return int.TryParse(parts[0].Trim(), out width) && int.TryParse(parts[1].Trim(), out height) &&
			       width > 0 && height > 0;
		}

		[Description("MouseDragThreshold")]
		[MinValue(0)]
		public NotifiableProperty<int> MouseDragThreshold { get; set; } = new(10);

		[Description("RecentProjectBufferCount")]
		[MinValue(0)]
		[MaxValue(100)]
		public NotifiableProperty<int> RecentProjectBufferCount { get; set; } = new(10);

		[Description("RecentProjects")]
		public NotifiableProperty<List<string>> RecentProjects { get; set; } = new(new());

		[Description("LastProjectDirectory")]
		public NotifiableProperty<string> LastProjectDirectory { get; set; } = new(string.Empty);

		[Description("LastCharterId")]
		public NotifiableProperty<string> LastCharterId { get; set; } = new(string.Empty);

		[Description("LastExportDirectory")]
		public NotifiableProperty<string> LastExportDirectory { get; set; } = new(string.Empty);

		[Description("LastReporterName")]
		[HideInGame]
		public NotifiableProperty<string> LastReporterName { get; set; } = new(string.Empty);
	}
}