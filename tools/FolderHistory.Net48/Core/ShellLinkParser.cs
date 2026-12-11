// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Text;

namespace FolderHistory.Core
{
	public struct ShellLinkInfo
	{
		public ShellLinkInfo(string targetPath, bool isFolder)
		{
			TargetPath = targetPath;
			IsFolder = isFolder;
		}

		/// <summary>The stored target path of the shortcut.</summary>
		public string TargetPath { get; }

		/// <summary>True when the target was a folder when the shortcut was written.</summary>
		public bool IsFolder { get; }
	}

	/// <summary>
	/// Reads the stored target of a Windows shortcut (.lnk) straight from its bytes (MS-SHLLINK).
	/// It never resolves or opens the target, so it cannot show UI or touch the network.
	/// </summary>
	public static class ShellLinkParser
	{
		private const int HeaderSize = 0x4C;
		private const uint HasLinkTargetIdList = 0x1;
		private const uint HasLinkInfo = 0x2;
		private const uint DirectoryAttribute = 0x10;
		private const uint VolumeIdAndLocalBasePath = 0x1;
		private const uint CommonNetworkRelativeLinkAndPathSuffix = 0x2;

		/// <returns>The target, or null when the data is not a shortcut with a stored path.</returns>
		public static ShellLinkInfo? TryRead(byte[] data)
		{
			try
			{
				return Read(data);
			}
			catch (ArgumentOutOfRangeException)
			{
				return null;
			}
		}

		private static ShellLinkInfo? Read(byte[] data)
		{
			if (data.Length < HeaderSize || U32(data, 0, data.Length) != HeaderSize)
				return null;

			var flags = U32(data, 20, data.Length);
			var attributes = U32(data, 24, data.Length);

			var offset = HeaderSize;
			if ((flags & HasLinkTargetIdList) != 0)
				offset += 2 + U16(data, offset, data.Length);

			if ((flags & HasLinkInfo) == 0)
				return null;

			// From here on, offsets are relative to the start of the LinkInfo structure.
			var start = offset;
			var size = (int)U32(data, start, data.Length);
			if (size < 0x1C || start + size > data.Length)
				return null;

			var end = start + size;
			var headerSize = U32(data, start + 4, end);
			var infoFlags = U32(data, start + 8, end);
			var hasUnicode = headerSize >= 0x24;

			string? basePath = null;
			if ((infoFlags & VolumeIdAndLocalBasePath) != 0)
			{
				basePath = hasUnicode && U32(data, start + 28, end) != 0
					? ReadUnicode(data, start, (int)U32(data, start + 28, end), end)
					: ReadAnsi(data, start, (int)U32(data, start + 16, end), end);
			}

			if (string.IsNullOrEmpty(basePath) && (infoFlags & CommonNetworkRelativeLinkAndPathSuffix) != 0)
			{
				var network = start + (int)U32(data, start + 20, end);
				var netNameOffset = U32(data, network + 8, end);
				basePath = netNameOffset > 0x14
					? ReadUnicode(data, network, (int)U32(data, network + 20, end), end)
					: ReadAnsi(data, network, (int)netNameOffset, end);
			}

			if (basePath is null || basePath.Length == 0)
				return null;

			var suffix = hasUnicode && U32(data, start + 32, end) != 0
				? ReadUnicode(data, start, (int)U32(data, start + 32, end), end)
				: ReadAnsi(data, start, (int)U32(data, start + 24, end), end);

			var path = suffix.Length == 0
				? basePath
				: basePath[basePath.Length - 1] == '\\' ? basePath + suffix : basePath + "\\" + suffix;

			return new ShellLinkInfo(path, (attributes & DirectoryAttribute) != 0);
		}

		private static uint U32(byte[] data, int offset, int limit)
		{
			if (offset < 0 || offset + 4 > limit)
				throw new ArgumentOutOfRangeException(nameof(offset));

			return (uint)(data[offset] | data[offset + 1] << 8 | data[offset + 2] << 16 | data[offset + 3] << 24);
		}

		private static int U16(byte[] data, int offset, int limit)
		{
			if (offset < 0 || offset + 2 > limit)
				throw new ArgumentOutOfRangeException(nameof(offset));

			return data[offset] | data[offset + 1] << 8;
		}

		// ANSI strings use the system code page, which is what Windows wrote them with.
		private static string ReadAnsi(byte[] data, int start, int offset, int limit)
		{
			if (offset <= 0)
				return string.Empty;

			var from = start + offset;
			if (from >= limit)
				return string.Empty;

			var to = from;
			while (to < limit && data[to] != 0)
				to++;

			return Encoding.Default.GetString(data, from, to - from);
		}

		private static string ReadUnicode(byte[] data, int start, int offset, int limit)
		{
			if (offset <= 0)
				return string.Empty;

			var from = start + offset;
			if (from >= limit)
				return string.Empty;

			var to = from;
			while (to + 1 < limit && !(data[to] == 0 && data[to + 1] == 0))
				to += 2;

			return Encoding.Unicode.GetString(data, from, to - from);
		}
	}
}
