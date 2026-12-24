#nullable enable

using System.ComponentModel;
using T3Framework.Preset.Event;
using T3Framework.Runtime;
using T3Framework.Runtime.Event;
using UnityEngine;

namespace App.AutoUpdate.UI
{
	public class UpdateAvailableIndicator : T3MonoBehaviour
	{
		// Serializable and Public
		[SerializeField] private VersionStatusDataContainer versionStatusDataContainer = default!;
		[SerializeField] private GameObject indicatorRoot = default!;

		protected override IEventRegistrar[] EnableRegistrars => new IEventRegistrar[]
		{
			new DataContainerRegistrar<VersionStatus, VersionStatusDataContainer>
				(versionStatusDataContainer, OnVersionStatusChanged)
		};

		// Event Handlers
		private void OnVersionStatusChanged(object sender, PropertyChangedEventArgs e)
		{
			var hasUpdate = versionStatusDataContainer.Property.Value is not (VersionStatus.NotChecked or VersionStatus.Latest);
			indicatorRoot.SetActive(hasUpdate);
		}
	}
}
