#nullable enable

using T3Framework.Runtime.Setting;
using UnityEngine;

namespace MusicGame.ChartEditor.TrackLine.Render
{
	public class AnyLineRenderer : MonoBehaviour
	{
		// Serializable and Public
		[field: SerializeField]
		public Material AnyMaterial { get; set; } = default!;

		[field: SerializeField]
		public MeshRenderer LineRenderer { get; set; } = default!;

		[field: SerializeField]
		public MeshCollider? LineCollider { get; set; }

		// Private
		private Mesh? logicMesh;

		// Static
		private static readonly int samplePointArrayId = Shader.PropertyToID("_SamplePointArray");
		private static readonly int samplePointCountId = Shader.PropertyToID("_SamplePointCount");
		private static readonly int amplitudeId = Shader.PropertyToID("_Amplitude");
		private static readonly int periodId = Shader.PropertyToID("_Period");

		// Defined Functions
		public void Init(
			Vector4[] samplePoints, Vector2 current, Vector2 next, float? period = null, int? samplePointCount = null)
		{
			if (LineRenderer.material.shader != AnyMaterial.shader)
			{
				var color = LineRenderer.material.color;
				LineRenderer.material = AnyMaterial;
				LineRenderer.material.color = color;
			}

			transform.localPosition = new(current.x, current.y, -0.01f);
			period ??= next.x - current.x;
			if (period < 0)
			{
				period = -period;
				next.x = 2 * current.x - next.x;
				var scale = LineRenderer.transform.localScale;
				LineRenderer.transform.localScale = scale with { x = -Mathf.Abs(scale.x) };
			}
			else
			{
				var scale = LineRenderer.transform.localScale;
				LineRenderer.transform.localScale = scale with { x = Mathf.Abs(scale.x) };
			}

			DrawViewMesh(samplePoints, current, next, period, samplePointCount);
			DrawLogicMesh(samplePoints, current, next, period, samplePointCount);
		}

		private void DrawViewMesh(
			Vector4[] samplePoints, Vector2 current, Vector2 next, float? period = null, int? samplePointCount = null)
		{
			period ??= next.x - current.x;
			int count = samplePointCount ?? samplePoints.Length * 2;
			LineRenderer.material.SetInteger(samplePointCountId, count);
			LineRenderer.material.SetVectorArray(samplePointArrayId, samplePoints);
			LineRenderer.material.SetFloat(amplitudeId, next.y - current.y);
			LineRenderer.material.SetFloat(periodId, period.Value);
			LineRenderer.localBounds = new Bounds((next - current) / 2, next - current);
		}

		private void DrawLogicMesh(
			Vector4[] samplePoints, Vector2 current, Vector2 next, float? period = null, int? samplePointCount = null)
		{
			if (LineCollider == null) return;
			if (current == next)
			{
				LineCollider.enabled = false;
				return;
			}

			period ??= next.x - current.x;
			LineCollider.enabled = true;
			logicMesh ??= new();
			var setting = ISingletonSetting<TrackLineSetting>.Instance;
			var logicLineWidth = setting.LogicLineWidth.Value;
			var logicLinePrecision = setting.LogicLinePrecision.Value;
			var maxSegment = setting.MaxSegment.Value;
			var converter = new VectorArrayConverter(samplePoints, samplePointCount);
			LineDrawer.DrawMesh(
				logicMesh,
				y => converter.Interpolate(y / (next.y - current.y)) * period.Value,
				logicLineWidth,
				period.Value, next.y - current.y,
				logicLinePrecision, maxSegment);
			LineCollider.sharedMesh = logicMesh;
		}
	}
}