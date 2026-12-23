// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;

namespace FolderHistory.Core
{
	/// <summary>
	/// A drive, the user folder standing in for its drive, or a named folder shown like a drive, and the top folders shown under it.
	/// </summary>
	public sealed class HistoryGroup
	{
		public HistoryGroup(string key, string label, string rootPath, IReadOnlyList<HistoryNode> nodes)
		{
			Key = key;
			Label = label;
			RootPath = rootPath;
			Nodes = nodes;
		}

		/// <summary>Identifies the group.</summary>
		public string Key { get; }

		/// <summary>Shown in front of each top row: "D:", "C:" for the user folder, a share name, or the name given to a folder.</summary>
		public string Label { get; }

		/// <summary>The drive root, the user folder or the named folder. A top row with this path stands for the root itself.</summary>
		public string RootPath { get; }

		public IReadOnlyList<HistoryNode> Nodes { get; }
	}

	/// <summary>
	/// A folder shown like a drive of its own, such as "議会担当" for a folder deep in a share.
	/// </summary>
	public sealed class NamedRoot
	{
		public NamedRoot(string label, string path)
		{
			Label = label;
			Path = path;
		}

		public string Label { get; }
		public string Path { get; }
	}

	/// <summary>
	/// Builds the Folder History tree. List folders (the folders that hold used files) meet at branch points; the topmost
	/// branch point under a folder directly below the drive is the top row, and nothing above it is shown.
	/// On the drive that holds the user folder only the user folder counts, and its direct children take the place of the folders below the drive.
	/// A named root takes the place of a drive for everything inside it.
	/// </summary>
	public static class GroupedTreeBuilder
	{
		/// <summary>
		/// True when the folder can be shown: inside a named root, inside the user folder on its drive, and below the drive root elsewhere.
		/// </summary>
		public static bool IsInScope(string folder, string userProfile, IReadOnlyList<NamedRoot>? namedRoots = null)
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

			if (FindNamedRoot(path, NormalizeRoots(namedRoots)) is not null)
				return true;

			var (root, segments) = HistoryPath.Split(path);
			if (HistoryPath.Comparer.Equals(root, HistoryPath.Split(profile).Root))
				return HistoryPath.IsAncestor(profile, path);

			return segments.Length > 0;
		}

		/// <returns>Named roots first in the given order, then drives in drive order (the user folder on its drive, shares last); top rows in name order.</returns>
		public static IReadOnlyList<HistoryGroup> Build(IEnumerable<SelectedFolder> folders, string userProfile, IReadOnlyList<NamedRoot>? namedRoots = null)
		{
			var profile = HistoryPath.Normalize(userProfile);
			var profileDepth = HistoryPath.Split(profile).Segments.Length;
			var roots = NormalizeRoots(namedRoots);
			var groups = new Dictionary<string, GroupBuilder>(HistoryPath.Comparer);

			foreach (var folder in folders)
			{
				if (!IsInScope(folder.Path, profile, roots))
					continue;

				var path = HistoryPath.Normalize(folder.Path);
				var (root, segments) = HistoryPath.Split(path);

				GroupBuilder group;
				int depth;
				if (FindNamedRoot(path, roots) is { } named)
				{
					group = GetGroup(groups, "named:" + named.Path, named.Label, named.Path, 0, roots.IndexOf(named));
					depth = HistoryPath.Split(named.Path).Segments.Length;

					// A list folder that is the named folder itself is shown as the root's own row.
					if (HistoryPath.Comparer.Equals(path, named.Path))
					{
						group.GetTop(named.Path, named.Label).Touch(folder.LastUsed);
						continue;
					}

					depth++;
				}
				else if (HistoryPath.IsAncestor(profile, path))
				{
					group = GetGroup(groups, profile, root.TrimEnd('\\'), profile, 1, 0);
					depth = profileDepth + 1;
				}
				else
				{
					group = GetGroup(groups, root, DriveLabel(root), root, 1, 0);
					depth = 1;
				}

				var topPath = HistoryPath.Join(root, segments.Take(depth).ToArray());
				var node = group.GetTop(topPath, segments[depth - 1]);
				foreach (var segment in segments.Skip(depth))
					node = node.GetOrAddChild(segment);

				node.Touch(folder.LastUsed);
			}

			return groups.Values
				.OrderBy(g => g.Kind)
				.ThenBy(g => g.Kind == 0 ? g.Order : 0)
				.ThenBy(g => g.RootPath.StartsWith(@"\\", StringComparison.Ordinal) ? 1 : 0)
				.ThenBy(g => HistoryPath.Split(g.RootPath).Root, HistoryPath.Comparer)
				.ThenBy(g => HistoryPath.Comparer.Equals(g.RootPath, profile) ? 0 : 1)
				.Select(g => new HistoryGroup(
					g.Key,
					g.Label,
					g.RootPath,
					g.Tops.OrderBy(t => t.Key, HistoryPath.Comparer).Select(t => BuildTop(t.Value)).ToList()))
				.ToList();
		}

