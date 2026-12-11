// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using static FolderHistory.Core.Tests.TestHelpers;

namespace FolderHistory.Core.Tests
{
	[TestClass]
	public sealed class GroupedTreeBuilderTests
	{
		private const string Profile = @"C:\Users\kojii";

		private static string RenderAll(IEnumerable<HistoryGroup> groups) => Render(groups.SelectMany(g => g.Nodes));

		[TestMethod]
		public void ListFoldersMeetAtTheirTopmostBranchPoint()
		{
			var groups = GroupedTreeBuilder.Build(
				[
					Sel(@"C:\Users\kojii\Downloads\事務マスタ\事務マスタ", 1),
					Sel(@"C:\Users\kojii\Downloads\南島原市地震対策マニュアル\R8改訂原稿\資料\県HP", 2),
					Sel(@"C:\Users\kojii\OneDrive\レスリング協会\R8\04_県大会出場", 3),
					Sel(@"C:\Users\kojii\OneDrive\レスリング協会\R8\04大会運営（当日）", 4),
					Sel(@"C:\Program Files\xxx", 5),
					Sel(@"D:\testprogram\gas", 6),
					Sel(@"D:\testprogram\レコードから町を類推するマクロ\VBA", 7),
					Sel(@"D:\testprogram\地震対策マニュアル\R8改訂原稿\逐条解説版", 8),
					Sel(@"D:\testprogram\地震対策マニュアル\R8改訂原稿\OLD_AI作成\削除予定_20261009\wk_test", 9)
				],
				Profile);

			Assert.AreEqual(
				"Downloads\n  事務マスタ\n  県HP\n" +
				"R8\n  04_県大会出場\n  04大会運営（当日）\n" +
				"testprogram\n  gas\n  R8改訂原稿\n    wk_test\n    逐条解説版\n  VBA",
				RenderAll(groups));

			CollectionAssert.AreEqual(new[] { Profile, @"D:\" }, groups.Select(g => g.Key).ToArray());
			Assert.AreEqual(@"C:\Users\kojii\OneDrive\レスリング協会\R8", groups[0].Nodes[1].FullPath);
		}

		[TestMethod]
		public void ALoneListFolderSitsUnderTheFolderBelowTheDrive()
		{
			var groups = GroupedTreeBuilder.Build([Sel(@"E:\井口\資料\2026", 1)], Profile);

			Assert.AreEqual("井口\n  2026", RenderAll(groups));
			Assert.AreEqual(@"E:\井口", groups.Single().Nodes.Single().FullPath);
		}

		[TestMethod]
		public void ALoneListFolderUnderTheUserFolderSitsUnderItsChild()
		{
			var groups = GroupedTreeBuilder.Build([Sel(@"C:\Users\kojii\OneDrive\レスリング協会\R8\04_県大会出場", 1)], Profile);

			Assert.AreEqual("OneDrive\n  04_県大会出場", RenderAll(groups));
		}

		[TestMethod]
		public void AListFolderDirectlyBelowTheDriveIsOneRow()
		{
			var groups = GroupedTreeBuilder.Build([Sel(@"D:\共有", 1)], Profile);

			var node = groups.Single().Nodes.Single();
			Assert.AreEqual("共有", node.Name);
			Assert.IsTrue(node.IsLeaf);
		}

		[TestMethod]
		public void GroupsFollowDriveOrderAndTopsFollowNameOrder()
		{
			var groups = GroupedTreeBuilder.Build(
				[
					Sel(@"E:\a\1", 9),
					Sel(@"\\srv\share\x\1", 8),
					Sel(@"D:\b\2", 7),
					Sel(@"D:\a\3", 1),
					Sel(@"C:\Users\kojii\Documents\4", 6)
				],
				Profile);

			CollectionAssert.AreEqual(new[] { Profile, @"D:\", @"E:\", @"\\srv\share" }, groups.Select(g => g.Key).ToArray());
			CollectionAssert.AreEqual(new[] { "a", "b" }, groups[1].Nodes.Select(n => n.Name).ToArray());
		}

		[TestMethod]
		[DataRow(@"C:\Users\kojii\Downloads\a", true)]
		[DataRow(@"C:\Users\kojii\Downloads", true)]
		[DataRow(@"C:\Users\kojii", false)]
		[DataRow(@"C:\Windows\x", false)]
		[DataRow(@"D:\x", true)]
		[DataRow(@"D:\", false)]
		[DataRow(@"\\srv\share\x", true)]
		[DataRow(@"\\srv\share", false)]
		public void IsInScope(string folder, bool expected)
			=> Assert.AreEqual(expected, GroupedTreeBuilder.IsInScope(folder, Profile));
	}
}
