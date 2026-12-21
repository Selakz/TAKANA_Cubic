#nullable enable

using T3Framework.Preset.DataContainers;
using T3Framework.Preset.Event;
using T3Framework.Runtime;
using T3Framework.Runtime.Event;
using UnityEngine;
using UnityEngine.UI;

namespace MusicGame.ChartEditor.Record.UI
{
	public class RecordModeButton : T3MonoBehaviour
	{
		// Serializable and Public
		[SerializeField] private Button button = default!;
		[SerializeField] private BoolDataContainer isInRecordModeDataContainer = default!;

		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new ButtonRegistrar(button, () =>
				isInRecordModeDataContainer.Property.Value = !isInRecordModeDataContainer.Property.Value)
		};
	}
}