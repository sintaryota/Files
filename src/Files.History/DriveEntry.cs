// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

namespace Files.History
{
	/// <summary>
	/// One row of the drive settings, saved as "name=path".
	/// A one-letter name (X) makes the network path count as that drive; any other name (議会担当) shows the folder like a drive of its own.
	/// </summary>
	public sealed record DriveEntry(string Name, string Path)
	{
		/// <summary>True when the name is a drive letter, which makes the entry a network drive mapping.</summary>
		public bool IsDrive => DriveLetter is not null;

		private string? DriveLetter
		{
			get
			{
				var letter = Name.Trim().TrimEnd('\\', '/', ':');
				if (letter.Length != 1)
					return null;

				var c = char.ToUpperInvariant(letter[0]);
				return c >= 'A' && c <= 'Z' ? c.ToString() : null;
			}
		}

		public string ToLine() => Name.Trim() + "=" + Path.Trim();

		/// <summary>Reads "name=path". The older "X: \\server\share" form is read too. Returns null for anything else.</summary>
		public static DriveEntry? Parse(string? line)
		{
			if (line is null || string.IsNullOrWhiteSpace(line))
				return null;

			var equals = line.IndexOf('=');
			if (equals > 0)
			{
				var name = line[..equals].Trim();
				var path = line[(equals + 1)..].Trim();
				return name.Length > 0 && path.Length > 0 ? new DriveEntry(name, path) : null;
			}

			return PathAliases.ParseLine(line) is { } pair ? new DriveEntry(pair.Key.TrimEnd('\\'), pair.Value) : null;
		}

		/// <returns>Why the entry cannot be used, or null when it is fine.</returns>
		public string? Validate()
		{
			if (string.IsNullOrWhiteSpace(Name))
				return "表示名がありません";

			if (Name.Contains('～') || Name.Contains('='))
				return "表示名に「～」と「=」は使えません";

			var path = Path.Trim();
			var isNetwork = path.StartsWith(@"\\", StringComparison.Ordinal);
			var isDrivePath = path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] is '\\' or '/';

			if (IsDrive)
				return isNetwork && path.Length > 2 ? null : "ドライブの行には \\\\サーバー\\共有 の形のパスを書いてください";

			return isNetwork || isDrivePath ? null : "パスは X:\\… か \\\\サーバー\\… の形で書いてください";
		}

		/// <summary>The drive mappings: the ones found on this PC first, then the ones typed, which win for the same drive.</summary>
		public static PathAliases BuildAliases(IEnumerable<KeyValuePair<string, string>> mappedDrives, IEnumerable<DriveEntry> entries)
			=> new(mappedDrives.Concat(entries
				.Where(e => e.IsDrive && e.Validate() is null)
				.Select(e => new KeyValuePair<string, string>(e.DriveLetter!, e.Path))));

		/// <summary>The named folders, with a network path written through its mapped drive so it matches the events.</summary>
		public static IReadOnlyList<NamedRoot> BuildNamedRoots(IEnumerable<DriveEntry> entries, PathAliases aliases)
			=> entries
				.Where(e => !e.IsDrive && e.Validate() is null)
				.Select(e => new NamedRoot(e.Name.Trim(), aliases.Apply(e.Path)))
				.ToList();
	}
}
