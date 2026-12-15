#nullable enable

using UnityEngine;

namespace MusicGame.ChartEditor.TrackLine.Render
{
	public class AnyPlaneRenderer : MonoBehaviour
	{
		// Serializable and Public
		[field: SerializeField]
		public Material AnyPlaneMaterial { get; set; } = default!;

		[field: SerializeField]
		public MeshRenderer PlaneRenderer { get; set; } = default!;

		[field: SerializeField]
		public MeshCollider? PlaneCollider { get; set; }

		// Private
		private Mesh? logicMesh;

		// Static
		private static readonly int leftSamplePointArray = Shader.PropertyToID("_LeftSamplePointArray");
		private static readonly int rightSamplePointArray = Shader.PropertyToID("_RightSamplePointArray");
		private static readonly int samplePointCountId = Shader.PropertyToID("_SamplePointCount");
		private static readonly int leftAmplitude = Shader.PropertyToID("_LeftAmplitude");
		private static readonly int leftPeriod = Shader.PropertyToID("_LeftPeriod");
		private static readonly int leftOffset = Shader.PropertyToID("_LeftOffset");
		private static readonly int rightAmplitude = Shader.PropertyToID("_RightAmplitude");
		private static readonly int rightPeriod = Shader.PropertyToID("_RightPeriod");
		private static readonly int rightOffset = Shader.PropertyToID("_RightOffset");

		// Defined Functions
		public void Init(
			Vector4[] leftSamplePoints, Vector4[] rightSamplePoints,
			float leftAmplitudeVal, float leftPeriodVal, float leftOffsetVal,
			float rightAmplitudeVal, float rightPeriodVal, float rightOffsetVal,
			int? samplePointCount = null)
		{
			if (PlaneRenderer.material.shader != AnyPlaneMaterial.shader)
			{
				var color = PlaneRenderer.material.color;
				PlaneRenderer.material = AnyPlaneMaterial;
				PlaneRenderer.material.color = color;
			}

			transform.localPosition = new(0, 0, -0.01f);

			DrawViewMesh(leftSamplePoints, rightSamplePoints,
				leftAmplitudeVal, leftPeriodVal, leftOffsetVal,
				rightAmplitudeVal, rightPeriodVal, rightOffsetVal,
				samplePointCount);
			DrawLogicMesh(leftSamplePoints, rightSamplePoints,
				leftAmplitudeVal, leftPeriodVal, leftOffsetVal,
				rightAmplitudeVal, rightPeriodVal, rightOffsetVal,
				samplePointCount);
		}

		private void DrawViewMesh(
			Vector4[] leftSamplePoints, Vector4[] rightSamplePoints,
			float leftAmplitudeVal, float leftPeriodVal, float leftOffsetVal,
			float rightAmplitudeVal, float rightPeriodVal, float rightOffsetVal,
			int? samplePointCount = null)
		{
			int count = samplePointCount ?? leftSamplePoints.Length * 2;
			PlaneRenderer.material.SetInteger(samplePointCountId, count);
			PlaneRenderer.material.SetVectorArray(leftSamplePointArray, leftSamplePoints);
			PlaneRenderer.material.SetVectorArray(rightSamplePointArray, rightSamplePoints);
			PlaneRenderer.material.SetFloat(leftAmplitude, leftAmplitudeVal);
			PlaneRenderer.material.SetFloat(leftPeriod, leftPeriodVal);
			PlaneRenderer.material.SetFloat(leftOffset, leftOffsetVal);
			PlaneRenderer.material.SetFloat(rightAmplitude, rightAmplitudeVal);
			PlaneRenderer.material.SetFloat(rightPeriod, rightPeriodVal);
			PlaneRenderer.material.SetFloat(rightOffset, rightOffsetVal);

			float minX = Mathf.Min(leftOffsetVal, rightOffsetVal);
			float maxX = Mathf.Max(leftPeriodVal + leftOffsetVal, rightPeriodVal + rightOffsetVal);
			float maxY = Mathf.Max(leftAmplitudeVal, rightAmplitudeVal);
			PlaneRenderer.localBounds = new Bounds(
				new Vector3((minX + maxX) / 2, maxY / 2),
				new Vector3(maxX - minX, maxY));
		}

		private void DrawLogicMesh(
			Vector4[] leftSamplePoints, Vector4[] rightSamplePoints,
			float leftAmplitudeVal, float leftPeriodVal, float leftOffsetVal,
			float rightAmplitudeVal, float rightPeriodVal, float rightOffsetVal,
			int? samplePointCount = null)
		{
			if (PlaneCollider == null) return;

			int count = samplePointCount ?? leftSamplePoints.Length * 2;
			CurveSegmentSampler.BuildPlaneColliderMesh(
				PlaneCollider, ref logicMesh,
				leftSamplePoints, rightSamplePoints, count,
				leftAmplitudeVal, leftPeriodVal, leftOffsetVal,
				rightAmplitudeVal, rightPeriodVal, rightOffsetVal);
		}
	}
}