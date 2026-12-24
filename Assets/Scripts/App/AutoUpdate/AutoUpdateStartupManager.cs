#nullable enable

using Cysharp.Threading.Tasks;
using T3Framework.Runtime;
using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using T3Framework.Static;
#endif

namespace App.AutoUpdate
{
	public class AutoUpdateStartupManager : T3MonoBehaviour
	{
		// Serializable and Public
		[SerializeField] private AutoUpdateHandler handler = default!;

		public static AutoUpdateStartupManager Instance { get; private set; } = default!;

		// Defined Functions
		private async UniTaskVoid StartCheck()
		{
			await handler.BeginCheckUpdateProcess();
		}

		// System Functions
		void Start()
		{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
			if (!ISingleton<AutoUpdateSetting>.Instance.CheckUpdateOnStartup) return;

			StartCheck().Forget();
#endif
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			Instance = this;
		}
	}
}