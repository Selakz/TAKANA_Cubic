#nullable enable

using System;
using System.Collections.Generic;
using T3Framework.Runtime;
using UnityEngine;

namespace MusicGame.ChartEditor.TrackLine.Render
{
	public static class CurveSegmentSampler
	{
		private readonly struct SamplePoint
		{
			public int Ms { get; }
			public float Left { get; }
			public float Right { get; }

			public SamplePoint(int ms, float left, float right)
			{
				Ms = ms;
				Left = left;
				Right = right;
			}
		}

		private readonly struct SampleSegment
		{
			public SamplePoint Start { get; }
			public SamplePoint Mid { get; }
			public SamplePoint End { get; }
			public float Error { get; }

			public SampleSegment(SamplePoint start, SamplePoint mid, SamplePoint end, float error)
			{
				Start = start;
				Mid = mid;
				End = end;
				Error = error;
			}
		}

		public static void FillSegments(
			T3Time timeStart,
			T3Time timeEnd,
			Func<T3Time, float> getLeftPos,
			Func<T3Time, float> getRightPos,
			IEnumerable<T3Time> keyTimes,
			VectorArrayConverter leftSegments,
			VectorArrayConverter rightSegments)
		{
			const int coarseStepMs = 100;
			const float errorThreshold = 0.002f;
			const float jumpThreshold = 0.01f;
			const float pruneTolerance = 0.0001f;

			int maxCount = leftSegments.Capacity;
			int durationMs = timeEnd.Milli - timeStart.Milli;
			if (durationMs <= 0)
			{
				leftSegments[0] = new(0f, 0f);
				leftSegments[1] = new(1f, 0f);
				rightSegments[0] = new(0f, 0f);
				rightSegments[1] = new(1f, 0f);
				leftSegments.Length = 2;
				rightSegments.Length = 2;
				return;
			}

			SortedSet<int> offsetSet = new() { 0, durationMs };
			for (int ms = coarseStepMs; ms < durationMs; ms += coarseStepMs)
			{
				offsetSet.Add(ms);
			}

			foreach (var keyTime in keyTimes)
			{
				int offset = keyTime.Milli - timeStart.Milli;
				if (offset <= 0 || offset > durationMs) continue;
				if (offset < durationMs) offsetSet.Add(offset);
				if (offset >= 2)
				{
					var t0 = timeStart + (offset - 2);
					var t1 = timeStart + (offset - 1);
					var t2 = timeStart + offset;
					float leftSecondDiff = Mathf.Abs(
						getLeftPos(t2) - 2f * getLeftPos(t1) + getLeftPos(t0));
					float rightSecondDiff = Mathf.Abs(
						getRightPos(t2) - 2f * getRightPos(t1) + getRightPos(t0));
					if (Mathf.Max(leftSecondDiff, rightSecondDiff) > jumpThreshold)
					{
						offsetSet.Add(offset - 1);
					}
				}
			}

			List<int> initialOffsets = new(offsetSet);
			if (initialOffsets.Count > maxCount)
			{
				List<int> reduced = new(maxCount) { initialOffsets[0] };
				int lastPicked = 0;
				for (int i = 1; i < maxCount - 1; i++)
				{
					int idx = Mathf.Clamp(
						Mathf.RoundToInt(i * (float)(initialOffsets.Count - 1) / (maxCount - 1)),
						lastPicked + 1,
						initialOffsets.Count - (maxCount - i));
					reduced.Add(initialOffsets[idx]);
					lastPicked = idx;
				}

				reduced.Add(initialOffsets[^1]);
				initialOffsets = reduced;
			}

			List<SampleSegment> segments = new(maxCount - 1);
			var prevPoint = SampleAt(0);
			for (int i = 1; i < initialOffsets.Count; i++)
			{
				var currPoint = SampleAt(initialOffsets[i]);
				segments.Add(CreateSegment(prevPoint, currPoint));
				prevPoint = currPoint;
			}

			while (segments.Count + 1 < maxCount)
			{
				int bestIdx = -1;
				float maxError = errorThreshold;
				for (int i = 0; i < segments.Count; i++)
				{
					if (segments[i].Error > maxError)
					{
						maxError = segments[i].Error;
						bestIdx = i;
					}
				}

				if (bestIdx < 0) break;

				var best = segments[bestIdx];
				segments[bestIdx] = CreateSegment(best.Start, best.Mid);
				segments.Insert(bestIdx + 1, CreateSegment(best.Mid, best.End));
			}

			List<SamplePoint> sampledPoints = new(segments.Count + 1);
			for (int i = 0; i < segments.Count; i++) sampledPoints.Add(segments[i].Start);
			sampledPoints.Add(segments[^1].End);

			List<SamplePoint> keptPoints = new(sampledPoints.Count) { sampledPoints[0] };
			for (int i = 1; i < sampledPoints.Count - 1; i++)
			{
				var lastKept = keptPoints[^1];
				var curr = sampledPoints[i];
				var next = sampledPoints[i + 1];
				float alpha = (float)(curr.Ms - lastKept.Ms) / (next.Ms - lastKept.Ms);
				float leftLerp = Mathf.Lerp(lastKept.Left, next.Left, alpha);
				float rightLerp = Mathf.Lerp(lastKept.Right, next.Right, alpha);
				if (Mathf.Abs(curr.Left - leftLerp) <= pruneTolerance &&
				    Mathf.Abs(curr.Right - rightLerp) <= pruneTolerance)
				{
					continue;
				}

				keptPoints.Add(curr);
			}

			keptPoints.Add(sampledPoints[^1]);

			float leftStart = keptPoints[0].Left;
			float rightStart = keptPoints[0].Right;
			for (int i = 0; i < keptPoints.Count; i++)
			{
				float t = i == 0 ? 0f : i == keptPoints.Count - 1 ? 1f : (float)keptPoints[i].Ms / durationMs;
				leftSegments[i] = new(t, keptPoints[i].Left - leftStart);
				rightSegments[i] = new(t, keptPoints[i].Right - rightStart);
			}

			leftSegments.Length = keptPoints.Count;
			rightSegments.Length = keptPoints.Count;
			return;

			SamplePoint SampleAt(int offsetMs)
			{
				var time = timeStart + offsetMs;
				return new(offsetMs, getLeftPos(time), getRightPos(time));
			}

			SampleSegment CreateSegment(SamplePoint start, SamplePoint end)
			{
				if (end.Ms - start.Ms <= 1)
				{
					return new(start, start, end, 0f);
				}

				int midMs = (start.Ms + end.Ms) / 2;
				var mid = SampleAt(midMs);
				float span = end.Ms - start.Ms;
				float midAlpha = (midMs - start.Ms) / span;
				float error = Mathf.Max(
					Mathf.Abs(mid.Left - Mathf.Lerp(start.Left, end.Left, midAlpha)),
					Mathf.Abs(mid.Right - Mathf.Lerp(start.Right, end.Right, midAlpha)));

				if (end.Ms - start.Ms >= 4)
				{
					int q1Ms = (start.Ms + midMs) / 2;
					var q1 = SampleAt(q1Ms);
					float q1Alpha = (q1Ms - start.Ms) / span;
					float q1Error = Mathf.Max(
						Mathf.Abs(q1.Left - Mathf.Lerp(start.Left, end.Left, q1Alpha)),
						Mathf.Abs(q1.Right - Mathf.Lerp(start.Right, end.Right, q1Alpha)));

					int q3Ms = (midMs + end.Ms) / 2;
					var q3 = SampleAt(q3Ms);
					float q3Alpha = (q3Ms - start.Ms) / span;
					float q3Error = Mathf.Max(
						Mathf.Abs(q3.Left - Mathf.Lerp(start.Left, end.Left, q3Alpha)),
						Mathf.Abs(q3.Right - Mathf.Lerp(start.Right, end.Right, q3Alpha)));

					error = Mathf.Max(error, Mathf.Max(q1Error, q3Error));
				}

				return new(start, mid, end, error);
			}
		}

