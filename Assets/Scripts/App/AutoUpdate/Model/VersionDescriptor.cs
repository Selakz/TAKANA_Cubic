#nullable enable

using System;

namespace App.AutoUpdate.Model
{
	public readonly struct VersionDescriptor : IEquatable<VersionDescriptor>
	{
		public string Version { get; }

		public string ReleaseNotes { get; }

		public VersionDescriptor(string version, string releaseNotes)
		{
			Version = version;
			ReleaseNotes = releaseNotes;
		}

		public bool Equals(VersionDescriptor other)
		{
			return Version == other.Version && ReleaseNotes == other.ReleaseNotes;
		}

		public override bool Equals(object? obj)
		{
			return obj is VersionDescriptor other && Equals(other);
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(Version, ReleaseNotes);
		}
	}
}
