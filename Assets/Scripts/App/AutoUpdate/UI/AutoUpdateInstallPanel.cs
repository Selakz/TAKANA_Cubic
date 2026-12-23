#nullable enable

using System.ComponentModel;
using T3Framework.Preset.Event;
using T3Framework.Runtime;
using T3Framework.Runtime.Event;
using UnityEngine;

namespace App.AutoUpdate.UI
{
	public class AutoUpdateInstallPanel : T3MonoBehaviour
	{
		// Serializable and Public
		[SerializeField] private VersionStatusDataContainer versionStatusDataContainer = default!;
		[SerializeField] private GameObject panelRoot = default!;

		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new DataContainerRegistrar<VersionStatus, VersionStatusDataContainer>
				(versionStatusDataContainer, OnVersionStatusChanged)
		};

		private void OnVersionStatusChanged(object sender, PropertyChangedEventArgs e)
		{
			var hasDownloaded = versionStatusDataContainer.Property.Value == VersionStatus.HasUpdateAndHasDownloaded;
			panelRoot.SetActive(hasDownloaded);
		}
	}
}
