// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace FolderHistory
{
	/// <summary>
	/// The network drives the user mapped with "reconnect at sign-in", read from HKCU\Network. No administrator rights are needed.
	/// </summary>
	internal static class MappedDrives
	{
		/// <returns>Drive letter and network path pairs, such as ("X", "\\server\share\folder").</returns>
		public static List<KeyValuePair<string, string>> Read()
		{
			var result = new List<KeyValuePair<string, string>>();
			try
			{
				using var network = Registry.CurrentUser.OpenSubKey("Network");
				if (network is null)
					return result;

				foreach (var name in network.GetSubKeyNames())
				{
					if (name.Length != 1)
						continue;

					using var key = network.OpenSubKey(name);
					if (key?.GetValue("RemotePath") is string remote && remote.StartsWith(@"\\", StringComparison.Ordinal))
						result.Add(new KeyValuePair<string, string>(name.ToUpperInvariant(), remote));
				}
			}
			catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException)
			{
			}

			return result;
		}
	}
}
