// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;

namespace FolderHistory
{
	/// <summary>
	/// Window and behavior settings. The JSON names match the .NET 10 build, so both share one file.
	/// </summary>
	[DataContract]
	internal sealed class AppSettings
	{
		public AppSettings() => SetDefaults();

		[DataMember(Name = "HasBounds")]
		public bool HasBounds { get; set; }

		[DataMember(Name = "Left")]
		public int Left { get; set; }

		[DataMember(Name = "Top")]
		public int Top { get; set; }

		[DataMember(Name = "Width")]
		public int Width { get; set; }

		[DataMember(Name = "Height")]
		public int Height { get; set; }

		[DataMember(Name = "TopMost")]
		public bool TopMost { get; set; }

		/// <summary>True once the first-run auto start choice was made, so later changes by the user are kept.</summary>
		[DataMember(Name = "AutoStartConfigured")]
		public bool AutoStartConfigured { get; set; }

		/// <summary>Folders pinned to the top of the tree, in the order they were added.</summary>
		[DataMember(Name = "PinnedFolders")]
		public List<string> PinnedFolders { get; set; } = new List<string>();

		/// <summary>Navigate an Explorer window that is already open instead of starting a new one.</summary>
		[DataMember(Name = "ReuseExplorer")]
		public bool ReuseExplorer { get; set; }

		/// <summary>Hide the window at the left screen edge and show it when the pointer touches the edge.</summary>
		[DataMember(Name = "EdgeMode")]
		public bool EdgeMode { get; set; }

		[DataMember(Name = "EdgeWidth")]
		public int EdgeWidth { get; set; }

		/// <summary>Maximum number of leaf folders shown.</summary>
		[DataMember(Name = "MaxFolders")]
		public int MaxFolders { get; set; }

		/// <summary>Number of usage events kept and aggregated.</summary>
		[DataMember(Name = "HistorySize")]
		public int HistorySize { get; set; }

		/// <summary>Number of most recently used folders that are always candidates.</summary>
		[DataMember(Name = "RecentRequired")]
		public int RecentRequired { get; set; }

		/// <summary>Number of most recently used folders whose route is opened when the window becomes active.</summary>
		[DataMember(Name = "RoutesToOpen")]
		public int RoutesToOpen { get; set; }

		/// <summary>Number of most recently used folders drawn in bold.</summary>
		[DataMember(Name = "BoldCount")]
		public int BoldCount { get; set; }

		/// <summary>Network paths treated as drives, one "X=\\server\share\folder" per line. Mapped drives are found on their own.</summary>
		[DataMember(Name = "DriveAliases")]
		public List<string> DriveAliases { get; set; } = new List<string>();

		// Keeps values edited by hand in settings.json within the ranges the settings window allows.
		public void Normalize()
		{
			MaxFolders = SettingLimits.Clamp(MaxFolders, SettingLimits.MaxFoldersMin, SettingLimits.MaxFoldersMax);
			HistorySize = SettingLimits.Clamp(HistorySize, SettingLimits.HistorySizeMin, SettingLimits.HistorySizeMax);
			RecentRequired = SettingLimits.Clamp(RecentRequired, SettingLimits.RecentRequiredMin, SettingLimits.RecentRequiredMax);
			RoutesToOpen = SettingLimits.Clamp(RoutesToOpen, SettingLimits.RoutesToOpenMin, SettingLimits.RoutesToOpenMax);
			BoldCount = SettingLimits.Clamp(BoldCount, SettingLimits.BoldCountMin, SettingLimits.BoldCountMax);
		}

		// The serializer skips constructors, so defaults for values missing from the file are set here.
		[OnDeserializing]
		private void OnDeserializing(StreamingContext context) => SetDefaults();

		[OnDeserialized]
		private void OnDeserialized(StreamingContext context)
		{
			if (PinnedFolders is null)
				PinnedFolders = new List<string>();

			if (DriveAliases is null)
				DriveAliases = new List<string>();
		}

		private void SetDefaults()
		{
			Width = 340;
			Height = 520;
			TopMost = true;
			PinnedFolders = new List<string>();
			ReuseExplorer = true;
			EdgeWidth = 340;
			MaxFolders = 40;
			HistorySize = 1000;
			RecentRequired = 8;
			RoutesToOpen = 10;
			BoldCount = 3;
			DriveAliases = new List<string>();
		}

		public static AppSettings Load()
		{
			try
			{
				if (File.Exists(AppPaths.SettingsFile))
				{
					using var stream = File.OpenRead(AppPaths.SettingsFile);
					if (new DataContractJsonSerializer(typeof(AppSettings)).ReadObject(stream) is AppSettings loaded)
					{
						loaded.Normalize();
						return loaded;
					}
				}
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SerializationException || ex is XmlException)
			{
			}

			return new AppSettings();
		}

		public void Save()
		{
			try
			{
				Directory.CreateDirectory(AppPaths.DataDirectory);
				using var stream = File.Create(AppPaths.SettingsFile);
				using var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, new UTF8Encoding(false), false, true);
				new DataContractJsonSerializer(typeof(AppSettings)).WriteObject(writer, this);
				writer.Flush();
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
			}
		}
	}
}
