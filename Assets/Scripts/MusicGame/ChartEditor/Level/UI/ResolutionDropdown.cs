#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using T3Framework.Runtime.Extensions;
using T3Framework.Runtime.Setting;
using TMPro;
using UnityEngine;

namespace MusicGame.ChartEditor.Level.UI
{
	public class ResolutionDropdown : MonoBehaviour
	{
		// Serializable and Public
		[SerializeField] private TMP_Dropdown resolutionDropdown = default!;
		[SerializeField] private float pollInterval = 10f;

		// Private
		private (int width, int height)[] resolutionOptions = default!;
		private int lastWidth;
		private int lastHeight;
		private CancellationTokenSource? pollCts;

		// Static
		private const int CustomOptionValue = -1;

		// Defined Functions
		public void OnResolutionDropdownValueChanged(int choice)
		{
			var (width, height) = resolutionOptions[choice];
			if (width < 0 || height < 0) return;
			ISingletonSetting<EditorSetting>.Instance.WindowResolution.Value = $"{width}x{height}";
		}

		private async UniTaskVoid PollResolution(CancellationToken token)
		{
			while (!token.IsCancellationRequested)
			{
				await UniTask.Delay(
					TimeSpan.FromSeconds(pollInterval),
					ignoreTimeScale: true,
					cancellationToken: token);
				if (Screen.width != lastWidth || Screen.height != lastHeight)
				{
					SyncWithCurrentResolution();
				}
			}
		}

		private void SyncWithCurrentResolution()
		{
			lastWidth = Screen.width;
			lastHeight = Screen.height;
			var selectedIndex = resolutionOptions.Length - 1;
			for (var i = 0; i < resolutionOptions.Length; i++)
			{
				var (width, height) = resolutionOptions[i];
				if (width < 0 || height < 0) continue;
				if (width == lastWidth && height == lastHeight)
				{
					selectedIndex = i;
					break;
				}
			}

			resolutionDropdown.SetValueWithoutNotify(selectedIndex);
		}

		// System Functions
		private void Awake()
		{
			resolutionDropdown.onValueChanged.AddListener(OnResolutionDropdownValueChanged);
			List<(int width, int height)> choices = new();
			foreach (var choice in ISingletonSetting<EditorSetting>.Instance.ResolutionChoices.Value)
			{
				if (EditorSetting.TryParseResolution(choice, out var width, out var height))
				{
					choices.Add((width, height));
				}
			}

			choices.Add((CustomOptionValue, CustomOptionValue));
			resolutionOptions = resolutionDropdown.SetOptions(
				choices,
				option => option.width < 0 || option.height < 0 ? "Custom" : $"{option.width}x{option.height}");
		}

		private void OnEnable()
		{
			SyncWithCurrentResolution();
			pollCts?.Cancel();
			pollCts?.Dispose();
			pollCts = new();
			PollResolution(pollCts.Token).Forget();
		}

		private void OnDisable()
		{
			pollCts?.Cancel();
			pollCts?.Dispose();
			pollCts = null;
		}
	}
}