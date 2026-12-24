#nullable enable

using Cysharp.Threading.Tasks;
using T3Framework.Runtime;
using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using App.AutoUpdate.Model;
using T3Framework.Runtime.Log;
using Velopack;
using Velopack.Sources;
#endif

namespace App.AutoUpdate
{
	public enum CheckUpdateResult
	{
		Latest,
		HasUpdate,
		Failed,
		Unsupported
	}

	public class AutoUpdateHandler : T3MonoBehaviour
	{
		// Serializable and Public
		[SerializeField] private AutoUpdateConfig config = default!;
		[SerializeField] private VersionStatusDataContainer versionStatusDataContainer = default!;
		[SerializeField] private DownloadProgressDataContainer downloadProgressDataContainer = default!;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
		// Private
		private UpdateManager updateManager = default!;
		private UpdateInfo? pendingUpdate;

		// System Functions
		protected override void Awake()
		{
			base.Awake();
			updateManager = new UpdateManager(new SimpleWebSource(config.feedUrl));
		}
#endif

		// Defined Functions
		public async UniTask<CheckUpdateResult> BeginCheckUpdateProcess()
		{
#if !UNITY_STANDALONE_WIN || UNITY_EDITOR
			versionStatusDataContainer.Property.Value = VersionStatus.Latest;
			await UniTask.CompletedTask;
			return CheckUpdateResult.Failed;
#else
			if (!updateManager.IsInstalled)
			{
				versionStatusDataContainer.Property.Value = VersionStatus.Latest;
				return CheckUpdateResult.Unsupported;
			}

			if (updateManager.UpdatePendingRestart is { } pendingRestart)
			{
				versionStatusDataContainer.TargetVersionDescriptor = new VersionDescriptor(
					pendingRestart.Version.ToString(),
					pendingRestart.NotesMarkdown);
				versionStatusDataContainer.Property.Value = VersionStatus.HasUpdateAndHasDownloaded;
				versionStatusDataContainer.Property.AddUpNotify();
				return CheckUpdateResult.HasUpdate;
			}

			try
			{
				var updateInfo = await updateManager.CheckForUpdatesAsync();
				await UniTask.SwitchToMainThread();
				if (updateInfo is null)
				{
					pendingUpdate = null;
					versionStatusDataContainer.Property.Value = VersionStatus.Latest;
					return CheckUpdateResult.Latest;
				}

				pendingUpdate = updateInfo;
				var target = updateInfo.TargetFullRelease;
				versionStatusDataContainer.TargetVersionDescriptor = new VersionDescriptor(
					target.Version.ToString(),
					target.NotesMarkdown);
				versionStatusDataContainer.Property.Value = VersionStatus.HasUpdateAndNotDownloaded;
				versionStatusDataContainer.Property.AddUpNotify();
				return CheckUpdateResult.HasUpdate;
			}
			catch (Exception ex)
			{
				await UniTask.SwitchToMainThread();
				Debug.LogWarning($"Failed to check for updates: {ex}");
				return CheckUpdateResult.Failed;
			}
#endif
		}

		public async UniTaskVoid BeginDownloadProcess()
		{
#if !UNITY_STANDALONE_WIN || UNITY_EDITOR
			await UniTask.CompletedTask;
#else
			if (!updateManager.IsInstalled || pendingUpdate is null) return;

			var status = versionStatusDataContainer.Property.Value;
			if (status is not VersionStatus.HasUpdateAndNotDownloaded)
			{
				versionStatusDataContainer.Property.ForceNotify();
				return;
			}

			versionStatusDataContainer.Property.Value = VersionStatus.HasUpdateAndIsDownloading;
			try
			{
				await updateManager.DownloadUpdatesAsync(pendingUpdate, OnProgress);
				await UniTask.SwitchToMainThread();
				versionStatusDataContainer.Property.Value = VersionStatus.HasUpdateAndHasDownloaded;
				T3Logger.Log("Notice", "AutoUpdate_DownloadSuccess", T3LogType.Success);
			}
			catch (Exception ex)
			{
				await UniTask.SwitchToMainThread();
				Debug.LogError($"Failed to download update: {ex}");
				versionStatusDataContainer.Property.Value = VersionStatus.HasUpdateAndNotDownloaded;
				T3Logger.Log("Notice", "AutoUpdate_DownloadFail", T3LogType.Warn);
			}

			void OnProgress(int percentage)
			{
				UniTask.Post(() => downloadProgressDataContainer.Property.Value = new(percentage));
			}
#endif
		}

		public void BeginInstallProcess()
		{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
			if (!updateManager.IsInstalled) return;
			var target = pendingUpdate?.TargetFullRelease ?? updateManager.UpdatePendingRestart;
			if (target is null) return;

			updateManager.WaitExitThenApplyUpdates(target, silent: false, restart: true);
			Application.Quit();
#endif
		}
	}
}