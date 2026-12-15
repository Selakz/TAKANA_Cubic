#nullable enable

using System;
using System.Collections.Generic;
using MusicGame.Gameplay.Level;
using T3Framework.Preset.Wrapper;
using T3Framework.Runtime;
using T3Framework.Runtime.Modifier;
using T3Framework.Runtime.Setting;
using UnityEngine;

namespace MusicGame.Gameplay.Basic.Falling
{
	public class FallingHoldViewPresenter : T3MonoBehaviour, INoteViewPresenter, IT3ModelViewPresenter,
		ICurvedColliderPresenter
	{
		// Serializable and Public
		[field: SerializeField]
		public SpriteRendererModifier HeadModifier { get; private set; } = default!;

		[field: SerializeField]
		public Transform ChunkRoot { get; private set; } = default!;

		public const float DefaultClipY = -100000f;

		public Modifier<Vector2> PositionModifier =>
			positionModifier ??= new Modifier<Vector2>(
				() => Position,
				position => Position = position,
				_ => new(0, ISingletonSetting<PlayfieldSetting>.Instance.UpperThreshold + 1));

		public Modifier<float> ClipYModifier =>
			clipYModifier ??= new Modifier<float>(
				() => clipY,
				value =>
				{
					clipY = value;
					foreach (var (_, chunk) in activeChunks) chunk.Plane.SetClipY(value);
				},
				_ => DefaultClipY);

		public Vector2 Position
		{
			get => transform.localPosition;
			set
			{
				Vector3 position = new(value.x, value.y, transform.localPosition.z);
				transform.localPosition = position;
			}
		}

		public RendererModifier MainTexture => HeadModifier;

		public IReadOnlyDictionary<string, RendererModifier> Textures => textures ??=
			new Dictionary<string, RendererModifier>
			{
				["main"] = HeadModifier,
				["body"] = bodyModifier
			};

		public Modifier<Color>[] ColorModifiers => colorModifiers ??=
			new[] { HeadModifier.ColorModifier, bodyModifier.ColorModifier };

		// Private
		private readonly Dictionary<int, HoldChunk> activeChunks = new();
		private readonly ChunkedMeshRendererModifier bodyModifier = new();
		private readonly ChunkedColliderModifier colliderModifier = new();
		private Modifier<Vector2>? positionModifier;
		private Modifier<float>? clipYModifier;
		private Dictionary<string, RendererModifier>? textures;
		private Modifier<Color>[]? colorModifiers;
		private float clipY = DefaultClipY;

		// Defined Functions
		public void SetColliderEnabled(bool enabled) => colliderModifier.SetEnabled(enabled);

		public void SetColliderLayer(int layer) => colliderModifier.SetLayer(layer);

		public void AddChunk(int index, Func<Transform, HoldChunk> getChunk, Action<int, HoldChunk> initializeChunk)
		{
			bool isNew = !activeChunks.TryGetValue(index, out var chunk);
			if (isNew)
			{
				chunk = getChunk.Invoke(ChunkRoot);
				activeChunks[index] = chunk;
			}

			initializeChunk.Invoke(index, chunk!);
			if (isNew) AttachChunk(chunk!);
		}

		public void RemoveChunk(int index, Action<HoldChunk> releaseChunk)
		{
			if (!activeChunks.Remove(index, out var chunk)) return;
			DetachChunk(chunk);
			releaseChunk.Invoke(chunk);
		}

		public void UpdateChunks(Action<int, HoldChunk> initializeChunk)
		{
			foreach (var (index, chunk) in activeChunks) initializeChunk.Invoke(index, chunk);
		}

		public void ClearAllChunks(Action<HoldChunk> releaseChunk)
		{
			foreach (var (_, chunk) in activeChunks)
			{
				DetachChunk(chunk);
				releaseChunk.Invoke(chunk);
			}

			activeChunks.Clear();
		}

		private void AttachChunk(HoldChunk chunk)
		{
			bodyModifier.Attach(chunk.Plane.PlaneRenderer);
			colliderModifier.Attach(chunk.Plane.PlaneCollider);
			chunk.Plane.SetClipY(clipY);
		}

		private void DetachChunk(HoldChunk chunk)
		{
			bodyModifier.Detach(chunk.Plane.PlaneRenderer);
			colliderModifier.Detach(chunk.Plane.PlaneCollider);
		}

		// System Functions
		void Update()
		{
			PositionModifier.Update();
			ClipYModifier.Update();
			HeadModifier.SizeModifier.Update();
			foreach (var cm in ColorModifiers) cm.Update();
		}
	}
}