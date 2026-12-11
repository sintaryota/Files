// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System.Windows.Forms;
using Microsoft.Win32;

namespace FolderHistory
{
	/// <summary>
	/// Starts the app when the user signs in to Windows, through the per-user Run key. No administrator rights are needed.
	/// </summary>
	internal static class AutoStart
	{
		private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
		private const string ValueName = "FolderHistory";

		public static bool IsEnabled
		{
			get
			{
				using var key = Registry.CurrentUser.OpenSubKey(RunKey);
				return key?.GetValue(ValueName) is string;
			}
		}

		public static void Set(bool enabled)
		{
			using var key = Registry.CurrentUser.CreateSubKey(RunKey);
			if (key is null)
				return;

			if (enabled)
				key.SetValue(ValueName, "\"" + Application.ExecutablePath + "\" --background");
			else
				key.DeleteValue(ValueName, throwOnMissingValue: false);
		}
	}
}
