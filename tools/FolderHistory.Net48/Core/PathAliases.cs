// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;

namespace FolderHistory.Core
{
	/// <summary>
	/// Treats network paths as the drives they are mapped to, so a folder opened through \\server\share\... and through X:\... counts and shows as one.
	/// </summary>
	public sealed class PathAliases
	{
		public static readonly PathAliases None = new PathAliases(new KeyValuePair<string, string>[0]);

		// (network path, drive root), longest network path first so the most specific mapping wins.
		private readonly List<KeyValuePair<string, string>> map;

		/// <param name="driveToNetworkPath">A drive letter (X, X: or X:\) and the network path it stands for. A later entry for the same drive wins.</param>
		public PathAliases(IEnumerable<KeyValuePair<string, string>> driveToNetworkPath)
		{
			var byDrive = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (var pair in driveToNetworkPath)
			{
				var drive = NormalizeDrive(pair.Key);
				if (drive is null || pair.Value is null || !pair.Value.Trim().StartsWith(@"\\", StringComparison.Ordinal))
					continue;

				try
				{
					byDrive[drive] = HistoryPath.Normalize(pair.Value);
				}
				catch (ArgumentException)
				{
				}
			}

			map = byDrive
				.Select(p => new KeyValuePair<string, string>(p.Value, p.Key))
				.OrderByDescending(p => p.Key.Length)
				.ToList();
		}

		public int Count => map.Count;

		/// <summary>The mappings as "X: = \\server\share\folder", in drive order.</summary>
		public IEnumerable<string> Entries
			=> map.OrderBy(p => p.Value, StringComparer.OrdinalIgnoreCase).Select(p => p.Value.Substring(0, 2) + " = " + p.Key);

		/// <summary>Returns the path with a mapped network part replaced by its drive, normalized.</summary>
		public string Apply(string path)
		{
			string normalized;
			try
			{
				normalized = HistoryPath.Normalize(path);
			}
			catch (ArgumentException)
			{
				return path;
			}

			foreach (var pair in map)
			{
				if (HistoryPath.Comparer.Equals(normalized, pair.Key))
					return pair.Value;

				if (HistoryPath.IsAncestor(pair.Key, normalized))
					return pair.Value + normalized.Substring(pair.Key.Length + 1);
			}

			return normalized;
		}

		public HistoryEvent Apply(HistoryEvent e)
			=> map.Count == 0 ? e : e.WithPaths(Apply(e.FilePath), Apply(e.Folder));

		/// <summary>Reads a line such as "X=\\server\share\folder" or "X: \\server\share". Returns null for anything else.</summary>
		public static KeyValuePair<string, string>? ParseLine(string? line)
		{
			if (line is null)
				return null;

			var start = line.IndexOf(@"\\", StringComparison.Ordinal);
			if (start < 1)
				return null;

			var drive = NormalizeDrive(line.Substring(0, start).Trim().TrimEnd('=', ' ', '\t'));
			return drive is null
				? (KeyValuePair<string, string>?)null
				: new KeyValuePair<string, string>(drive, line.Substring(start).Trim());
		}

		// "X", "x:" and "X:\" all become "X:\". Only the letters A to Z name a drive.
		private static string? NormalizeDrive(string? value)
		{
			if (value is null)
				return null;

			var letter = value.Trim().TrimEnd('\\', '/', ':', '=', ' ');
			if (letter.Length != 1)
				return null;

			var c = char.ToUpperInvariant(letter[0]);
			return c >= 'A' && c <= 'Z' ? c + @":\" : null;
		}
	}
}
