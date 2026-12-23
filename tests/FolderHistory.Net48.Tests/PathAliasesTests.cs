// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using static FolderHistory.Core.Tests.TestHelpers;

namespace FolderHistory.Core.Tests
{
	[TestClass]
	public sealed class PathAliasesTests
	{
		private static PathAliases Aliases(params string[] lines)
			=> new(lines.Select(line => PathAliases.ParseLine(line)!.Value));

		[TestMethod]
		public void NetworkPathsBecomeTheirDrive()
		{
			var aliases = Aliases(@"X=\\srv\業務\部\課", @"V: \\srv\共有");

			Assert.AreEqual(@"X:\", aliases.Apply(@"\\srv\業務\部\課"));
			Assert.AreEqual(@"X:\資料\2026", aliases.Apply(@"\\SRV\業務\部\課\資料\2026\"));
			Assert.AreEqual(@"V:\a", aliases.Apply(@"\\srv\共有\a"));
			Assert.AreEqual(@"\\srv\業務\部\別", aliases.Apply(@"\\srv\業務\部\別"));
			Assert.AreEqual(@"D:\x", aliases.Apply(@"D:\x"));
		}

		[TestMethod]
		public void TheMostSpecificMappingWins()
		{
			var aliases = Aliases(@"V=\\srv\share", @"X=\\srv\share\sub");

			Assert.AreEqual(@"X:\f", aliases.Apply(@"\\srv\share\sub\f"));
			Assert.AreEqual(@"V:\other", aliases.Apply(@"\\srv\share\other"));
		}

		[TestMethod]
		public void ALaterEntryForTheSameDriveWins()
		{
			var aliases = Aliases(@"X=\\srv\old", @"X=\\srv\new");

			Assert.AreEqual(1, aliases.Count);
			Assert.AreEqual(@"X:\a", aliases.Apply(@"\\srv\new\a"));
			Assert.AreEqual(@"\\srv\old\a", aliases.Apply(@"\\srv\old\a"));
		}

		[TestMethod]
		public void UsesThroughTheNetworkPathAndTheDriveCountAsOneFolder()
		{
			var aliases = Aliases(@"X=\\srv\業務\部\課");
			var events = new[] { Ev(@"\\srv\業務\部\課\資料", 1), Ev(@"X:\資料", 2) }.Select(e => aliases.Apply(e)).ToList();

			var selected = FolderSelector.Select(events, _ => true);

			Assert.AreEqual(@"X:\資料", selected.Single().Path);
		}

		[TestMethod]
		[DataRow(@"X=\\srv\a", @"X:\", @"\\srv\a")]
		[DataRow(@"x:=\\srv\a", @"X:\", @"\\srv\a")]
		[DataRow(@"Y: \\srv\個人\00", @"Y:\", @"\\srv\個人\00")]
		public void ParseLineAcceptsCommonForms(string line, string drive, string path)
		{
			var pair = PathAliases.ParseLine(line);

			Assert.IsNotNull(pair);
			Assert.AreEqual(drive, pair.Value.Key);
			Assert.AreEqual(path, pair.Value.Value);
		}

		[TestMethod]
		[DataRow("")]
		[DataRow(@"X=D:\x")]
		[DataRow(@"業=\\srv\a")]
		[DataRow(@"\\srv\a")]
		public void ParseLineRejectsOtherText(string line)
			=> Assert.IsNull(PathAliases.ParseLine(line));
	}
}
