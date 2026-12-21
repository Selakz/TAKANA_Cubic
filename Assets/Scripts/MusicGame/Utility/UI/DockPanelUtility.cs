#nullable enable

using DynamicPanels;
using UnityEngine;

namespace MusicGame.Utility.UI
{
	/// <summary> Helper methods for activating DynamicPanels tabs by content or tab id. </summary>
	public static class DockPanelUtility
	{
		public static bool TryActivateTab(RectTransform content)
		{
			var tab = PanelUtils.GetAssociatedTab(content);
			if (tab == null || tab.Panel == null) return false;
			tab.Panel.ActiveTab = tab.Index;
			return true;
		}

		public static bool TryActivateTab(string tabId)
		{
			if (!PanelNotificationCenter.TryGetTab(tabId, out var tab)) return false;
			if (tab == null || tab.Panel == null) return false;
			tab.Panel.ActiveTab = tab.Index;
			return true;
		}
	}
}
