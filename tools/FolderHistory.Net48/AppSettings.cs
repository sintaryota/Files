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

		// The serializer skips constructors, so defaults for values missing from the file are set here.
		[OnDeserializing]
		private void OnDeserializing(StreamingContext context) => SetDefaults();

		[OnDeserialized]
		private void OnDeserialized(StreamingContext context)
		{
			if (PinnedFolders is null)
				PinnedFolders = new List<string>();
		}

		private void SetDefaults()
		{
			Width = 340;
			Height = 520;
			TopMost = true;
			PinnedFolders = new List<string>();
			ReuseExplorer = true;
			EdgeWidth = 340;
		}

		public static AppSettings Load()
		{
			try
			{
				if (File.Exists(AppPaths.SettingsFile))
				{
					using var stream = File.OpenRead(AppPaths.SettingsFile);
					if (new DataContractJsonSerializer(typeof(AppSettings)).ReadObject(stream) is AppSettings loaded)
						return loaded;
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
