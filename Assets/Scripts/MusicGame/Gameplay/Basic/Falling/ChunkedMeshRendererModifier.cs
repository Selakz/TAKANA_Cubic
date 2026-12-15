#nullable enable

using System.Collections.Generic;
using T3Framework.Preset.Wrapper;
using T3Framework.Runtime.Modifier;
using UnityEngine;

namespace MusicGame.Gameplay.Basic.Falling
{
	public sealed class ChunkedMeshRendererModifier : RendererModifier, ISpriteModifier
	{
		private readonly struct MaterialBackup
		{
			public Color Color { get; }
			public Texture? MainTexture { get; }
			public float LeftBorderPixels { get; }
			public float RightBorderPixels { get; }
			public float PixelsPerUnit { get; }
			public bool HasHoldBorderProps { get; }

			public MaterialBackup(Material material)
			{
				Color = material.color;
				MainTexture = material.mainTexture;
				HasHoldBorderProps = material.HasProperty(leftBorderPixelsId) &&
				                     material.HasProperty(rightBorderPixelsId) &&
				                     material.HasProperty(pixelsPerUnitId);
				if (HasHoldBorderProps)
				{
					LeftBorderPixels = material.GetFloat(leftBorderPixelsId);
					RightBorderPixels = material.GetFloat(rightBorderPixelsId);
					PixelsPerUnit = material.GetFloat(pixelsPerUnitId);
				}
				else
				{
					LeftBorderPixels = 0f;
					RightBorderPixels = 0f;
					PixelsPerUnit = 256f;
				}
			}
		}

		private static readonly int leftBorderPixelsId = Shader.PropertyToID("_LeftBorderPixels");
		private static readonly int rightBorderPixelsId = Shader.PropertyToID("_RightBorderPixels");
		private static readonly int pixelsPerUnitId = Shader.PropertyToID("_PixelsPerUnit");

		private readonly List<MeshRenderer> renderers = new();
		private readonly Dictionary<MeshRenderer, MaterialBackup> defaultMaterials = new();

		private Modifier<Color>? colorModifier;
		private Modifier<int>? sortingOrderModifier;
		private Modifier<Sprite?>? spriteModifier;
		private Color? defaultColor;
		private Sprite? overrideSprite;

		public override Renderer Value => renderers.Count > 0 ? renderers[0] : default!;

		public override Modifier<Color> ColorModifier => colorModifier ??= new(
			() => renderers.Count > 0 ? renderers[0].material.color : defaultColor ?? Color.white,
			value =>
			{
				foreach (var r in renderers) r.material.color = value;
			},
			_ => defaultColor ?? Color.white);

		public override Modifier<int> SortingOrderModifier => sortingOrderModifier ??= new(
			() => renderers.Count > 0 ? renderers[0].sortingOrder : 0,
			value =>
			{
				foreach (var r in renderers) r.sortingOrder = value;
			},
			_ => 0);

		public Modifier<Sprite?> SpriteModifier => spriteModifier ??= new(
			() => overrideSprite,
			value =>
			{
				overrideSprite = value;
				foreach (var r in renderers) ApplySprite(r, value);
			},
			_ => null);

		public void Attach(MeshRenderer renderer)
		{
			renderers.Add(renderer);
			var material = renderer.material;
			defaultColor ??= material.color;
			defaultMaterials.TryAdd(renderer, new(material));
			ApplySprite(renderer, overrideSprite);
			ColorModifier.Update();
			SortingOrderModifier.Update();
		}

		public void Detach(MeshRenderer renderer)
		{
			RestoreDefaultMaterial(renderer);
			defaultMaterials.Remove(renderer);
			renderers.Remove(renderer);
		}

		public void DetachAll()
		{
			foreach (var r in renderers) RestoreDefaultMaterial(r);
			defaultMaterials.Clear();
			renderers.Clear();
		}

		private void ApplySprite(MeshRenderer renderer, Sprite? sprite)
		{
			if (sprite is null)
			{
				RestoreDefaultTexture(renderer);
				return;
			}

			var material = renderer.material;
			material.mainTexture = sprite.texture;
			if (defaultMaterials.TryGetValue(renderer, out var backup) && backup.HasHoldBorderProps)
			{
				material.SetFloat(leftBorderPixelsId, sprite.border.x);
				material.SetFloat(rightBorderPixelsId, sprite.border.z);
				material.SetFloat(pixelsPerUnitId, sprite.pixelsPerUnit);
			}
		}

		private void RestoreDefaultTexture(MeshRenderer renderer)
		{
			if (!defaultMaterials.TryGetValue(renderer, out var backup)) return;
			var material = renderer.material;
			material.mainTexture = backup.MainTexture;
			if (backup.HasHoldBorderProps)
			{
				material.SetFloat(leftBorderPixelsId, backup.LeftBorderPixels);
				material.SetFloat(rightBorderPixelsId, backup.RightBorderPixels);
				material.SetFloat(pixelsPerUnitId, backup.PixelsPerUnit);
			}
		}

		private void RestoreDefaultMaterial(MeshRenderer renderer)
		{
			if (!defaultMaterials.TryGetValue(renderer, out var backup)) return;
			renderer.material.color = backup.Color;
			RestoreDefaultTexture(renderer);
		}
	}
}