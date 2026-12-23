// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

namespace FolderHistory.Core.Tests
{
	[TestClass]
	public sealed class DriveEntryTests
	{
		[TestMethod]
		[DataRow(@"X=\\srv\業務\課", "X", @"\\srv\業務\課", true)]
		[DataRow(@"x:=\\srv\a", "x:", @"\\srv\a", true)]
		[DataRow(@"議会担当=V:\共有\議会担当", "議会担当", @"V:\共有\議会担当", false)]
		[DataRow(@" 議会担当 = \\srv\共有\議会担当 ", "議会担当", @"\\srv\共有\議会担当", false)]
		public void ParsesNameAndPath(string line, string name, string path, bool isDrive)
		{
			var entry = DriveEntry.Parse(line);

			Assert.IsNotNull(entry);
			Assert.AreEqual(name, entry.Name);
			Assert.AreEqual(path, entry.Path);
			Assert.AreEqual(isDrive, entry.IsDrive);
		}

		[TestMethod]
		public void ReadsTheOlderSpaceSeparatedForm()
		{
			var entry = DriveEntry.Parse(@"Y: \\srv\個人\00");

			Assert.IsNotNull(entry);
			Assert.IsTrue(entry.IsDrive);
			Assert.AreEqual(@"\\srv\個人\00", entry.Path);
		}

		[TestMethod]
		[DataRow("")]
		[DataRow("=")]
		[DataRow("議会担当=")]
		public void RejectsIncompleteLines(string line)
			=> Assert.IsNull(DriveEntry.Parse(line));

		[TestMethod]
		[DataRow("X", @"\\srv\a", true)]
		[DataRow("X", @"V:\a", false)]
		[DataRow("議会担当", @"V:\a", true)]
		[DataRow("議会担当", @"\\srv\a", true)]
		[DataRow("議会担当", "a\\b", false)]
		[DataRow("議会～担当", @"V:\a", false)]
		public void Validates(string name, string path, bool valid)
			=> Assert.AreEqual(valid, DriveEntry.Parse(name + "=" + path)?.Validate() is null);

		[TestMethod]
		public void NamedRootsWrittenAsNetworkPathsUseTheMappedDrive()
		{
			DriveEntry[] entries =
			[
				DriveEntry.Parse(@"V=\\srv\共有")!,
				DriveEntry.Parse(@"議会担当=\\srv\共有\議会担当")!,
			];

			var aliases = DriveEntry.BuildAliases([], entries);
			var named = DriveEntry.BuildNamedRoots(entries, aliases);

			Assert.AreEqual(@"V:\議会担当", named.Single().Path);
			Assert.AreEqual("議会担当", named.Single().Label);
		}

		[TestMethod]
		public void TypedDrivesWinOverMappedDrives()
		{
			var aliases = DriveEntry.BuildAliases(
				[new KeyValuePair<string, string>("X", @"\\srv\old")],
				[DriveEntry.Parse(@"X=\\srv\new")!]);

			Assert.AreEqual(@"X:\a", aliases.Apply(@"\\srv\new\a"));
		}
	}
}
