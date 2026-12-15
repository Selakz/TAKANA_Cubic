#nullable enable

using System.Collections.Generic;
using System.Linq;
using MusicGame.Gameplay.Chart;
using MusicGame.Gameplay.Level;
using MusicGame.Gameplay.Performance;
using MusicGame.Gameplay.Stage;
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
using UnityEngine.Pool;
using VContainer;

namespace MusicGame.Gameplay.LaneBeam
{
	public interface ILaneBeamService
	{
		public void PlayLaneBeam(
			ChartComponent noteComponent, T3Time judgeTime, bool isHoldEnd = false, Color? color = null);
	}

	public class LaneBeamService : HierarchySystem<LaneBeamService>, ILaneBeamService
	{
		// Serializable and Public
		public override bool AsImplementedInterfaces => true;

		// Event Registrars
		protected override IEventRegistrar[] AwakeRegistrars => new IEventRegistrar[]
		{
			new PropertyRegistrar<bool>(ISingleton<PerformanceSetting>.Instance.EnableLaneBeam,
				value => IsEnabled = value)
		};

		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new PropertyRegistrar<GameplayStageSkinConfig>(skinConfig, _ => ClearFallingPool())
		};

		// Private
		[Inject] private readonly IObjectResolver resolver = default!;
		[Inject] private readonly NotifiableProperty<GameplayStageSkinConfig> skinConfig = default!;
		[Inject, Key("stage")] private readonly IViewPool<ChartComponent> viewPool = default!;
		[Inject, Key("lane-beam")] private readonly IViewPool<ChartComponent> pluginPool = default!;

		private readonly HashSet<LaneBeamPlugin> activeFallingBeams = new();
		private ObjectPool<LaneBeamPlugin>? fallingPool;

		// Defined Functions
		public void PlayLaneBeam(
			ChartComponent noteComponent, T3Time judgeTime, bool isHoldEnd = false, Color? color = null)
		{
			if (!IsEnabled) return;
			if (skinConfig.Value.trackBehaviour is not TrackBehaviour.Falling)
			{
				if (noteComponent.Parent is null || viewPool[noteComponent.Parent] is not { } handler) return;
				if (handler.GetPlugin("lane-beam")?.TryScript<LaneBeamPlugin>() is not { } plugin) return;
				plugin.LaneBeamColor = color ?? plugin.DefaultColor;
				plugin.PlayAnimation();
				return;
			}

			if (noteComponent.Model is not INote note) return;
			if (!TryGetNoteTransform(noteComponent, note, judgeTime, isHoldEnd, out var localX, out var width)) return;

			fallingPool ??= CreateFallingPool();
			var fallingBeam = fallingPool.Get();
			activeFallingBeams.Add(fallingBeam);

			var root = pluginPool.DefaultTransform;
			var worldPos = viewPool.DefaultTransform.TransformPoint(new Vector3(localX, 0, 0));
			fallingBeam.transform.localPosition = new(root.InverseTransformPoint(worldPos).x, 0, 0);
			fallingBeam.Width = width;
			fallingBeam.LaneBeamColor = color ?? fallingBeam.DefaultColor;
			fallingBeam.PlayAnimation(() =>
			{
				if (activeFallingBeams.Remove(fallingBeam)) fallingPool?.Release(fallingBeam);
			});

			ObjectPool<LaneBeamPlugin> CreateFallingPool() => new(
				() => skinConfig.Value.laneBeamPrefab.Instantiate(resolver, pluginPool.DefaultTransform, false)
					.Script<LaneBeamPlugin>(),
				beam => beam.gameObject.SetActive(true),
				beam => beam.gameObject.SetActive(false),
				beam =>
				{
					if (beam != null) Destroy(beam.gameObject);
				},
				defaultCapacity: 10);

			static bool TryGetNoteTransform(
				ChartComponent component, INote model, T3Time time, bool holdEnd, out float x, out float width)
			{
				if (component.Parent?.Model is ITrack track)
				{
					var evalTime = holdEnd && model is Hold hold
						? hold.TimeEnd
						: model.TimeJudge > time
							? model.TimeJudge
							: time;
					x = track.Movement.GetPos(evalTime);
					width = ISingleton<PlayfieldSetting>.Instance.GetNoteWidth(
						track.Movement.GetWidth(evalTime),
						model is Hit { Type: HitType.Slide });
					return true;
				}

				if (model is ISolitaryNote solitary)
				{
					x = solitary.Position;
					width = solitary.Width;
					return true;
				}

				x = 0;
				width = 0;
				return false;
			}
		}

		private void ClearFallingPool()
		{
			if (fallingPool is null) return;
			foreach (var beam in activeFallingBeams.ToArray())
			{
				activeFallingBeams.Remove(beam);
				if (beam == null) continue;
				beam.StopAnimation();
				fallingPool.Release(beam);
			}

			fallingPool.Clear();
			fallingPool = null;
		}

		// System Functions
		protected override void OnDisable()
		{
			base.OnDisable();
			ClearFallingPool();
		}
	}
}
