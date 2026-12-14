#nullable enable

using System.Collections.Generic;
using System.Linq;
using MusicGame.ChartEditor.TrackLine.Render;
using MusicGame.Gameplay.Audio;
using MusicGame.Gameplay.Chart;
using MusicGame.Gameplay.Level;
using MusicGame.Gameplay.Speed;
using MusicGame.Gameplay.Stage;
using MusicGame.Models.Track;
using T3Framework.Preset.Event;
using T3Framework.Runtime;
using T3Framework.Runtime.ECS;
using T3Framework.Runtime.Event;
using T3Framework.Runtime.VContainer;
using T3Framework.Static;
using T3Framework.Static.Event;
using UnityEngine;
using VContainer;

namespace MusicGame.Gameplay.Basic.Falling
{
	public class TrackChunkData
	{
		public ChartComponent Track { get; }

		public int Index { get; }

		public VectorArrayConverter LeftSegments { get; }

		public VectorArrayConverter RightSegments { get; }

		public TrackChunkData(ChartComponent track, int index, int segmentCount)
		{
			Track = track;
			Index = index;
			LeftSegments = new(segmentCount);
			RightSegments = new(segmentCount);
		}
	}

	public class TrackChunkTimeCalculator : ITimeCalculator<TrackChunkData>
	{
		private readonly T3Time chunkTime;

		public TrackChunkTimeCalculator(T3Time chunkTime)
		{
			this.chunkTime = chunkTime;
		}

		public T3Time GetTimeInstantiate(TrackChunkData? item)
		{
			if (item is null) return T3Time.MinValue;
			return item.Track.Model.TimeMin - ISingleton<PlayfieldSetting>.Instance.UpperThreshold +
			       item.Index * chunkTime.Second;
		}

		public T3Time InstantiateTimeRestriction(T3Time selfTime, T3Time parentTime) => selfTime;

		public T3Time GetTimeDestroy(TrackChunkData? item)
		{
			if (item is null) return T3Time.MaxValue;
			return item.Track.Model.TimeMin + ISingleton<PlayfieldSetting>.Instance.TimeAfterEnd +
			       (item.Index + 1) * chunkTime.Second;
		}

		public T3Time DestroyTimeRestriction(T3Time selfTime, T3Time parentTime) => selfTime;

		public TrackChunkData? GetParent(TrackChunkData item) => null;

		public IEnumerable<TrackChunkData> GetChildren(TrackChunkData item) => Enumerable.Empty<TrackChunkData>();
	}

	public class FallingTrackViewSystem : HierarchySystem<FallingTrackViewSystem>
	{
		// Serializable and Public
		[SerializeField] private SequencePriority positionPriority = default!;
		[SerializeField] private PrefabObject trackChunkPrefab = default!;
		[SerializeField] private int chunkTimeMs = 2000;

		// Event Registrars
		protected override IEventRegistrar[] AwakeRegistrars => new IEventRegistrar[]
		{
			new PropertyRegistrar<GameplayStageSkinConfig>(service.OnStageReset,
				config => IsEnabled = config.trackBehaviour is TrackBehaviour.Falling)
		};

		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new ViewPoolLifetimeRegistrar<ChartComponent>(viewPool, handler => new CustomRegistrar(
				() =>
				{
					var component = viewPool[handler]!;
					if (component.Model is not ITrack track) return;

					// Update position
					var presenter = handler.Script<FallingTrackViewPresenter>();
					presenter.PositionModifier.Register(
						value => new(value.x, (track.TimeStart - music.ChartTime) * speed.Value.SpeedRate),
						positionPriority);
					UpdateStartEndSprite(track, presenter);

					// Update chunks
					var chunkTime = new T3Time(chunkTimeMs);
					var trackDuration = (track.TimeEnd - track.TimeStart).Second;
					int chunkCount = Mathf.CeilToInt(trackDuration / chunkTime.Second);
					for (int i = 0; i < chunkCount; i++)
					{
						var data = new TrackChunkData(component, i, SegmentCount);
						var timeStart = track.TimeStart + chunkTime.Second * i;
						var timeEnd = Mathf.Min(track.TimeEnd, track.TimeStart + chunkTime.Second * (i + 1));
						FillSegments(track, timeStart, timeEnd, data.LeftSegments, data.RightSegments);
						currentChunks.Add(data);
						chunkViewGenerator.Add(data);
					}
				},
				() =>
				{
					var component = viewPool[handler]!;
					if (component.Model is not ITrack) return;

					// Clear position
					var presenter = handler.Script<FallingTrackViewPresenter>();
					presenter.PositionModifier.Unregister(positionPriority, true);
					presenter.StartLineModifier.SizeModifier.Unregister(0, true);

					// Clear chunks
					presenter.ClearAllChunks(); // insurance
					var toRemove = currentChunks.Where(c => c.Track == component).ToList();
					foreach (var data in toRemove)
					{
						chunkViewGenerator.Remove(data);
						currentChunks.Remove(data);
					}
				}), true),
			new DatasetRegistrar<ChartComponent>(viewPool, DatasetRegistrar<ChartComponent>.RegisterTarget.DataUpdated,
				component =>
				{
					if (component.Model is not ITrack track) return;
					var chunkTime = new T3Time(chunkTimeMs);
					var dataList = currentChunks.Where(c => c.Track == component).ToList();

					foreach (var data in dataList)
					{
						var timeStart = track.TimeStart + chunkTime.Second * data.Index;
						var timeEnd = Mathf.Min(track.TimeEnd, track.TimeStart + chunkTime.Second * (data.Index + 1));
						FillSegments(track, timeStart, timeEnd, data.LeftSegments, data.RightSegments);
						chunkViewGenerator.Update(data);
					}

					if (viewPool[component] is { } handler)
					{
						var presenter = handler.Script<FallingTrackViewPresenter>();
						presenter.UpdateChunks((i, chunk) =>
						{
							var data = dataList.FirstOrDefault(d => d.Index == i);
							if (data is not null) InitChunk(chunk, data);
						});
						UpdateStartEndSprite(track, presenter);
					}
				}),
			new PropertyRegistrar<ISpeed>(speed,
				() =>
				{
					foreach (var component in viewPool)
					{
						if (component.Model is not ITrack track) continue;
						var handler = viewPool[component]!;
						var presenter = handler.Script<FallingTrackViewPresenter>();
						presenter.UpdateChunks((i, chunk) =>
						{
							var data = currentChunks.FirstOrDefault(d => d.Track == component && d.Index == i);
							if (data is null) return;
							InitChunk(chunk, data);
						});
						UpdateStartEndSprite(track, presenter);
					}
				})
		};

