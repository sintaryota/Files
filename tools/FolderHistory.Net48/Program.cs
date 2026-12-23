// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace FolderHistory
{
	internal static class Program
	{
		// Shared with the .NET 10 build: only one of the two runs at a time.
		private const string MutexName = @"Local\FolderHistory.SingleInstance";
		private const string ActivateEventName = @"Local\FolderHistory.Activate";

		[STAThread]
		private static void Main(string[] args)
		{
			using var mutex = new Mutex(true, MutexName, out var isFirstInstance);
			if (!isFirstInstance)
			{
				// Started again (for example from a shortcut): bring the running window to the front.
				try
				{
					using var running = EventWaitHandle.OpenExisting(ActivateEventName);
					running.Set();
				}
				catch (Exception ex) when (ex is WaitHandleCannotBeOpenedException || ex is UnauthorizedAccessException)
				{
				}

				return;
			}

			using var activate = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);

			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);

			var background = args.Contains("--background", StringComparer.OrdinalIgnoreCase);
			Application.Run(new MainForm(activate, background));
		}
	}
}
