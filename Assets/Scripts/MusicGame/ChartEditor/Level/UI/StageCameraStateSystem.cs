#nullable enable

using System;
using DynamicPanels;
using MusicGame.Gameplay.Audio;
using T3Framework.Preset.DataContainers;
using T3Framework.Preset.Event;
using T3Framework.Runtime.Event;
using T3Framework.Runtime.Input;
using T3Framework.Runtime.Log;
using T3Framework.Runtime.VContainer;
using T3Framework.Static;
using UnityEngine;
using VContainer;

namespace MusicGame.ChartEditor.Level.UI
{
	public class StageCameraStateSystem : HierarchySystem<StageCameraStateSystem>
	{
		// Serializable and Public
		[SerializeField] private Camera playfieldCamera = default!;
		[SerializeField] private BoolDataContainer isInRecordModeDataContainer = default!;
		[SerializeField] private BoolDataContainer isStageCameraEnabledDataContainer = default!;
		[SerializeField] private GameObject editorCanvas = default!;
		[SerializeField] private GameObject fullScreenCanvas = default!;
		[SerializeField] private string stageTabId = "stage-panel";

		// Event Registrars
		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new PropertyRegistrar<bool>(isInRecordModeDataContainer.Property, OnRecordModeChanged),
			new PropertyRegistrar<bool>(isStageCameraEnabledDataContainer.Property, OnStageCameraEnabledChanged),
			CustomRegistrar.Generic<PanelNotificationCenter.TabDelegate>(
				handler => PanelNotificationCenter.OnActiveTabChanged += handler,
				handler => PanelNotificationCenter.OnActiveTabChanged -= handler,
				_ => SyncStageCameraEnabled()),
			CustomRegistrar.Generic<PanelNotificationCenter.TabDelegate>(
				handler => PanelNotificationCenter.OnTabDestroyed += handler,
				handler => PanelNotificationCenter.OnTabDestroyed -= handler,
				_ => SyncStageCameraEnabled())
		};

		// Private
		[Inject] private readonly IGameAudioPlayer music = default!;

		private IDisposable? inputDisableHandle;
		private bool hasSyncedRecordMode;
		private bool lastRecordMode;
		private bool hasInitializedTabState;

		// Defined Functions
		private void OnRecordModeChanged(bool isInRecordMode)
		{
			bool enteredRecordMode = hasSyncedRecordMode && !lastRecordMode && isInRecordMode;
			hasSyncedRecordMode = true;
			lastRecordMode = isInRecordMode;

			if (isInRecordMode)
			{
				editorCanvas.SetActive(false);
				fullScreenCanvas.SetActive(true);
				if (enteredRecordMode)
				{
					T3Logger.Log("Notice", "App_RecordModeHint", T3LogType.Info);
				}
			}
			else
			{
				fullScreenCanvas.SetActive(false);
				editorCanvas.SetActive(true);
			}

			SyncStageCameraEnabled();
		}

		private void OnStageCameraEnabledChanged(bool isEnabled)
		{
			playfieldCamera.enabled = isEnabled;
			if (isEnabled)
			{
				inputDisableHandle?.Dispose();
				inputDisableHandle = null;
			}
			else
			{
				if (music.IsPlaying) music.Pause();
				inputDisableHandle ??= ISingleton<InputManager>.Instance.DisableInput();
			}
		}

		private void SyncStageCameraEnabled()
		{
			if (isInRecordModeDataContainer.Property.Value)
			{
				isStageCameraEnabledDataContainer.Property.Value = true;
				return;
			}

			if (!PanelNotificationCenter.TryGetTab(stageTabId, out var tab) || tab == null)
			{
				if (hasInitializedTabState)
				{
					isStageCameraEnabledDataContainer.Property.Value = false;
				}
				return;
			}

			hasInitializedTabState = true;
			bool isTabVisible = tab.Panel != null && tab.Panel.ActiveTab == tab.Index;
			isStageCameraEnabledDataContainer.Property.Value = isTabVisible;
		}

		// System Functions
		void Start()
		{
			hasInitializedTabState = true;
			SyncStageCameraEnabled();
		}

		protected override void OnDisable()
		{
			inputDisableHandle?.Dispose();
			inputDisableHandle = null;
			base.OnDisable();
		}
	}
}
