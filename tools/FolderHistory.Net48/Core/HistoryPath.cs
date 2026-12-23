// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;

namespace FolderHistory.Core
{
	/// <summary>
	/// Windows path rules implemented on strings so they behave the same on any host.
	/// </summary>
	public static class HistoryPath
	{
		private static readonly char[] Separators = { '\\' };

		public static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

		/// <summary>
		/// Returns the full path without a trailing separator (drive and share roots keep theirs), with "." and ".." resolved.
		/// </summary>
		public static string Normalize(string path)
		{
			var parts = Split(path);
			return Join(parts.Root, parts.Segments);
		}

		/// <summary>
		/// Splits a path into its root (<c>C:\</c>, <c>\\server\share</c>, or empty) and its resolved segments.
		/// </summary>
		public static (string Root, string[] Segments) Split(string path)
		{
			if (string.IsNullOrWhiteSpace(path))
				throw new ArgumentException("The path is empty.", nameof(path));

			var s = path.Trim().Replace('/', '\\');
			string root;
			string rest;

			if (s.StartsWith(@"\\", StringComparison.Ordinal))
			{
				var parts = s.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
				var take = Math.Min(2, parts.Length);
				root = @"\\" + string.Join("\\", parts.Take(take));
				rest = string.Join("\\", parts.Skip(take));
			}
			else if (s.Length >= 2 && s[1] == ':')
			{
				root = s.Substring(0, 2) + "\\";
				rest = s.Substring(2);
			}
			else
			{
				root = string.Empty;
				rest = s;
			}

			var stack = new List<string>();
			foreach (var part in rest.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
			{
				if (part == ".")
					continue;

				if (part == "..")
				{
					if (stack.Count > 0)
						stack.RemoveAt(stack.Count - 1);
					continue;
				}

				stack.Add(part);
			}

			return (root, stack.ToArray());
		}

		public static string Join(string root, IList<string> segments)
		{
			if (segments.Count == 0)
				return root;

			var body = string.Join("\\", segments);
			if (root.Length == 0)
				return body;

			return EndsWithSeparator(root) ? root + body : root + "\\" + body;
		}

		/// <summary>
		/// Returns the folder that contains <paramref name="path"/>, or null for a root.
		/// </summary>
		public static string? GetParent(string path)
		{
			var parts = Split(path);
			if (parts.Segments.Length == 0)
				return null;

			return Join(parts.Root, parts.Segments.Take(parts.Segments.Length - 1).ToList());
		}

		/// <summary>
		/// True when <paramref name="descendant"/> lies strictly inside <paramref name="ancestor"/>. Both must be normalized.
		/// </summary>
		public static bool IsAncestor(string ancestor, string descendant)
		{
			if (descendant.Length <= ancestor.Length ||
				!descendant.StartsWith(ancestor, StringComparison.OrdinalIgnoreCase))
				return false;

			return EndsWithSeparator(ancestor) || descendant[ancestor.Length] == '\\';
		}

		private static bool EndsWithSeparator(string value)
			=> value.Length > 0 && value[value.Length - 1] == '\\';
	}
}
