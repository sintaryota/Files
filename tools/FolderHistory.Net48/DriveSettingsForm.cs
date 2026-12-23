// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using FolderHistory.Core;

namespace FolderHistory
{
	/// <summary>
	/// Edits the drive rows: a drive letter row makes a network path count as that drive, any other name shows a folder like a drive of its own.
	/// The rows are saved only in this PC's settings file.
	/// </summary>
	internal sealed class DriveSettingsForm : Form
	{
		private readonly AppSettings settings;
		private readonly DataGridView grid = new DataGridView();

		/// <param name="detectedDrives">Mapped network drives found on this PC, shown for reference.</param>
		public DriveSettingsForm(AppSettings settings, IReadOnlyList<string> detectedDrives)
		{
			this.settings = settings;

			Text = "ドライブの設定";
			MinimizeBox = false;
			MaximizeBox = false;
			ShowInTaskbar = false;
			StartPosition = FormStartPosition.CenterParent;
			Size = new Size(680, 460);
			MinimumSize = new Size(480, 320);
			Padding = new Padding(12);
			if (SystemFonts.MessageBoxFont is Font font)
				Font = font;

			var help = new Label
			{
				Dock = DockStyle.Top,
				AutoSize = true,
				Padding = new Padding(0, 0, 0, 8),
				Text = string.Join(Environment.NewLine, new[]
				{
					"1行に1つ書きます。パスは X:\\… と \\\\サーバー\\… のどちらでも書けます。",
					"・表示名がドライブ文字（X など）: そのネットワークのパスを、そのドライブとして数え、表示します。",
					"　例）X　\\\\サーバー\\業務\\課",
					"・それ以外の表示名（議会担当 など）: そのフォルダを、別のドライブのように見せます。",
					"　例）議会担当　V:\\共有\\議会担当",
					"行を消すときは、行の左端を選んで Delete キーを押します。",
				}),
			};

			grid.Dock = DockStyle.Fill;
			grid.AllowUserToAddRows = true;
			grid.AllowUserToDeleteRows = true;
			grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
			grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "表示名", FillWeight = 25 });
			grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "パス", FillWeight = 75 });

			foreach (var line in settings.DriveAliases)
			{
				var entry = DriveEntry.Parse(line);
				if (entry is null)
					grid.Rows.Add(string.Empty, line);
				else
					grid.Rows.Add(entry.Name, entry.Path);
			}

			var detected = new Label
			{
				Dock = DockStyle.Bottom,
				AutoSize = true,
				ForeColor = SystemColors.GrayText,
				Padding = new Padding(0, 8, 0, 0),
				Text = detectedDrives.Count > 0
					? "このPCで見つかった割り当て（書かなくても使います）:" + Environment.NewLine + string.Join(Environment.NewLine, detectedDrives)
					: "このPCで見つかった割り当て: なし",
			};

			var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
			var cancel = new Button { Text = "キャンセル", DialogResult = DialogResult.Cancel, AutoSize = true };
			ok.Click += OnOk;

			var buttons = new FlowLayoutPanel
			{
				Dock = DockStyle.Bottom,
				FlowDirection = FlowDirection.RightToLeft,
				AutoSize = true,
				Padding = new Padding(0, 8, 0, 0),
			};
			buttons.Controls.Add(cancel);
			buttons.Controls.Add(ok);

			Controls.Add(grid);
			Controls.Add(help);
			Controls.Add(detected);
			Controls.Add(buttons);
			AcceptButton = ok;
			CancelButton = cancel;
		}

		// Keeps the window open while a row is wrong, so nothing typed is lost.
		private void OnOk(object? sender, EventArgs e)
		{
			grid.EndEdit();

			var lines = new List<string>();
			var errors = new List<string>();
			foreach (DataGridViewRow row in grid.Rows)
			{
				if (row.IsNewRow)
					continue;

				var name = (row.Cells[0].Value as string ?? string.Empty).Trim();
				var path = (row.Cells[1].Value as string ?? string.Empty).Trim();
				if (name.Length == 0 && path.Length == 0)
					continue;

				var entry = new DriveEntry(name, path);
				if (entry.Validate() is string error)
				{
					errors.Add((row.Index + 1) + " 行目: " + error);
					continue;
				}

				lines.Add(entry.ToLine());
			}

			if (errors.Count > 0)
			{
				MessageBox.Show(this, string.Join(Environment.NewLine, errors), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
				DialogResult = DialogResult.None;
				return;
			}

			settings.DriveAliases = lines;
		}
	}
}
