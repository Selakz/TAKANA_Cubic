#nullable enable

using System;
using DynamicPanels;
using T3Framework.Preset.Event;
using T3Framework.Runtime.Event;
using T3Framework.Runtime.I18N;
using T3Framework.Runtime.Serialization.Inspector;
using T3Framework.Runtime.VContainer;
using UnityEngine;

namespace MusicGame.ChartEditor.Level.UI
{
	public class DockTabI18NSystem : HierarchySystem<DockTabI18NSystem>
	{
		// Serializable and Public
		[SerializeField] private InspectorDictionary<string, string> tabI18NKeys = default!;

		// Event Registrars
		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			CustomRegistrar.Generic<Action<LanguagePack>>(
				handler => I18NSystem.OnLanguageChanged += handler,
				handler => I18NSystem.OnLanguageChanged -= handler,
				_ => RefreshAllTabs()),
			new PropertyRegistrar<bool>(I18NSystem.IsLoaded, RefreshAllTabs),
			CustomRegistrar.Generic<PanelNotificationCenter.TabDelegate>(
				handler => PanelNotificationCenter.OnTabCreated += handler,
				handler => PanelNotificationCenter.OnTabCreated -= handler,
				_ => RefreshAllTabs())
		};

		// Defined Functions
		private void RefreshAllTabs()
		{
			if (!I18NSystem.IsLoaded.Value) return;

			foreach (var (tabId, i18nKey) in tabI18NKeys.Value)
			{
				if (PanelNotificationCenter.TryGetTab(tabId, out var tab) && tab != null)
				{
					tab.Label = I18NSystem.GetText(i18nKey);
				}
			}
		}

		// System Functions
		void Start()
		{
			RefreshAllTabs();
		}
	}
}
