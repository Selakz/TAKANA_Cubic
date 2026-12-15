#nullable enable

using System.Collections.Generic;
using T3Framework.Preset.Wrapper;
using T3Framework.Runtime.Modifier;
using UnityEngine;

namespace MusicGame.Gameplay.Basic.Falling
{
	public sealed class ChunkedColliderModifier : IColliderModifier
	{
		private readonly List<Collider> colliders = new();
		private Modifier<bool>? enabledModifier;
		private bool isEnabled = true;
		private int layer;
		private bool hasLayer;

		public Modifier<bool> EnabledModifier => enabledModifier ??= new(
			() => isEnabled,
			SetEnabled,
			_ => true);

		public void SetEnabled(bool value)
		{
			isEnabled = value;
			foreach (var collider in colliders) collider.enabled = value;
		}

		public void SetLayer(int targetLayer)
		{
			layer = targetLayer;
			hasLayer = true;
			foreach (var collider in colliders) collider.gameObject.layer = targetLayer;
		}

		public void Attach(Collider? collider)
		{
			if (collider is null) return;
			colliders.Add(collider);
			collider.enabled = isEnabled;
			if (hasLayer) collider.gameObject.layer = layer;
		}

		public void Detach(Collider? collider)
		{
			if (collider is null) return;
			colliders.Remove(collider);
		}

		public void DetachAll() => colliders.Clear();
	}
}
