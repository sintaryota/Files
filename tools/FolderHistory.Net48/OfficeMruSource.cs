// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FolderHistory.Core;
using Microsoft.Win32;

namespace FolderHistory
{
	/// <summary>
	/// Imports file use from an Office application's "File MRU" registry lists. Pass another app name and source to support Excel and others.
	/// </summary>
	internal sealed class OfficeMruSource : IDisposable
	{
		private readonly HistoryLog log;
		private readonly string appName;
		private readonly HistorySource source;
		private readonly System.Threading.Timer timer;
		private readonly TimeSpan interval;
		private int busy;

		public OfficeMruSource(HistoryLog log, string appName, HistorySource source, int pollSeconds = HistoryDefaults.WordPollSeconds)
		{
			this.log = log;
			this.appName = appName;
			this.source = source;
			interval = TimeSpan.FromSeconds(pollSeconds);
			timer = new System.Threading.Timer(_ => ImportOnce(), null, Timeout.Infinite, Timeout.Infinite);
		}

		public void Start() => timer.Change(TimeSpan.Zero, interval);

		public void ImportNow() => Task.Run(ImportOnce);

		public void Dispose() => timer.Dispose();

		private void ImportOnce()
		{
			// Skips a tick while the previous import is still running.
			if (Interlocked.Exchange(ref busy, 1) == 1)
				return;

			try
			{
				ExternalImporter.Import(log, source, ReadEntries().ToList());
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
			{
			}
			finally
			{
				Interlocked.Exchange(ref busy, 0);
			}
		}

		private IEnumerable<ExternalEntry> ReadEntries()
		{
			var root = @"Software\Microsoft\Office\16.0\" + appName;

			using (var userMru = Registry.CurrentUser.OpenSubKey(root + @"\User MRU"))
			{
				if (userMru is not null)
				{
					foreach (var id in userMru.GetSubKeyNames())
					{
						using var key = userMru.OpenSubKey(id + @"\File MRU");
						foreach (var entry in ReadValues(key))
							yield return entry;
					}
				}
			}

			using var legacy = Registry.CurrentUser.OpenSubKey(root + @"\File MRU");
			foreach (var entry in ReadValues(legacy))
				yield return entry;
		}

		private static IEnumerable<ExternalEntry> ReadValues(RegistryKey? key)
		{
			if (key is null)
				yield break;

			foreach (var name in key.GetValueNames())
			{
				if (key.GetValue(name) is string value && OfficeMruParser.Parse(value) is ExternalEntry entry)
					yield return entry;
			}
		}
	}
}
