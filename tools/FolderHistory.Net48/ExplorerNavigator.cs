// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace FolderHistory
{
	/// <summary>
	/// Talks to the Explorer window that is on top: sends a folder to it, or reads the folder it shows.
	/// Uses late-bound COM (Shell.Application), which every Windows has.
	/// </summary>
	internal static class ExplorerNavigator
	{
		/// <returns>False when no Explorer window could be used; the caller then opens a new one.</returns>
		public static bool TryNavigate(string path)
		{
			try
			{
				var chosen = FindTopmostWindow();
				if (chosen is null)
					return false;

				Call(chosen.Value.Window, "Navigate2", path);
				BringToFront(chosen.Value.Handle);
				return true;
			}
			catch (Exception ex) when (IsComFailure(ex))
			{
				return false;
			}
		}

		/// <returns>The folder shown by the topmost Explorer window, or null when there is none or it is not a file system folder.</returns>
		public static string? GetCurrentFolder()
		{
			try
			{
				var chosen = FindTopmostWindow();
				if (chosen is null)
					return null;

				var document = Get(chosen.Value.Window, "Document");
				var folder = document is null ? null : Get(document, "Folder");
				var self = folder is null ? null : Get(folder, "Self");
				var path = self is null ? null : Get(self, "Path") as string;

				return string.IsNullOrEmpty(path) || path!.StartsWith("::", StringComparison.Ordinal) ? null : path;
			}
			catch (Exception ex) when (IsComFailure(ex))
			{
				return null;
			}
		}

		private static bool IsComFailure(Exception ex)
			=> ex is COMException || ex is InvalidCastException || ex is TargetInvocationException || ex is MissingMethodException || ex is InvalidComObjectException;

		private static object? Get(object target, string name)
			=> target.GetType().InvokeMember(name, BindingFlags.GetProperty, null, target, null);

		private static object? Call(object target, string name, params object[] args)
			=> target.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, target, args);

		private static (IntPtr Handle, object Window)? FindTopmostWindow()
		{
			var type = Type.GetTypeFromProgID("Shell.Application");
			if (type is null)
				return null;

			var shell = Activator.CreateInstance(type);
			if (shell is null)
				return null;

			var windows = Call(shell, "Windows");
			if (windows is null)
				return null;

			var count = Convert.ToInt32(Get(windows, "Count"));

			var candidates = new List<(IntPtr Handle, object Window)>();
			for (var i = 0; i < count; i++)
			{
				try
				{
					var window = Call(windows, "Item", i);
					if (window is null)
						continue;

					var fullName = Get(window, "FullName") as string ?? string.Empty;
					if (!fullName.EndsWith("explorer.exe", StringComparison.OrdinalIgnoreCase))
						continue;

					candidates.Add((new IntPtr(Convert.ToInt64(Get(window, "HWND"))), window));
				}
				catch (Exception ex) when (IsComFailure(ex))
				{
				}
			}

			if (candidates.Count == 0)
				return null;

			var top = FindTopmost(new HashSet<IntPtr>(candidates.Select(c => c.Handle)));
			return top != IntPtr.Zero ? candidates.First(c => c.Handle == top) : candidates[0];
		}

		// Walks the windows from the top of the z-order and returns the first one that is an Explorer window.
		private static IntPtr FindTopmost(HashSet<IntPtr> handles)
		{
			var window = NativeMethods.GetTopWindow(IntPtr.Zero);
			while (window != IntPtr.Zero)
			{
				if (handles.Contains(window))
					return window;

				window = NativeMethods.GetWindow(window, NativeMethods.GwHwndNext);
			}

			return IntPtr.Zero;
		}

		private static void BringToFront(IntPtr handle)
		{
			if (NativeMethods.IsIconic(handle))
				NativeMethods.ShowWindow(handle, NativeMethods.SwRestore);

			NativeMethods.SetForegroundWindow(handle);
		}
	}
}
