#nullable enable

using System.Linq;
using MusicGame.Utility.UI;
using T3Framework.Preset.Event;
using T3Framework.Runtime.Event;
using T3Framework.Runtime.Serialization.Inspector;
using T3Framework.Runtime.VContainer;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using Yarn.Unity;

namespace MusicGame.EditorTutorial
{
	public class OpenTutorialButtons : HierarchySystem<OpenTutorialButtons>
	{
		// Serializable and Public
		[SerializeField] private InspectorDictionary<Button, string> tutorialButtons = default!;
		[SerializeField] private RectTransform stagePanelContent = default!;

		// Event Registrars
		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new UnionRegistrar(() =>
			{
				ButtonRegistrar[] registrars = new ButtonRegistrar[tutorialButtons.Value.Count];
				int i = 0;
				foreach (var pair in tutorialButtons.Value)
				{
					registrars[i++] = new ButtonRegistrar(pair.Key, () => OpenTutorial(pair.Value));
				}

				return registrars.Cast<IEventRegistrar>();
			})
		};

		// Private
		[Inject] private readonly DialogueRunner dialogueRunner = default!;
		[Inject] private readonly TutorialTaskDispatcher tutorialTaskDispatcher = default!;

		// Defined Functions
		private void OpenTutorial(string tutorialName)
		{
			DockPanelUtility.TryActivateTab(stagePanelContent);
			tutorialTaskDispatcher.SetInputBlocked(true);
			dialogueRunner.StartDialogue(tutorialName);
		}
	}
}