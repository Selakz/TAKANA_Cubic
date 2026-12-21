#nullable enable

using MusicGame.ChartEditor.Message;
using MusicGame.Gameplay.Level;
using T3Framework.Runtime.Log;
using T3Framework.Runtime.VContainer;
using T3Framework.Static.Event;
using UnityEngine;
using VContainer;

namespace MusicGame.ChartEditor.Level
{
	public class EditorInstaller : HierarchyInstaller
	{
		[SerializeField] private MessageBox messageBox = default!;

		public override void SelfInstall(IContainerBuilder builder)
		{
			builder.RegisterInstance(messageBox);
			builder.RegisterInstance(new NotifiableProperty<SongInfo?>(null))
				.As<NotifiableProperty<SongInfo?>>();
		}

		// Event Handlers
		private void OnLogMessageRaw(string message)
		{
			messageBox.ShowConfirm(message, null, false);
		}

		// System Functions
		void OnEnable()
		{
			T3Logger.AddListener("MessageRaw", OnLogMessageRaw);
		}

		void OnDisable()
		{
			T3Logger.RemoveListener("MessageRaw", OnLogMessageRaw);
		}
	}
}