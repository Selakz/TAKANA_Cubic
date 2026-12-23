#nullable enable

using UnityEngine;

namespace App.AutoUpdate
{
	[CreateAssetMenu(fileName = "Auto Update Config", menuName = "ScriptableObjects/Auto Update Config")]
	public class AutoUpdateConfig : ScriptableObject
	{
		public string feedUrl = string.Empty;
	}
}
