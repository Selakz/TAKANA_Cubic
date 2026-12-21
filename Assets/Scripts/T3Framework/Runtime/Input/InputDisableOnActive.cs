#nullable enable

using System;
using T3Framework.Static;
using UnityEngine;

namespace T3Framework.Runtime.Input
{
	public class InputDisableOnActive : MonoBehaviour
	{
		private IDisposable? inputDisableHandle;

		private void OnEnable()
		{
			inputDisableHandle ??= ISingleton<InputManager>.Instance.DisableInput();
		}

		private void OnDisable()
		{
			inputDisableHandle?.Dispose();
			inputDisableHandle = null;
		}
	}
}
