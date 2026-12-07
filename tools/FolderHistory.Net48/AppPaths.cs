// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.IO;

namespace FolderHistory
{
	/// <summary>
	/// The same folder as the .NET 10 build, so both see one history.
	/// </summary>
	internal static class AppPaths
	{
		public static string DataDirectory { get; } = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"FolderHistory");

		public static string HistoryFile => Path.Combine(DataDirectory, "folder_history.json");

		public static string SettingsFile => Path.Combine(DataDirectory, "settings.json");

		public static string ReportFile => Path.Combine(DataDirectory, "report.txt");
	}
}
