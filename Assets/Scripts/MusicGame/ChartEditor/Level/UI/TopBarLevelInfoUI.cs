#nullable enable

using System;
using System.Collections.Generic;
using MusicGame.Gameplay.Level;
using T3Framework.Preset.Event;
using T3Framework.Runtime.Event;
using T3Framework.Runtime.I18N;
using T3Framework.Runtime.VContainer;
using T3Framework.Static.Event;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MusicGame.ChartEditor.Level.UI
{
	public class TopBarLevelInfoUI : HierarchySystem<TopBarLevelInfoUI>
	{
		// Serializable and Public
		[SerializeField] private TMP_Text songTitleText = default!;
		[SerializeField] private TMP_Text difficultyText = default!;
		[SerializeField] private Image difficultyBackground = default!;
		[SerializeField] private DifficultyConfig difficultyConfig = default!;

		// Event Registrars
		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new PropertyRegistrar<LevelInfo?>(levelInfo, Refresh),
			new PropertyRegistrar<SongInfo?>(songInfo, Refresh),
			CustomRegistrar.Generic<Action<LanguagePack>>(
				handler => I18NSystem.OnLanguageChanged += handler,
				handler => I18NSystem.OnLanguageChanged -= handler,
				_ => Refresh())
		};

		// Private
		[Inject] private NotifiableProperty<LevelInfo?> levelInfo = default!;
		[Inject] private NotifiableProperty<SongInfo?> songInfo = default!;

		// Defined Functions
		private void Refresh()
		{
			var info = levelInfo.Value;
			var song = songInfo.Value;
			if (info is null || song is null)
			{
				songTitleText.text = string.Empty;
				difficultyText.text = string.Empty;
				difficultyBackground.color = Color.clear;
				return;
			}

			songTitleText.text = song.Title.Value;
			var (name, color, _) = DifficultyCatalog.ResolveNameColor(
				song, info.Difficulty, difficultyConfig);
			var levelDisplay = song.Difficulties.GetValueOrDefault(info.Difficulty)?.LevelDisplay ?? "00";
			difficultyText.text = string.IsNullOrEmpty(name) ? levelDisplay : $"{name} {levelDisplay}";
			difficultyBackground.color = color;
		}
	}
}
