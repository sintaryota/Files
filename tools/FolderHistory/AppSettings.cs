// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System.Text.Json;

namespace FolderHistory
{
	internal sealed class AppSettings
	{
		public bool HasBounds { get; set; }
		public int Left { get; set; }
		public int Top { get; set; }
		public int Width { get; set; } = 340;
		public int Height { get; set; } = 520;

		public bool TopMost { get; set; } = true;

		/// <summary>Folders pinned to the top of the tree, in the order they were added.</summary>
		public List<string> PinnedFolders { get; set; } = [];

		/// <summary>Navigate an Explorer window that is already open instead of starting a new one.</summary>
		public bool ReuseExplorer { get; set; } = true;

		/// <summary>Hide the window at the left screen edge and show it when the pointer touches the edge.</summary>
		public bool EdgeMode { get; set; }

		public int EdgeWidth { get; set; } = 340;

		/// <summary>True once the first-run auto start choice was made, so later changes by the user are kept.</summary>
		public bool AutoStartConfigured { get; set; }

		/// <summary>Maximum number of leaf folders shown.</summary>
		public int MaxFolders { get; set; } = 40;

		/// <summary>Number of usage events kept and aggregated.</summary>
		public int HistorySize { get; set; } = 1000;

		/// <summary>Number of most recently used folders that are always candidates.</summary>
		public int RecentRequired { get; set; } = 8;

		/// <summary>Number of most recently used folders whose route is opened when the window becomes active.</summary>
		public int RoutesToOpen { get; set; } = 10;

		/// <summary>Number of most recently used folders drawn in bold.</summary>
		public int BoldCount { get; set; } = 3;

		/// <summary>Network paths treated as drives, one "X=\\server\share\folder" per line. Mapped drives are found on their own.</summary>
		public List<string> DriveAliases { get; set; } = [];

		// Keeps values edited by hand in settings.json within the ranges the settings window allows.
		public void Normalize()
		{
			MaxFolders = SettingLimits.Clamp(MaxFolders, SettingLimits.MaxFoldersMin, SettingLimits.MaxFoldersMax);
			HistorySize = SettingLimits.Clamp(HistorySize, SettingLimits.HistorySizeMin, SettingLimits.HistorySizeMax);
			RecentRequired = SettingLimits.Clamp(RecentRequired, SettingLimits.RecentRequiredMin, SettingLimits.RecentRequiredMax);
			RoutesToOpen = SettingLimits.Clamp(RoutesToOpen, SettingLimits.RoutesToOpenMin, SettingLimits.RoutesToOpenMax);
			BoldCount = SettingLimits.Clamp(BoldCount, SettingLimits.BoldCountMin, SettingLimits.BoldCountMax);
		}

		public static AppSettings Load()
		{
			try
			{
				if (File.Exists(AppPaths.SettingsFile))
				{
					var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.SettingsFile)) ?? new AppSettings();
					loaded.Normalize();
					return loaded;
				}
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
			{
			}

			return new AppSettings();
		}

		public void Save()
		{
			try
			{
				Directory.CreateDirectory(AppPaths.DataDirectory);
				File.WriteAllText(AppPaths.SettingsFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
			}
		}
	}
}