		// Private
		[Inject, Key("stage")] private IViewPool<ChartComponent> viewPool = default!;
		[Inject] private IStageViewGenerateService service = default!;
		[Inject] private NotifiableProperty<ISpeed> speed = default!;
		[Inject] private IGameAudioPlayer music = default!;

		private TimeWindowViewGenerator<TrackChunkData> chunkViewGenerator = default!;
		private readonly List<TrackChunkData> currentChunks = new();

		// Static
		private const int SegmentCount = 100;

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

		// Defined Functions
		private static void FillSegments(ITrack track, T3Time timeStart, T3Time timeEnd,
			VectorArrayConverter leftSegments, VectorArrayConverter rightSegments)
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

			var movement = track.Movement;
			SortedSet<int> offsetSet = new() { 0, durationMs };
			for (int ms = coarseStepMs; ms < durationMs; ms += coarseStepMs)
			{
				offsetSet.Add(ms);
			}

			foreach (var keyTime in movement.GetKeyTimes(timeStart, timeEnd))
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
						movement.GetLeftPos(t2) - 2f * movement.GetLeftPos(t1) + movement.GetLeftPos(t0));
					float rightSecondDiff = Mathf.Abs(
						movement.GetRightPos(t2) - 2f * movement.GetRightPos(t1) + movement.GetRightPos(t0));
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
				leftSegments[i] = new Vector2(t, keptPoints[i].Left - leftStart);
				rightSegments[i] = new Vector2(t, keptPoints[i].Right - rightStart);
			}

			leftSegments.Length = keptPoints.Count;
			rightSegments.Length = keptPoints.Count;
			return;

			SamplePoint SampleAt(int offsetMs)
			{
				var time = timeStart + offsetMs;
				return new(offsetMs, movement.GetLeftPos(time), movement.GetRightPos(time));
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

		private void InitChunk(TrackChunk chunk, TrackChunkData data)
		{
			if (data.Track.Model is not ITrack track) return;
			var chunkTime = new T3Time(chunkTimeMs);
			var timeStart = track.TimeStart + chunkTime.Second * data.Index;
			var timeEnd = Mathf.Min(track.TimeEnd, track.TimeStart + chunkTime.Second * (data.Index + 1));
			var speedRate = speed.Value.SpeedRate;
			float leftStart = track.Movement.GetLeftPos(timeStart);
			float leftEnd = track.Movement.GetLeftPos(timeEnd);
			float rightStart = track.Movement.GetRightPos(timeStart);
			float rightEnd = track.Movement.GetRightPos(timeEnd);
			float indexHeight = chunkTime.Second * speedRate;
			float y = (timeEnd - timeStart).Second * speedRate;

			chunk.LeftLine.Init(data.LeftSegments.AsVector4Array(),
				new(leftStart, 0), new(leftEnd, y), 1, data.LeftSegments.Length);
			chunk.RightLine.Init(data.RightSegments.AsVector4Array(),
				new(rightStart, 0), new(rightEnd, y), 1, data.RightSegments.Length);
			chunk.Plane.Init(data.LeftSegments.AsVector4Array(), data.RightSegments.AsVector4Array(),
				y, 1, leftStart,
				y, 1, rightStart,
				data.LeftSegments.Length);
			chunk.transform.localPosition = new Vector3(0, indexHeight * data.Index, 0);
		}

		private static void UpdateStartEndSprite(ITrack track, FallingTrackViewPresenter presenter)
		{
			var startWidth = track.Movement.GetWidth(track.TimeStart);
			var startPos = track.Movement.GetPos(track.TimeStart);
			presenter.StartLineModifier.Value.transform.localPosition = new(startPos, 0);
			presenter.StartLineModifier.SizeModifier.Register(value => new(startWidth, value.y), 0);
		}

		// System Functions
		protected override void Awake()
		{
			base.Awake();
			chunkViewGenerator = new(new TrackChunkTimeCalculator(chunkTimeMs));
			ISingleton<ChunkSpritePoolManager>.Instance.ChunkPrefab = trackChunkPrefab;
		}

		void Update()
		{
			chunkViewGenerator.RefreshTime(music.ChartTime, out var toInstantiate, out var toDestroy);
			foreach (var data in toInstantiate)
			{
				var handler = viewPool[data.Track]!;
				var presenter = handler.Script<FallingTrackViewPresenter>();
				presenter.AddChunk(data.Index, (_, chunk) => InitChunk(chunk, data));
			}

			foreach (var data in toDestroy)
			{
				if (viewPool[data.Track] is { } handler)
				{
					var presenter = handler.Script<FallingTrackViewPresenter>();
					presenter.RemoveChunk(data.Index);
				}
			}
		}
	}
}