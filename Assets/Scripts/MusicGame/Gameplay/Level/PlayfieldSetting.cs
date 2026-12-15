#nullable enable

using System.ComponentModel;
using T3Framework.Runtime;
using T3Framework.Runtime.Setting;
using T3Framework.Static.Event;
using T3Framework.Static.Setting;
using UnityEngine;

namespace MusicGame.Gameplay.Level
{
	[Description("Header")]
	public class PlayfieldSetting : ISingletonSetting<PlayfieldSetting>
	{
		[Description("PlayerId")]
		public NotifiableProperty<string> PlayerId { get; set; } = new(string.Empty);

		[Description("HitSoundVolumePercent")]
		[MinValue(0)]
		[MaxValue(100)]
		public NotifiableProperty<int> HitSoundVolumePercent { get; set; } = new(50);

		[Description("TrackFaceDefaultColor")]
		public NotifiableProperty<Color> TrackFaceDefaultColor { get; set; } = new(Color.black);

		[Description("MissHoldOpacity")]
		[MinValue(0)]
		[MaxValue(1)]
		public NotifiableProperty<float> MissHoldOpacity { get; set; } = new(0.25f);

		[Description("Speed")]
		public NotifiableProperty<float> Speed { get; set; } = new(1);

		[Description("AudioDeviation")]
		public NotifiableProperty<T3Time> AudioDeviation { get; set; } = new(0);

		[Description("InputDeviation")]
		public NotifiableProperty<T3Time> InputDeviation { get; set; } = new(0);

		[Description("TrackGap")]
		public NotifiableProperty<float> TrackGap { get; set; } = new(0.15f);

		[Description("NoteThicknessRatio")]
		[MinValue(0.1f)]
		[MaxValue(5f)]
		public NotifiableProperty<float> NoteThicknessRatio { get; set; } = new(1f);

		[Description("DetailedFastLateIndicator")]
		public NotifiableProperty<bool> DetailedFastLateIndicator { get; set; } = new(false);

		[Description("CameraPosition")]
		public NotifiableProperty<Vector3> CameraPosition { get; set; } = new(Vector3.zero);

		[Description("CameraRotation")]
		public NotifiableProperty<Vector3> CameraRotation { get; set; } = new(Vector3.zero);

		[Description("TimeAfterEnd")]
		[HideInGame]
		public NotifiableProperty<int> TimeAfterEnd { get; set; } = new(2000);

		[Description("UpperThreshold")]
		[HideInGame]
		public NotifiableProperty<float> UpperThreshold { get; set; } = new(15);

		[Description("LowerThreshold")]
		[HideInGame]
		public NotifiableProperty<float> LowerThreshold { get; set; } = new(-5);

		private const float StageWidth = 9f;

		public float GetNoteWidth(float trackWidth, bool isSlide = false)
		{
			var baseGap = TrackGap.Value;
			var gap = !isSlide
				? baseGap
				: Mathf.Max(2, 8 * trackWidth / StageWidth) * baseGap;
			return trackWidth > 2 * gap ? trackWidth - gap : trackWidth;
		}
	}
}