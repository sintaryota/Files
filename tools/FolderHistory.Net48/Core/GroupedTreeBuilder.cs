// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;

namespace FolderHistory.Core
{
	/// <summary>
	/// A drive, or the user folder standing in for its drive, and the top folders shown under it.
	/// </summary>
	public sealed class HistoryGroup
	{
		public HistoryGroup(string key, IReadOnlyList<HistoryNode> nodes)
		{
			Key = key;
			Nodes = nodes;
		}

		/// <summary>The drive root (<c>D:\</c>, <c>\\server\share</c>) or the user folder.</summary>
		public string Key { get; }

		public IReadOnlyList<HistoryNode> Nodes { get; }
	}

	/// <summary>
	/// Builds the Folder History tree. List folders (the folders that hold used files) meet at branch points; the topmost
	/// branch point under a folder directly below the drive is the top row, and nothing above it is shown.
	/// On the drive that holds the user folder only the user folder counts, and its direct children take the place of the folders below the drive.
	/// </summary>
	public static class GroupedTreeBuilder
	{
		/// <summary>
		/// True when the folder can be shown: inside the user folder on its drive, and below the drive root elsewhere.
		/// </summary>
		public static bool IsInScope(string folder, string userProfile)
		{
			string path;
			string profile;
			try
			{
				path = HistoryPath.Normalize(folder);
				profile = HistoryPath.Normalize(userProfile);
			}
			catch (ArgumentException)
			{
				return false;
			}

			var parts = HistoryPath.Split(path);
			if (HistoryPath.Comparer.Equals(parts.Root, HistoryPath.Split(profile).Root))
				return HistoryPath.IsAncestor(profile, path);

			return parts.Segments.Length > 0;
		}

		/// <returns>Groups in drive order (the user folder's drive first among equal letters, shares last); top rows in name order.</returns>
		public static IReadOnlyList<HistoryGroup> Build(IEnumerable<SelectedFolder> folders, string userProfile)
		{
			var profile = HistoryPath.Normalize(userProfile);
			var profileDepth = HistoryPath.Split(profile).Segments.Length;
			var groups = new Dictionary<string, Dictionary<string, TrieNode>>(HistoryPath.Comparer);

			foreach (var folder in folders)
			{
				if (!IsInScope(folder.Path, profile))
					continue;

				var path = HistoryPath.Normalize(folder.Path);
				var parts = HistoryPath.Split(path);
				var underProfile = HistoryPath.IsAncestor(profile, path);
				var key = underProfile ? profile : parts.Root;
				var depth = underProfile ? profileDepth + 1 : 1;
				var topPath = HistoryPath.Join(parts.Root, parts.Segments.Take(depth).ToList());

				if (!groups.TryGetValue(key, out var tops))
				{
					tops = new Dictionary<string, TrieNode>(HistoryPath.Comparer);
					groups[key] = tops;
				}

				if (!tops.TryGetValue(topPath, out var node))
				{
					node = new TrieNode(parts.Segments[depth - 1], topPath);
					tops[topPath] = node;
				}

				foreach (var segment in parts.Segments.Skip(depth))
					node = node.GetOrAddChild(segment);

				node.LastUsed = node.LastUsed.HasValue && node.LastUsed.Value > folder.LastUsed ? node.LastUsed : folder.LastUsed;
			}

			return groups
				.OrderBy(g => g.Key.StartsWith(@"\\", StringComparison.Ordinal) ? 1 : 0)
				.ThenBy(g => HistoryPath.Split(g.Key).Root, HistoryPath.Comparer)
				.ThenBy(g => HistoryPath.Comparer.Equals(g.Key, profile) ? 0 : 1)
				.Select(g => new HistoryGroup(
					g.Key,
					g.Value.OrderBy(t => t.Key, HistoryPath.Comparer).Select(t => BuildTop(t.Value)).ToList()))
				.ToList();
		}

		// A lone list folder stays under the folder below the drive; list folders that meet start from their topmost meeting point.
		private static HistoryNode BuildTop(TrieNode top)
		{
			if (top.Children.Count == 0)
				return ToLeaf(top);

			if (top.LastUsed.HasValue || CountLeaves(top) == 1)
				return ToNode(top, top.Children.Values.SelectMany(Compress));

			var branch = top;
			while (!branch.LastUsed.HasValue && branch.Children.Count == 1)
				branch = branch.Children.Values.First();

			return branch.Children.Count == 0
				? ToLeaf(branch)
				: ToNode(branch, branch.Children.Values.SelectMany(Compress));
		}

		// Drops folders that do not branch between a node and what lies below it.
		private static IEnumerable<HistoryNode> Compress(TrieNode node)
		{
			if (node.LastUsed.HasValue && node.Children.Count == 0)
				return new[] { ToLeaf(node) };

			if (!node.LastUsed.HasValue && node.Children.Count == 1)
				return Compress(node.Children.Values.First());

			return new[] { ToNode(node, node.Children.Values.SelectMany(Compress)) };
		}

		private static int CountLeaves(TrieNode node)
			=> (node.LastUsed.HasValue ? 1 : 0) + node.Children.Values.Sum(CountLeaves);

		private static HistoryNode ToLeaf(TrieNode node)
			=> new HistoryNode(node.Name, node.Path, true, node.LastUsed!.Value, new HistoryNode[0]);

		private static HistoryNode ToNode(TrieNode node, IEnumerable<HistoryNode> children)
		{
			var sorted = children.OrderBy(c => c.Name, HistoryPath.Comparer).ToList();
			return new HistoryNode(node.Name, node.Path, false, sorted.Max(c => c.LastUsed), sorted);
		}

		private sealed class TrieNode
		{
			public TrieNode(string name, string path)
			{
				Name = name;
				Path = path;
			}

			public string Name { get; }
			public string Path { get; }
			public DateTimeOffset? LastUsed { get; set; }
			public Dictionary<string, TrieNode> Children { get; } = new Dictionary<string, TrieNode>(HistoryPath.Comparer);

			public TrieNode GetOrAddChild(string segment)
			{
				if (!Children.TryGetValue(segment, out var child))
				{
					var childPath = Path.Length > 0 && Path[Path.Length - 1] == '\\' ? Path + segment : Path + "\\" + segment;
					child = new TrieNode(segment, childPath);
					Children[segment] = child;
				}

				return child;
			}
		}
	}
}
