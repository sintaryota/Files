// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;

namespace FolderHistory.Core
{
	/// <summary>
	/// A node of the compressed history tree.
	/// </summary>
	public sealed class HistoryNode
	{
		public HistoryNode(string name, string fullPath, bool isLeaf, DateTimeOffset lastUsed, IReadOnlyList<HistoryNode> children)
		{
			Name = name;
			FullPath = fullPath;
			IsLeaf = isLeaf;
			LastUsed = lastUsed;
			Children = children;
		}

		/// <summary>Folder name shown in the tree.</summary>
		public string Name { get; }

		/// <summary>Full path, used to open the folder and for the tooltip.</summary>
		public string FullPath { get; }

		/// <summary>True for a selected (leaf) folder.</summary>
		public bool IsLeaf { get; }

		/// <summary>Latest use among the leaf folders under this node.</summary>
		public DateTimeOffset LastUsed { get; }

		public IReadOnlyList<HistoryNode> Children { get; }
	}

	/// <summary>
	/// Builds the compressed tree: only branch points and leaf folders are kept. The folders directly under the drive (or a base folder such as the user profile) are the parents.
	/// </summary>
	public static class HistoryTreeBuilder
	{
		/// <param name="folders">The folders to show.</param>
		/// <param name="baseFolders">
		/// Folders whose direct children become the top level, such as the user profile.
		/// A folder outside all of them is placed under its drive (or share) root instead.
		/// </param>
		public static IReadOnlyList<HistoryNode> Build(IEnumerable<SelectedFolder> folders, IEnumerable<string>? baseFolders = null)
		{
			var bases = (baseFolders ?? Enumerable.Empty<string>()).Select(HistoryPath.Normalize).ToList();
			var result = new List<HistoryNode>();

			foreach (var group in folders.GroupBy(f => FindBase(f.Path, bases), HistoryPath.Comparer))
			{
				var baseSegments = HistoryPath.Split(group.Key).Segments;
				var root = new TrieNode(baseSegments.Length > 0 ? baseSegments[baseSegments.Length - 1] : group.Key, group.Key);

				foreach (var folder in group)
				{
					var segments = HistoryPath.Split(folder.Path).Segments;
					var node = root;
					foreach (var segment in segments.Skip(baseSegments.Length))
						node = node.GetOrAddChild(segment);

					node.LastUsed = node.LastUsed.HasValue && node.LastUsed.Value > folder.LastUsed ? node.LastUsed : folder.LastUsed;
				}

				result.AddRange(BuildGroup(root));
			}

			return result
				.OrderByDescending(n => n.LastUsed)
				.ThenBy(n => n.Name, HistoryPath.Comparer)
				.ToList();
		}

		// The nearest base folder above (or equal to) the path, else the drive root.
		private static string FindBase(string path, List<string> bases)
		{
			var best = bases
				.Where(b => HistoryPath.Comparer.Equals(b, path) || HistoryPath.IsAncestor(b, path))
				.OrderByDescending(b => b.Length)
				.FirstOrDefault();

			return best ?? HistoryPath.Split(path).Root;
		}

		// The folders directly under the base are the parents. They are always shown; below them only branch points and leaves remain.
		private static IEnumerable<HistoryNode> BuildGroup(TrieNode root)
		{
			var parents = new List<HistoryNode>();
			if (root.LastUsed.HasValue)
				parents.Add(ToLeaf(root));

			parents.AddRange(root.Children.Values.SelectMany(ToParent));
			return parents;
		}

		private static IEnumerable<HistoryNode> ToParent(TrieNode parent)
		{
			if (parent.LastUsed.HasValue)
				return new[] { ToLeaf(parent) };

			return new[] { ToNode(parent, parent.Children.Values.SelectMany(Compress)) };
		}

		// Drops non-branching folders between a node and what lies below it.
		private static IEnumerable<HistoryNode> Compress(TrieNode node)
		{
			if (node.LastUsed.HasValue)
				return new[] { ToLeaf(node) };

			if (node.Children.Count == 1)
				return Compress(node.Children.Values.First());

			return new[] { ToNode(node, node.Children.Values.SelectMany(Compress)) };
		}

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
