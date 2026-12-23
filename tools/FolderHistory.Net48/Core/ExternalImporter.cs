// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;

namespace FolderHistory.Core
{
	/// <summary>
	/// Adds entries from external sources to the log, only those newer than the last import.
	/// </summary>
	public static class ExternalImporter
	{
		/// <returns>The number of events added to the log.</returns>
		public static int Import(HistoryLog log, HistorySource source, IEnumerable<ExternalEntry> entries)
		{
			var last = log.GetLastImported(source);

			var fresh = entries
				.Where(e => IsLocalPath(e.FilePath) && (last is null || e.Time > last.Value))
				.OrderBy(e => e.Time)
				.ToList();

			var added = 0;
			foreach (var entry in fresh)
			{
				var parent = HistoryPath.GetParent(entry.FilePath);
				if (parent is not null && log.Add(new HistoryEvent(entry.Time, entry.FilePath, parent, source)))
					added++;
			}

			if (fresh.Count > 0)
				log.SetLastImported(source, fresh[fresh.Count - 1].Time);

			return added;
		}

		/// <summary>
		/// True for drive-letter and UNC paths. URLs (OneDrive, SharePoint) and relative paths are not local.
		/// </summary>
		public static bool IsLocalPath(string? path)
		{
			if (path is null || string.IsNullOrWhiteSpace(path))
				return false;

			if (path.StartsWith(@"\\", StringComparison.Ordinal))
				return true;

			return path.Length >= 3
				&& ((path[0] >= 'A' && path[0] <= 'Z') || (path[0] >= 'a' && path[0] <= 'z'))
				&& path[1] == ':'
				&& (path[2] == '\\' || path[2] == '/');
		}
	}
}
