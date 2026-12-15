#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using MusicGame.ChartEditor.TrackLine.Render;
using MusicGame.Gameplay.Audio;
using MusicGame.Gameplay.Chart;
using MusicGame.Gameplay.Level;
using MusicGame.Gameplay.Speed;
using MusicGame.Gameplay.Stage;
using MusicGame.Models;
using MusicGame.Models.Note;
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
	public class HoldChunkData
	{
		public ChartComponent Hold { get; }

		public int Index { get; }

		public VectorArrayConverter LeftSegments { get; }

		public VectorArrayConverter RightSegments { get; }

		public HoldChunkData(ChartComponent hold, int index, int segmentCount)
		{
			Hold = hold;
			Index = index;
			LeftSegments = new(segmentCount);
			RightSegments = new(segmentCount);
		}
	}

	public class HoldChunkTimeCalculator : ITimeCalculator<HoldChunkData>
	{
		private readonly T3Time chunkTime;
		private readonly Func<float> getSpeedRate;

		public HoldChunkTimeCalculator(T3Time chunkTime, Func<float> getSpeedRate)
		{
			this.chunkTime = chunkTime;
			this.getSpeedRate = getSpeedRate;
		}

		public T3Time GetTimeInstantiate(HoldChunkData? item)
		{
			if (item is null) return T3Time.MinValue;
			float speedRate = Mathf.Max(getSpeedRate.Invoke(), 0.01f);
			return item.Hold.Model.TimeMin - ISingleton<PlayfieldSetting>.Instance.UpperThreshold / speedRate +
			       item.Index * chunkTime.Second;
		}

		public T3Time InstantiateTimeRestriction(T3Time selfTime, T3Time parentTime) => selfTime;

		public T3Time GetTimeDestroy(HoldChunkData? item)
		{
			if (item is null) return T3Time.MaxValue;
			return item.Hold.Model.TimeMin + ISingleton<PlayfieldSetting>.Instance.TimeAfterEnd +
			       (item.Index + 1) * chunkTime.Second;
		}

		public T3Time DestroyTimeRestriction(T3Time selfTime, T3Time parentTime) => selfTime;

		public HoldChunkData? GetParent(HoldChunkData item) => null;

		public IEnumerable<HoldChunkData> GetChildren(HoldChunkData item) => Enumerable.Empty<HoldChunkData>();
	}

	public class FallingHoldViewSystem : HierarchySystem<FallingHoldViewSystem>
	{
		// Serializable and Public
		[SerializeField] private SequencePriority positionPriority = default!;
		[SerializeField] private PrefabObject holdChunkPrefab = default!;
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
					if (!T3ChartClassifier.Instance.IsOfType(component, T3Flag.Live | T3Flag.Hold) ||
					    component.Model is not Hold hold) return;

					var presenter = handler.Script<FallingHoldViewPresenter>();
					presenter.PositionModifier.Register(
						value => new(value.x, (hold.TimeJudge - music.ChartTime) * speed.Value.SpeedRate),
						positionPriority);
					BuildHoldChunks(component, hold, presenter);
				},
				() =>
				{
					var component = viewPool[handler]!;
					if (!T3ChartClassifier.Instance.IsOfType(component, T3Flag.Live | T3Flag.Hold)) return;

					var presenter = handler.Script<FallingHoldViewPresenter>();
					presenter.PositionModifier.Unregister(positionPriority, true);
					presenter.HeadModifier.SizeModifier.Unregister(0, true);
					ClearHoldChunks(component, presenter);
				}), true),
			new DatasetRegistrar<ChartComponent>(viewPool, DatasetRegistrar<ChartComponent>.RegisterTarget.DataUpdated,
				component =>
				{
					if (T3ChartClassifier.Instance.IsOfType(component, T3Flag.Live | T3Flag.Hold) &&
					    component.Model is Hold hold &&
					    viewPool[component] is { } holdHandler)
					{
						RebuildHold(component, hold, holdHandler.Script<FallingHoldViewPresenter>());
					}
					else if (component.Model is ITrack)
					{
						foreach (var child in component.Children)
						{
							if (T3ChartClassifier.Instance.IsOfType(child, T3Flag.Live | T3Flag.Hold) &&
							    child.Model is Hold childHold &&
							    viewPool[child] is { } childHandler)
							{
								RebuildHold(child, childHold, childHandler.Script<FallingHoldViewPresenter>());
							}
						}
					}
				}),
			new PropertyRegistrar<ISpeed>(speed,
				() =>
				{
					foreach (var component in viewPool)
					{
						if (!T3ChartClassifier.Instance.IsOfType(component, T3Flag.Live | T3Flag.Hold) ||
						    component.Model is not Hold hold) continue;
						var presenter = viewPool[component]!.Script<FallingHoldViewPresenter>();
						foreach (var data in currentChunks.Where(c => c.Hold == component))
						{
							chunkViewGenerator.Update(data);
						}

						presenter.UpdateChunks((i, chunk) =>
						{
							var data = currentChunks.FirstOrDefault(d => d.Hold == component && d.Index == i);
							if (data is not null) InitChunk(chunk, data);
						});
						UpdateHeadSprite(component, hold, presenter);
					}
				}),
			new PropertyRegistrar<float>(ISingleton<PlayfieldSetting>.Instance.TrackGap,
				() =>
				{
					foreach (var component in viewPool)
					{
						if (!T3ChartClassifier.Instance.IsOfType(component, T3Flag.Live | T3Flag.Hold) ||
						    component.Model is not Hold hold) continue;
						var presenter = viewPool[component]!.Script<FallingHoldViewPresenter>();
						RebuildHold(component, hold, presenter);
					}
				})
		};

		// Private
		[Inject, Key("stage")] private IViewPool<ChartComponent> viewPool = default!;
		[Inject] private IStageViewGenerateService service = default!;
		[Inject] private NotifiableProperty<ISpeed> speed = default!;
		[Inject] private IGameAudioPlayer music = default!;

		private TimeWindowViewGenerator<HoldChunkData> chunkViewGenerator = default!;
		private readonly List<HoldChunkData> currentChunks = new();
		private readonly Queue<HoldChunk> chunkPool = new();

		// Static
		private const int SegmentCount = 100;

		// Defined Functions
		private HoldChunk GetChunk(Transform parent)
		{
			if (chunkPool.Count > 0)
			{
				var chunk = chunkPool.Dequeue();
				chunk.transform.SetParent(parent, false);
				chunk.gameObject.SetActive(true);
				return chunk;
			}

			return holdChunkPrefab.SimpleInstantiate(parent).GetComponent<HoldChunk>();
		}

		private void ReleaseChunk(HoldChunk chunk)
		{
			chunk.Clear();
			chunk.transform.SetParent(transform, false);
			chunkPool.Enqueue(chunk);
		}

		private void BuildHoldChunks(ChartComponent component, Hold hold, FallingHoldViewPresenter presenter)
		{
			UpdateHeadSprite(component, hold, presenter);
			if (component.Parent?.Model is not ITrack track) return;

			var chunkTime = new T3Time(chunkTimeMs);
			float duration = (hold.TimeEnd - hold.TimeJudge).Second;
			int chunkCount = Mathf.Max(1, Mathf.CeilToInt(duration / chunkTime.Second));
			for (int i = 0; i < chunkCount; i++)
			{
				var data = new HoldChunkData(component, i, SegmentCount);
				var timeStart = hold.TimeJudge + chunkTime.Second * i;
				var timeEnd = Mathf.Min(hold.TimeEnd, hold.TimeJudge + chunkTime.Second * (i + 1));
				FillSegments(track, timeStart, timeEnd, data.LeftSegments, data.RightSegments);
				currentChunks.Add(data);
				chunkViewGenerator.Add(data);
			}
		}

		private void ClearHoldChunks(ChartComponent component, FallingHoldViewPresenter presenter)
		{
			presenter.ClearAllChunks(ReleaseChunk);
			var toRemove = currentChunks.Where(c => c.Hold == component).ToList();
			foreach (var data in toRemove)
			{
				chunkViewGenerator.Remove(data);
				currentChunks.Remove(data);
			}
		}

		private void RebuildHold(ChartComponent component, Hold hold, FallingHoldViewPresenter presenter)
		{
			ClearHoldChunks(component, presenter);
			BuildHoldChunks(component, hold, presenter);
		}

		private void InitChunk(HoldChunk chunk, HoldChunkData data)
		{
			if (data.Hold.Model is not Hold hold || data.Hold.Parent?.Model is not ITrack track) return;
			var chunkTime = new T3Time(chunkTimeMs);
			var timeStart = hold.TimeJudge + chunkTime.Second * data.Index;
			var timeEnd = Mathf.Min(hold.TimeEnd, hold.TimeJudge + chunkTime.Second * (data.Index + 1));
			float speedRate = speed.Value.SpeedRate;
			float leftStart = GetHoldLeftPos(track, timeStart);
			float rightStart = GetHoldRightPos(track, timeStart);
			float chunkOffsetY = chunkTime.Second * speedRate * data.Index;
			float y = (timeEnd - timeStart).Second * speedRate;

			chunk.Plane.Init(
				data.LeftSegments.AsVector4Array(), data.RightSegments.AsVector4Array(),
				y,
				1, leftStart,
				1, rightStart,
				chunkOffsetY,
				data.LeftSegments.Length);
			chunk.transform.localPosition = new(0, chunkOffsetY, 0);
		}

		private static void FillSegments(ITrack track, T3Time timeStart, T3Time timeEnd,
			VectorArrayConverter leftSegments, VectorArrayConverter rightSegments)
		{
			CurveSegmentSampler.FillSegments(
				timeStart, timeEnd,
				time => GetHoldLeftPos(track, time),
				time => GetHoldRightPos(track, time),
				track.Movement.GetKeyTimes(timeStart, timeEnd),
				leftSegments, rightSegments);
		}

		private static float GetHoldLeftPos(ITrack track, T3Time time)
		{
			float width = GetHoldWidth(track, time);
			return track.Movement.GetPos(time) - width * 0.5f;
		}

		private static float GetHoldRightPos(ITrack track, T3Time time)
		{
			float width = GetHoldWidth(track, time);
			return track.Movement.GetPos(time) + width * 0.5f;
		}

		private static float GetHoldWidth(ITrack track, T3Time time)
		{
			float width = track.Movement.GetWidth(time);
			float gap = ISingleton<PlayfieldSetting>.Instance.TrackGap.Value;
			return width > 2 * gap ? width - gap : width;
		}

		private static void UpdateHeadSprite(ChartComponent component, Hold hold, FallingHoldViewPresenter presenter)
		{
			if (component.Parent?.Model is not ITrack track) return;
			float startWidth = GetHoldWidth(track, hold.TimeJudge);
			float startPos = track.Movement.GetPos(hold.TimeJudge);
			var headTransform = presenter.HeadModifier.Value.transform;
			headTransform.localPosition = new(startPos, 0, headTransform.localPosition.z);
			presenter.HeadModifier.SizeModifier.Register(value => new(startWidth, value.y), 0);
		}

		// System Functions
		protected override void Awake()
		{
			chunkViewGenerator = new(new HoldChunkTimeCalculator(chunkTimeMs, () => speed.Value.SpeedRate));
			base.Awake();
		}

		protected override void OnDisable()
		{
			base.OnDisable();
			chunkViewGenerator.Clear();
			currentChunks.Clear();
		}

		void Update()
		{
			chunkViewGenerator.RefreshTime(music.ChartTime, out var toInstantiate, out var toDestroy);
			foreach (var data in toInstantiate)
			{
				if (viewPool[data.Hold] is not { } handler) continue;
				var presenter = handler.Script<FallingHoldViewPresenter>();
				presenter.AddChunk(data.Index, GetChunk, (_, chunk) => InitChunk(chunk, data));
			}

			foreach (var data in toDestroy)
			{
				if (viewPool[data.Hold] is { } handler)
				{
					var presenter = handler.Script<FallingHoldViewPresenter>();
					presenter.RemoveChunk(data.Index, ReleaseChunk);
				}
			}
		}
	}
}