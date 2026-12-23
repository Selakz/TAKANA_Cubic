#nullable enable

using T3Framework.Runtime.Event;

namespace App.AutoUpdate
{
	public readonly struct DownloadProgress
	{
		public int Percentage { get; }

		public DownloadProgress(int percentage)
		{
			Percentage = percentage;
		}
	}

	public class DownloadProgressDataContainer : NotifiableDataContainer<DownloadProgress>
	{
		public override DownloadProgress InitialValue => new(0);
	}
}