		public static void BuildPlaneColliderMesh(
			MeshCollider collider,
			ref Mesh? logicMesh,
			Vector4[] leftSamplePoints,
			Vector4[] rightSamplePoints,
			int count,
			float leftAmplitudeVal,
			float leftPeriodVal,
			float leftOffsetVal,
			float rightAmplitudeVal,
			float rightPeriodVal,
			float rightOffsetVal,
			float minWidth = 0.05f)
		{
			logicMesh ??= new();
			if (count < 2 || leftAmplitudeVal <= 0f || rightAmplitudeVal <= 0f)
			{
				logicMesh.Clear();
				collider.sharedMesh = null;
				return;
			}

			var leftConverter = new VectorArrayConverter(leftSamplePoints, count);
			var rightConverter = new VectorArrayConverter(rightSamplePoints, count);

			var vertices = new Vector3[count * 2];
			var tris = new int[(count - 1) * 6];

			for (int i = 0; i < count; i++)
			{
				float t = Mathf.Clamp01(leftConverter[i].x);
				float leftX = leftConverter[i].y * leftPeriodVal + leftOffsetVal;
				float leftY = t * leftAmplitudeVal;
				float rightSampleY = Mathf.Approximately(rightConverter[i].x, t)
					? rightConverter[i].y
					: rightConverter.Interpolate(t);
				float rightX = rightSampleY * rightPeriodVal + rightOffsetVal;
				float rightY = t * rightAmplitudeVal;

				float xA = leftX, yA = leftY, xB = rightX, yB = rightY;
				if (xA > xB)
				{
					(xA, xB) = (xB, xA);
					(yA, yB) = (yB, yA);
				}

				xB = Mathf.Max(xB, xA + minWidth);

				vertices[i * 2] = new(xA, yA, 0);
				vertices[i * 2 + 1] = new(xB, yB, 0);
			}

			for (int i = 0; i < count - 1; i++)
			{
				int a = i * 2;
				int b = a + 1;
				int c = (i + 1) * 2;
				int d = c + 1;

				tris[i * 6] = a;
				tris[i * 6 + 1] = c;
				tris[i * 6 + 2] = b;
				tris[i * 6 + 3] = b;
				tris[i * 6 + 4] = c;
				tris[i * 6 + 5] = d;
			}

			logicMesh.Clear();
			logicMesh.vertices = vertices;
			logicMesh.triangles = tris;
			logicMesh.RecalculateNormals();

			collider.sharedMesh = null;
			collider.sharedMesh = logicMesh;
		}
	}
}
