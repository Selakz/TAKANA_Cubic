#nullable enable

using MusicGame.Gameplay.Level;
using T3Framework.Preset.Event;
using T3Framework.Runtime;
using T3Framework.Runtime.Event;
using T3Framework.Runtime.Extensions;
using T3Framework.Runtime.I18N;
using T3Framework.Runtime.VContainer;
using T3Framework.Static.Event;
using TMPro;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace MusicGame.ChartEditor.Level.UI
{
	public class SongInfoInputField : T3MonoBehaviour, ISelfInstaller
	{
		// Serializable and Public
		[SerializeField] private TMP_InputField musicNameInputField = default!;
		[SerializeField] private TMP_InputField composerInputField = default!;
		[SerializeField] private TMP_InputField charterInputField = default!;
		[SerializeField] private TMP_InputField illustratorInputField = default!;
		[SerializeField] private TMP_InputField bpmDisplayInputField = default!;

		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new PropertyRegistrar<LevelInfo?>(levelInfo, UpdateUI),
			new PropertyRegistrar<SongInfo?>(songInfo, UpdateUI),
			new InputFieldRegistrar(
				musicNameInputField, InputFieldRegistrar.RegisterTarget.OnEndEdit, OnMusicNameInputFieldEndEdit),
			new InputFieldRegistrar(
				composerInputField, InputFieldRegistrar.RegisterTarget.OnEndEdit, OnComposerInputFieldEndEdit),
			new InputFieldRegistrar(
				charterInputField, InputFieldRegistrar.RegisterTarget.OnEndEdit, OnCharterInputFieldEndEdit),
			new InputFieldRegistrar(
				illustratorInputField, InputFieldRegistrar.RegisterTarget.OnEndEdit, OnIllustratorInputFieldEndEdit),
			new InputFieldRegistrar(
				bpmDisplayInputField, InputFieldRegistrar.RegisterTarget.OnEndEdit, OnBpmDisplayInputFieldEndEdit)
		};

		// Private
		private NotifiableProperty<LevelInfo?> levelInfo = default!;
		private NotifiableProperty<SongInfo?> songInfo = default!;

		private void UpdateUI()
		{
			var info = levelInfo.Value;
			var song = songInfo.Value;
			if (info is null || song is null) return;

			musicNameInputField.SetTextWithoutNotify(song.Title[Language.English]);
			composerInputField.SetTextWithoutNotify(song.Composer[Language.English]);
			var difficulties = song.Difficulties;
			difficulties.AddIf(info.Difficulty, new(), !difficulties.ContainsKey(info.Difficulty));
			charterInputField.SetTextWithoutNotify(difficulties[info.Difficulty].Charter[Language.English]);
			illustratorInputField.SetTextWithoutNotify(song.Illustrator[Language.English]);
			bpmDisplayInputField.SetTextWithoutNotify(song.BpmDisplay);
		}

		// Constructor
		[Inject]
		private void Construct(
			NotifiableProperty<LevelInfo?> levelInfo,
			NotifiableProperty<SongInfo?> songInfo)
		{
			this.levelInfo = levelInfo;
			this.songInfo = songInfo;
		}

		public void SelfInstall(IContainerBuilder builder) => builder.RegisterComponent(this);

		// Event Handlers
		private void OnMusicNameInputFieldEndEdit(string content)
		{
			var song = songInfo.Value;
			if (song is null) return;

			song.Title[Language.English] = content;
			songInfo.ForceNotify();
		}

		private void OnComposerInputFieldEndEdit(string content)
		{
			var song = songInfo.Value;
			if (song is null) return;

			song.Composer[Language.English] = content;
			songInfo.ForceNotify();
		}

		private void OnCharterInputFieldEndEdit(string content)
		{
			var info = levelInfo.Value;
			var song = songInfo.Value;
			if (info is null || song is null) return;

			var difficulty = info.Difficulty;
			var difficulties = song.Difficulties;
			difficulties.AddIf(difficulty, new(), !difficulties.ContainsKey(difficulty));
			difficulties[difficulty].Charter[Language.English] = content;
			songInfo.ForceNotify();
		}

		private void OnIllustratorInputFieldEndEdit(string content)
		{
			var song = songInfo.Value;
			if (song is null) return;

			song.Illustrator[Language.English] = content;
			songInfo.ForceNotify();
		}

		private void OnBpmDisplayInputFieldEndEdit(string content)
		{
			var song = songInfo.Value;
			if (song is null) return;

			song.BpmDisplay = content;
			songInfo.ForceNotify();
		}
	}
}