// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace FolderHistory.Core
{
	/// <summary>
	/// Plain-text report explaining what the history holds and why each folder was or was not shown.
	/// </summary>
	public static class HistoryDiagnostics
	{
		public static string Format(HistoryLog log, SelectionReport report, IReadOnlyList<HistoryNode> tree, DateTimeOffset now, int historySize = HistoryDefaults.HistorySize, int maxDisplay = HistoryDefaults.MaxDisplay)
		{
			var events = log.Snapshot().OrderByDescending(e => e.Time).ToList();
			var sb = new StringBuilder();

			sb.AppendLine("=== 履歴の診断 ===");
			sb.AppendLine("作成: " + Local(now));
			sb.AppendLine($"保持イベント: {events.Count} 件（集計対象は新しい順に最大 {historySize} 件）");
			foreach (HistorySource source in Enum.GetValues(typeof(HistorySource)))
			{
				var last = log.GetLastImported(source);
				sb.AppendLine($"  {source}: {events.Count(e => e.Source == source)} 件 / 最終取り込み: {(last is null ? "なし" : Local(last.Value))}");
			}

			sb.AppendLine();
			sb.AppendLine($"=== 候補フォルダ（判定した順） 表示上限 {maxDisplay} 件 ===");
			var n = 0;
			foreach (var c in report.Candidates)
			{
				n++;
				var origin = c.Origin == CandidateOrigin.Recent ? "直近" : "頻度";
				sb.AppendLine($"[{n}] {c.Path}");
				sb.AppendLine($"     枠: {origin} / 使用 {c.Count} 回 / 最終 {Local(c.LastUsed)}");
				sb.AppendLine($"     結果: {Describe(c, maxDisplay)}");
			}

			sb.AppendLine();
			sb.AppendLine("=== 表示ツリー（ドライブ、またはユーザーフォルダの直下のフォルダが親） ===");
			if (tree.Count == 0)
				sb.AppendLine("(なし)");
			else
				WriteTree(sb, tree, 0);

			sb.AppendLine();
			sb.AppendLine("=== 直近のイベント（新しい順 40件） ===");
			foreach (var e in events.Take(40))
				sb.AppendLine($"{Local(e.Time)}  {e.Source,-11}  {e.FilePath}");

			return sb.ToString();
		}

		private static string Describe(CandidateReport c, int maxDisplay)
		{
			switch (c.Outcome)
			{
				case CandidateOutcome.Selected: return "表示対象にした";
				case CandidateOutcome.SelectedReplacingAncestors: return $"表示対象にした（上位フォルダ {c.Detail} は、これに置き換えて非表示）";
				case CandidateOutcome.ReplacedByDescendant: return $"一度は選んだが、配下の {c.Detail} が選ばれたため非表示";
				case CandidateOutcome.SkippedHasSelectedDescendant: return $"除外: 配下の {c.Detail} がすでに表示対象";
				case CandidateOutcome.SkippedMissing: return "除外: フォルダが存在しない";
				case CandidateOutcome.NotEvaluated: return $"未判定: 表示上限 {maxDisplay} 件に達したため";
				default: return c.Outcome.ToString();
			}
		}

		private static void WriteTree(StringBuilder sb, IEnumerable<HistoryNode> nodes, int depth)
		{
			foreach (var node in nodes)
			{
				var kind = node.IsLeaf ? "孫" : "分岐";
				sb.AppendLine($"{new string(' ', depth * 2)}{node.Name}  [{kind}] {node.FullPath}  最終 {Local(node.LastUsed)}");
				WriteTree(sb, node.Children, depth + 1);
			}
		}

		private static string Local(DateTimeOffset t) => t.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
	}
}
