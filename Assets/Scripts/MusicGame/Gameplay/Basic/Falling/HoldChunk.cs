#nullable enable

using MusicGame.ChartEditor.TrackLine.Render;
using UnityEngine;

namespace MusicGame.Gameplay.Basic.Falling
{
	public class HoldChunk : MonoBehaviour
	{
		[field: SerializeField]
		public HoldPlaneRenderer Plane { get; private set; } = default!;

		public void Clear()
		{
			gameObject.SetActive(false);
			transform.SetParent(null, false);
		}
	}
}
