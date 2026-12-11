// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

namespace FolderHistory.Core
{
	/// <summary>
	/// Tunable values for the folder history.
	/// </summary>
	public static class HistoryDefaults
	{
		/// <summary>Number of usage events kept and aggregated.</summary>
		public const int HistorySize = 500;

		/// <summary>Number of most recently used folders that are always candidates.</summary>
		public const int RecentRequired = 8;

		/// <summary>Maximum number of leaf folders displayed.</summary>
		public const int MaxDisplay = 20;

		/// <summary>Window in seconds in which the same file from different sources counts once.</summary>
		public const int DedupeSeconds = 30;

		/// <summary>Interval in seconds to poll the Word recent file list.</summary>
		public const int WordPollSeconds = 60;
	}
}
