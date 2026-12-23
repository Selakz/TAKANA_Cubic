#nullable enable

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using UnityEngine;
using Velopack;

namespace App.AutoUpdate
{
	public static class VelopackBootstrap
	{
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void Run()
		{
			VelopackApp.Build().Run();
		}
	}
}
#endif
