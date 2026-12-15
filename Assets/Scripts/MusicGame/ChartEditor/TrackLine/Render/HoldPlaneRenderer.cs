#nullable enable

using UnityEngine;

namespace MusicGame.ChartEditor.TrackLine.Render
{
	public class HoldPlaneRenderer : MonoBehaviour
	{
		// Serializable and Public
		[field: SerializeField]
		public Material HoldPlaneMaterial { get; set; } = default!;

		[field: SerializeField]
		public MeshRenderer PlaneRenderer { get; set; } = default!;

		[field: SerializeField]
		public MeshCollider? PlaneCollider { get; set; }

		// Private
		private Mesh? logicMesh;

		// Static
		private static readonly int leftSamplePointArrayId = Shader.PropertyToID("_LeftSamplePointArray");
		private static readonly int rightSamplePointArrayId = Shader.PropertyToID("_RightSamplePointArray");
		private static readonly int samplePointCountId = Shader.PropertyToID("_SamplePointCount");
		private static readonly int leftAmplitudeId = Shader.PropertyToID("_LeftAmplitude");
		private static readonly int leftPeriodId = Shader.PropertyToID("_LeftPeriod");
		private static readonly int leftOffsetId = Shader.PropertyToID("_LeftOffset");
		private static readonly int rightAmplitudeId = Shader.PropertyToID("_RightAmplitude");
		private static readonly int rightPeriodId = Shader.PropertyToID("_RightPeriod");
		private static readonly int rightOffsetId = Shader.PropertyToID("_RightOffset");
		private static readonly int chunkOffsetYId = Shader.PropertyToID("_ChunkOffsetY");
		private static readonly int clipYId = Shader.PropertyToID("_ClipY");

		// Defined Functions
		public void Init(
			Vector4[] leftSamplePoints, Vector4[] rightSamplePoints,
			float amplitudeVal,
			float leftPeriodVal, float leftOffsetVal,
			float rightPeriodVal, float rightOffsetVal,
			float chunkOffsetY,
			int? samplePointCount = null)
		{
			if (PlaneRenderer.material.shader != HoldPlaneMaterial.shader)
			{
				var color = PlaneRenderer.material.color;
				PlaneRenderer.material = HoldPlaneMaterial;
				PlaneRenderer.material.color = color;
			}

			transform.localPosition = new(0, 0, -0.01f);

			int count = samplePointCount ?? leftSamplePoints.Length * 2;
			var material = PlaneRenderer.material;
			material.SetInteger(samplePointCountId, count);
			material.SetVectorArray(leftSamplePointArrayId, leftSamplePoints);
			material.SetVectorArray(rightSamplePointArrayId, rightSamplePoints);
			material.SetFloat(leftAmplitudeId, amplitudeVal);
			material.SetFloat(leftPeriodId, leftPeriodVal);
			material.SetFloat(leftOffsetId, leftOffsetVal);
			material.SetFloat(rightAmplitudeId, amplitudeVal);
			material.SetFloat(rightPeriodId, rightPeriodVal);
			material.SetFloat(rightOffsetId, rightOffsetVal);
			material.SetFloat(chunkOffsetYId, chunkOffsetY);

			var leftConverter = new VectorArrayConverter(leftSamplePoints, count);
			var rightConverter = new VectorArrayConverter(rightSamplePoints, count);
			float minX = float.MaxValue;
			float maxX = float.MinValue;
			for (int i = 0; i < count; i++)
			{
				float lx = leftConverter[i].y * leftPeriodVal + leftOffsetVal;
				float rx = rightConverter[i].y * rightPeriodVal + rightOffsetVal;
				if (lx < minX) minX = lx;
				if (rx < minX) minX = rx;
				if (lx > maxX) maxX = lx;
				if (rx > maxX) maxX = rx;
			}

			if (minX > maxX)
			{
				minX = Mathf.Min(leftOffsetVal, rightOffsetVal);
				maxX = Mathf.Max(leftOffsetVal, rightOffsetVal);
			}

			PlaneRenderer.localBounds = new(
				new((minX + maxX) * 0.5f, amplitudeVal * 0.5f),
				new(maxX - minX, amplitudeVal));

			DrawLogicMesh(
				leftSamplePoints, rightSamplePoints, count,
				amplitudeVal, leftPeriodVal, leftOffsetVal,
				rightPeriodVal, rightOffsetVal);
		}

		private void DrawLogicMesh(
			Vector4[] leftSamplePoints, Vector4[] rightSamplePoints, int count,
			float amplitudeVal,
			float leftPeriodVal, float leftOffsetVal,
			float rightPeriodVal, float rightOffsetVal)
		{
			if (PlaneCollider == null) return;

			CurveSegmentSampler.BuildPlaneColliderMesh(
				PlaneCollider, ref logicMesh,
				leftSamplePoints, rightSamplePoints, count,
				amplitudeVal, leftPeriodVal, leftOffsetVal,
				amplitudeVal, rightPeriodVal, rightOffsetVal);
		}

		public void SetClipY(float clipY)
		{
			PlaneRenderer.material.SetFloat(clipYId, clipY);
		}
	}
}
