#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using MusicGame.Gameplay.Basic;
using T3Framework.Preset.Wrapper;
using T3Framework.Runtime.ECS;
using T3Framework.Runtime.Modifier;
using UnityEngine;

namespace MusicGame.ChartEditor.Select
{
	[Serializable]
	public struct TextureAlignInfo
	{
		public string textureName;
		public Vector2 offset;
		public int updateInterval;
		public int colliderLayer;
	}

	public class SelectColliderPlugin : MonoBehaviour, IColliderModifier
	{
		// Serializable and Public
		[SerializeField] private BoxCollider boxCollider = default!;

		public IColliderModifier ColliderModifier => this;

		public Modifier<bool> EnabledModifier => enabledModifier ??= new(
			() => isColliderEnabled,
			value =>
			{
				isColliderEnabled = value;
				if (curvedPresenter is not null)
				{
					boxCollider.enabled = false;
					curvedPresenter.SetColliderEnabled(value);
				}
				else
				{
					boxCollider.enabled = value;
				}
			},
			_ => true);

		// Private
		private const float OutWidth = 0.2f;
		private Modifier<bool>? enabledModifier;
		private ICurvedColliderPresenter? curvedPresenter;
		private CancellationTokenSource? tokenSource;
		private bool isColliderEnabled = true;

		// Defined Functions
		public void Configure(TextureAlignInfo alignInfo)
		{
			CancelAlign();
			var handler = GetComponent<PrefabHandler>();
			if (handler.Parent?.TryScript<ICurvedColliderPresenter>() is { } targetCurved)
			{
				curvedPresenter = targetCurved;
				boxCollider.enabled = false;
				curvedPresenter.SetColliderLayer(alignInfo.colliderLayer);
				EnabledModifier.Update();
			}
			else
			{
				curvedPresenter = null;
				gameObject.layer = alignInfo.colliderLayer;
				EnabledModifier.Update();
				StartAligning(handler, alignInfo);
			}
		}

		public void ResetCollider()
		{
			CancelAlign();
			curvedPresenter?.SetColliderEnabled(true);
			curvedPresenter = null;
		}

		private void StartAligning(PrefabHandler handler, TextureAlignInfo alignInfo)
		{
			var presenter = handler.Parent?.TryScript<IT3ModelViewPresenter>();
			if (presenter is null ||
			    !presenter.Textures.TryGetValue(alignInfo.textureName, out var modifier) ||
			    modifier.Value is not SpriteRenderer texture)
			{
				return;
			}

			tokenSource = new();
			AlignAsync(tokenSource.Token, alignInfo.updateInterval, alignInfo.offset, texture).Forget();
		}

		private void CancelAlign()
		{
			tokenSource?.Cancel();
			tokenSource?.Dispose();
			tokenSource = null;
		}

		private async UniTaskVoid AlignAsync(CancellationToken token, int delay, Vector2 offset, SpriteRenderer texture)
		{
			while (!token.IsCancellationRequested && texture != null && boxCollider != null)
			{
				var width = texture.size.x;
				var height = texture.size.y;
				if (offset != Vector2.zero)
				{
					boxCollider.center = new(offset.x * width, offset.y * height, boxCollider.center.z);
				}

				boxCollider.size = new(Mathf.Max(width, OutWidth), Mathf.Max(height, OutWidth), boxCollider.size.z);

				if (delay > 0) await UniTask.Delay(delay, cancellationToken: token);
				else await UniTask.DelayFrame(1, cancellationToken: token);
			}
		}

		// System Functions
		void OnEnable()
		{
			transform.localPosition = Vector3.zero;
			boxCollider.center = new(0, 0, boxCollider.center.z);
		}

		void OnDisable()
		{
			CancelAlign();
		}

		void OnDestroy()
		{
			CancelAlign();
		}
	}
}