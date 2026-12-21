#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using DynamicPanels;
using T3Framework.Preset.Event;
using T3Framework.Runtime.Event;
using T3Framework.Runtime.VContainer;
using UnityEngine;
using UnityEngine.UI;

namespace MusicGame.ChartEditor.Level.UI
{
	public class EditorDockLayoutManager : HierarchySystem<EditorDockLayoutManager>
	{
		// Serializable and Public
		[SerializeField] private DynamicPanelsCanvas workspaceCanvas = default!;
		[SerializeField] private Button resetLayoutButton = default!;
		[SerializeField] private string layoutFileName = "EditorLayout.bin";
		[SerializeField] private List<string> requiredTabIds = new();

		// Event Registrars
		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new ButtonRegistrar(resetLayoutButton, ResetToDefaultLayout),
			CustomRegistrar.Generic<Action>(
				handler => Application.quitting += handler,
				handler => Application.quitting -= handler,
				OnApplicationQuitting),
			CustomRegistrar.Generic<PanelNotificationCenter.TabDelegate>(
				handler => PanelNotificationCenter.OnStoppedDraggingTab += handler,
				handler => PanelNotificationCenter.OnStoppedDraggingTab -= handler,
				OnTabInteraction),
			CustomRegistrar.Generic<PanelNotificationCenter.TabDelegate>(
				handler => PanelNotificationCenter.OnActiveTabChanged += handler,
				handler => PanelNotificationCenter.OnActiveTabChanged -= handler,
				OnTabInteraction)
		};

		// Private
		private static readonly byte[] FileHeader = { (byte)'T', (byte)'3', (byte)'L', 1 };

		private byte[]? defaultLayoutBytes;
		private byte[]? resetSnapshotBytes;
		private bool skipSaveOnQuit;

		private string LayoutFilePath => Path.Combine(Application.persistentDataPath, "Settings", layoutFileName);

		// Defined Functions
		private void ResetToDefaultLayout()
		{
			if (defaultLayoutBytes is not null)
			{
				PanelSerialization.DeserializeCanvasFromArray(workspaceCanvas, defaultLayoutBytes);
				workspaceCanvas.ForceRebuildLayoutImmediate();
			}

			resetSnapshotBytes = PanelSerialization.SerializeCanvasToArray(workspaceCanvas);
			TryDeleteLayoutFile();
			skipSaveOnQuit = true;
		}

		private void OnApplicationQuitting()
		{
			try
			{
				var payload = PanelSerialization.SerializeCanvasToArray(workspaceCanvas);
				if (payload is null || payload.Length == 0) return;

				if (skipSaveOnQuit &&
				    resetSnapshotBytes is not null &&
				    payload.AsSpan().SequenceEqual(resetSnapshotBytes))
				{
					return;
				}

				var filePath = LayoutFilePath;
				var directory = Path.GetDirectoryName(filePath);
				if (!string.IsNullOrEmpty(directory))
				{
					Directory.CreateDirectory(directory);
				}

				var data = new byte[FileHeader.Length + payload.Length];
				Buffer.BlockCopy(FileHeader, 0, data, 0, FileHeader.Length);
				Buffer.BlockCopy(payload, 0, data, FileHeader.Length, payload.Length);
				File.WriteAllBytes(filePath, data);
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"Failed to save editor dock layout: {ex.Message}");
			}
		}

		private void OnTabInteraction(PanelTab tab)
		{
			skipSaveOnQuit = false;
		}

		private void TryDeleteLayoutFile()
		{
			try
			{
				var filePath = LayoutFilePath;
				if (File.Exists(filePath))
				{
					File.Delete(filePath);
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"Failed to delete editor dock layout file: {ex.Message}");
			}
		}

		// System Functions
		void Start()
		{
			defaultLayoutBytes = PanelSerialization.SerializeCanvasToArray(workspaceCanvas);
			TryLoadSavedLayout();
			workspaceCanvas.ForceRebuildLayoutImmediate();
			return;

			void TryLoadSavedLayout()
			{
				var filePath = LayoutFilePath;
				if (!File.Exists(filePath)) return;

				try
				{
					var data = File.ReadAllBytes(filePath);
					if (!HasValidHeader(data))
					{
						FallbackToDefault("Invalid layout file header");
						return;
					}

					var payload = new byte[data.Length - FileHeader.Length];
					Buffer.BlockCopy(data, FileHeader.Length, payload, 0, payload.Length);
					PanelSerialization.DeserializeCanvasFromArray(workspaceCanvas, payload);
					workspaceCanvas.ForceRebuildLayoutImmediate();

					if (!IsLayoutValid())
					{
						FallbackToDefault("Saved layout failed integrity check");
					}
				}
				catch (Exception ex)
				{
					FallbackToDefault($"Failed to load layout file: {ex.Message}");
				}
			}

			bool HasValidHeader(byte[] data)
			{
				if (data.Length <= FileHeader.Length) return false;
				for (int i = 0; i < FileHeader.Length; i++)
				{
					if (data[i] != FileHeader[i]) return false;
				}

				return true;
			}

			bool IsLayoutValid()
			{
				if (workspaceCanvas.PreventFloatingPanels &&
				    HasFloatingPanels(workspaceCanvas.UnanchoredPanelGroup))
				{
					return false;
				}

				foreach (var tabId in requiredTabIds)
				{
					if (!PanelNotificationCenter.TryGetTab(tabId, out var tab) ||
					    tab == null ||
					    tab.Panel == null ||
					    tab.Panel.Canvas != workspaceCanvas ||
					    !tab.Panel.IsDocked)
					{
						return false;
					}
				}

				return true;

				bool HasFloatingPanels(PanelGroup group)
				{
					for (int i = 0; i < group.Count; i++)
					{
						if (group[i] is Panel panel)
						{
							if (panel.NumberOfTabs > 0) return true;
						}
						else if (group[i] is PanelGroup subGroup && HasFloatingPanels(subGroup))
						{
							return true;
						}
					}

					return false;
				}
			}

			void FallbackToDefault(string reason)
			{
				Debug.LogWarning($"Editor dock layout reset to default ({reason}).");
				if (defaultLayoutBytes is not null)
				{
					PanelSerialization.DeserializeCanvasFromArray(workspaceCanvas, defaultLayoutBytes);
				}

				TryDeleteLayoutFile();
			}
		}
	}
}
