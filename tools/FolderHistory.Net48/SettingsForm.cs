// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace FolderHistory
{
	internal static class SettingLimits
	{
		public const int MaxFoldersMin = 5;
		public const int MaxFoldersMax = 200;
		public const int HistorySizeMin = 50;
		public const int HistorySizeMax = 5000;
		public const int RecentRequiredMin = 0;
		public const int RecentRequiredMax = 50;
		public const int RoutesToOpenMin = 0;
		public const int RoutesToOpenMax = 100;
		public const int BoldCountMin = 0;
		public const int BoldCountMax = 20;

		public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
	}

	/// <summary>
	/// Lets the user change the counts without rebuilding the app. The values are saved to settings.json.
	/// </summary>
	internal sealed class SettingsForm : Form
	{
		private readonly AppSettings settings;
		private readonly NumericUpDown maxFolders;
		private readonly NumericUpDown historySize;
		private readonly NumericUpDown recentRequired;
		private readonly NumericUpDown routesToOpen;
		private readonly NumericUpDown boldCount;
		private readonly TextBox driveAliases;

		/// <param name="detectedDrives">Mapped network drives found on this PC, shown for reference.</param>
		public SettingsForm(AppSettings settings, IReadOnlyList<string> detectedDrives)
		{
			this.settings = settings;

			Text = "設定";
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = false;
			MinimizeBox = false;
			ShowInTaskbar = false;
			StartPosition = FormStartPosition.CenterParent;
			AutoSize = true;
			AutoSizeMode = AutoSizeMode.GrowAndShrink;
			Padding = new Padding(12);
			if (SystemFonts.MessageBoxFont is Font font)
				Font = font;

			maxFolders = CreateInput(settings.MaxFolders, SettingLimits.MaxFoldersMin, SettingLimits.MaxFoldersMax, 5);
			historySize = CreateInput(settings.HistorySize, SettingLimits.HistorySizeMin, SettingLimits.HistorySizeMax, 100);
			recentRequired = CreateInput(settings.RecentRequired, SettingLimits.RecentRequiredMin, SettingLimits.RecentRequiredMax, 1);
			routesToOpen = CreateInput(settings.RoutesToOpen, SettingLimits.RoutesToOpenMin, SettingLimits.RoutesToOpenMax, 1);
			boldCount = CreateInput(settings.BoldCount, SettingLimits.BoldCountMin, SettingLimits.BoldCountMax, 1);

			var table = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
			table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
			table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

			AddRow(table, "表示する末端のフォルダ（件）", maxFolders);
			AddRow(table, "集計する履歴（件）", historySize);
			AddRow(table, "必ず候補にする直近のフォルダ（件）", recentRequired);
			AddRow(table, "アクティブ時に経路を開くフォルダ（件）", routesToOpen);
			AddRow(table, "太字にするフォルダ（件）", boldCount);

			AddSpanningRow(table, new Label
			{
				Text = @"ネットワークのパスをドライブとして扱う（1行に1つ。例: X=\サーバー\共有\フォルダ）",
				AutoSize = true,
				MaximumSize = new Size(420, 0),
				Margin = new Padding(3, 12, 3, 3),
			});

			driveAliases = new TextBox
			{
				Multiline = true,
				ScrollBars = ScrollBars.Vertical,
				WordWrap = false,
				Width = 420,
				Height = 90,
				Text = string.Join(Environment.NewLine, settings.DriveAliases),
			};
			AddSpanningRow(table, driveAliases);

			if (detectedDrives.Count > 0)
			{
				AddSpanningRow(table, new Label
				{
					Text = "このPCで見つかった割り当て（入力しなくても使います）:" + Environment.NewLine + string.Join(Environment.NewLine, detectedDrives),
					AutoSize = true,
					MaximumSize = new Size(420, 0),
					ForeColor = SystemColors.GrayText,
					Margin = new Padding(3, 3, 3, 3),
				});
			}

			var note = new Label
			{
				Text = "OK を押すとすぐに反映します。集計する履歴を減らすと、古い履歴から消えます。",
				AutoSize = true,
				MaximumSize = new Size(420, 0),
				Margin = new Padding(3, 12, 3, 6),
			};
			AddSpanningRow(table, note);

			var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
			var cancel = new Button { Text = "キャンセル", DialogResult = DialogResult.Cancel, AutoSize = true };
			ok.Click += (_, _) => Apply();

			var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
			buttons.Controls.Add(cancel);
			buttons.Controls.Add(ok);
			AddSpanningRow(table, buttons);

			Controls.Add(table);
			AcceptButton = ok;
			CancelButton = cancel;
		}

		private void Apply()
		{
			settings.MaxFolders = (int)maxFolders.Value;
			settings.HistorySize = (int)historySize.Value;
			settings.RecentRequired = (int)recentRequired.Value;
			settings.RoutesToOpen = (int)routesToOpen.Value;
			settings.BoldCount = (int)boldCount.Value;
			settings.DriveAliases = driveAliases.Lines.Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
		}

		private static NumericUpDown CreateInput(int value, int min, int max, int step)
		{
			return new NumericUpDown
			{
				Minimum = min,
				Maximum = max,
				Increment = step,
				Value = SettingLimits.Clamp(value, min, max),
				Width = 90,
				TextAlign = HorizontalAlignment.Right,
				Anchor = AnchorStyles.Left,
			};
		}

		private static void AddRow(TableLayoutPanel table, string text, Control input)
		{
			var row = table.RowCount;
			table.RowCount = row + 1;
			table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
			table.Controls.Add(new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 12, 6) }, 0, row);
			table.Controls.Add(input, 1, row);
		}

		private static void AddSpanningRow(TableLayoutPanel table, Control control)
		{
			var row = table.RowCount;
			table.RowCount = row + 1;
			table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
			table.Controls.Add(control, 0, row);
			table.SetColumnSpan(control, 2);
		}
	}
}
