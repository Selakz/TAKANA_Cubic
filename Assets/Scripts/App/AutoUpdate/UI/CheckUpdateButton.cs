#nullable enable

using Cysharp.Threading.Tasks;
using T3Framework.Preset.Event;
using T3Framework.Runtime;
using T3Framework.Runtime.Event;
using T3Framework.Runtime.Log;
using UnityEngine;
using UnityEngine.UI;

namespace App.AutoUpdate.UI
{
	public class CheckUpdateButton : T3MonoBehaviour
	{
		// Serializable and Public
		[SerializeField] private AutoUpdateHandler handler = default!;
		[SerializeField] private Button button = default!;

		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new ButtonRegistrar(button, () => OnButtonClick().Forget())
		};

		private async UniTaskVoid OnButtonClick()
		{
			var result = await handler.BeginCheckUpdateProcess();
			switch (result)
			{
				case CheckUpdateResult.Latest:
					T3Logger.Log("Notice", "AutoUpdate_Newest", T3LogType.Success);
					break;
				case CheckUpdateResult.Failed:
					T3Logger.Log("Notice", "AutoUpdate_CheckFail", T3LogType.Warn);
					break;
				case CheckUpdateResult.Unsupported:
					T3Logger.Log("Notice", "AutoUpdate_Unsupported", T3LogType.Warn);
					break;
			}
		}
	}
}