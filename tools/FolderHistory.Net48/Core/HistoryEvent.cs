// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;

namespace FolderHistory.Core
{
	public enum HistorySource
	{
		Files,
		RecentItems,
		WordMru
	}

	/// <summary>
	/// One recorded use of a file. <see cref="Folder"/> is the folder the use is attributed to.
	/// </summary>
	public sealed class HistoryEvent : IEquatable<HistoryEvent>
	{
		public HistoryEvent(DateTimeOffset time, string filePath, string folder, HistorySource source)
		{
			Time = time;
			FilePath = filePath;
			Folder = folder;
			Source = source;
		}

		public DateTimeOffset Time { get; }
		public string FilePath { get; }
		public string Folder { get; }
		public HistorySource Source { get; }

		public HistoryEvent WithPaths(string filePath, string folder) => new HistoryEvent(Time, filePath, folder, Source);

		public bool Equals(HistoryEvent? other)
			=> other is not null
				&& Time == other.Time
				&& FilePath == other.FilePath
				&& Folder == other.Folder
				&& Source == other.Source;

		public override bool Equals(object? obj) => Equals(obj as HistoryEvent);

		public override int GetHashCode()
		{
			unchecked
			{
				var hash = Time.GetHashCode();
				hash = (hash * 397) ^ FilePath.GetHashCode();
				hash = (hash * 397) ^ Folder.GetHashCode();
				return (hash * 397) ^ (int)Source;
			}
		}
	}

	/// <summary>
	/// A folder chosen for display.
	/// </summary>
	public sealed class SelectedFolder
	{
		public SelectedFolder(string path, DateTimeOffset lastUsed)
		{
			Path = path;
			LastUsed = lastUsed;
		}

		public string Path { get; }
		public DateTimeOffset LastUsed { get; }
	}

	/// <summary>
	/// A file use reported by an external source (Windows recent items, Office MRU).
	/// </summary>
	public struct ExternalEntry
	{
		public ExternalEntry(DateTimeOffset time, string filePath)
		{
			Time = time;
			FilePath = filePath;
		}

		public DateTimeOffset Time { get; }
		public string FilePath { get; }
	}
}