		private static GroupBuilder GetGroup(Dictionary<string, GroupBuilder> groups, string key, string label, string rootPath, int kind, int order)
		{
			if (!groups.TryGetValue(key, out var group))
				groups[key] = group = new GroupBuilder(key, label, rootPath, kind, order);

			return group;
		}

		// "D:\" shows as "D:"; a share "\\server\share" shows as its share name.
		private static string DriveLabel(string root)
		{
			if (!root.StartsWith(@"\\", StringComparison.Ordinal))
				return root.TrimEnd('\\');

			var last = root.LastIndexOf('\\');
			return last >= 0 && last < root.Length - 1 ? root.Substring(last + 1) : root;
		}

		private static List<NamedRoot> NormalizeRoots(IReadOnlyList<NamedRoot>? namedRoots)
		{
			var result = new List<NamedRoot>();
			foreach (var root in namedRoots ?? new NamedRoot[0])
			{
				if (string.IsNullOrWhiteSpace(root.Label) || string.IsNullOrWhiteSpace(root.Path))
					continue;

				try
				{
					result.Add(new NamedRoot(root.Label.Trim(), HistoryPath.Normalize(root.Path)));
				}
				catch (ArgumentException)
				{
				}
			}

			return result;
		}

		// The most specific named root that holds the path.
		private static NamedRoot? FindNamedRoot(string path, List<NamedRoot> roots)
			=> roots
				.Where(r => HistoryPath.Comparer.Equals(r.Path, path) || HistoryPath.IsAncestor(r.Path, path))
				.OrderByDescending(r => r.Path.Length)
				.FirstOrDefault();

		// A lone list folder stays under the folder below the drive; list folders that meet start from their topmost meeting point.
		private static HistoryNode BuildTop(TrieNode top)
		{
			if (top.Children.Count == 0)
				return ToLeaf(top);

			if (top.LastUsed is not null || CountLeaves(top) == 1)
				return ToNode(top, top.Children.Values.SelectMany(Compress));

			var branch = top;
			while (branch.LastUsed is null && branch.Children.Count == 1)
				branch = branch.Children.Values.First();

			return branch.Children.Count == 0
				? ToLeaf(branch)
				: ToNode(branch, branch.Children.Values.SelectMany(Compress));
		}

		// Drops folders that do not branch between a node and what lies below it.
		private static IEnumerable<HistoryNode> Compress(TrieNode node)
		{
			if (node.LastUsed is not null && node.Children.Count == 0)
				return new[] { ToLeaf(node) };

			if (node.LastUsed is null && node.Children.Count == 1)
				return Compress(node.Children.Values.First());

			return new[] { ToNode(node, node.Children.Values.SelectMany(Compress)) };
		}

		private static int CountLeaves(TrieNode node)
			=> (node.LastUsed is not null ? 1 : 0) + node.Children.Values.Sum(CountLeaves);

		private static HistoryNode ToLeaf(TrieNode node)
			=> new HistoryNode(node.Name, node.Path, true, node.LastUsed!.Value, new HistoryNode[0]);

		private static HistoryNode ToNode(TrieNode node, IEnumerable<HistoryNode> children)
		{
			var sorted = children.OrderBy(c => c.Name, HistoryPath.Comparer).ToList();
			return new HistoryNode(node.Name, node.Path, false, sorted.Max(c => c.LastUsed), sorted);
		}

		// Kind 0 is a named root, ordered by Order; kind 1 is a drive, a share or the user folder.
		private sealed class GroupBuilder(string key, string label, string rootPath, int kind, int order)
		{
			public string Key { get; } = key;
			public string Label { get; } = label;
			public string RootPath { get; } = rootPath;
			public int Kind { get; } = kind;
			public int Order { get; } = order;
			public Dictionary<string, TrieNode> Tops { get; } = new(HistoryPath.Comparer);

			public TrieNode GetTop(string path, string name)
			{
				if (!Tops.TryGetValue(path, out var node))
					Tops[path] = node = new TrieNode(name, path);

				return node;
			}
		}

		private sealed class TrieNode(string name, string path)
		{
			public string Name { get; } = name;
			public string Path { get; } = path;
			public DateTimeOffset? LastUsed { get; private set; }
			public Dictionary<string, TrieNode> Children { get; } = new(HistoryPath.Comparer);

			public void Touch(DateTimeOffset time)
			{
				if (LastUsed is null || time > LastUsed)
					LastUsed = time;
			}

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
