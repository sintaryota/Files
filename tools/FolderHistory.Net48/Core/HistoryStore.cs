// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;

namespace FolderHistory.Core
{
	/// <summary>
	/// Persists a <see cref="HistoryLog"/> as JSON, in the same format as the .NET 10 build. Writes are asynchronous and debounced.
	/// </summary>
	public sealed class HistoryStore
	{
		private const int CurrentVersion = 1;

		private readonly string filePath;
		private readonly TimeSpan debounce;
		private readonly Action<Exception>? onError;
		private readonly SemaphoreSlim writeLock = new SemaphoreSlim(1, 1);
		private readonly object timerGate = new object();
		private CancellationTokenSource? pending;

		public HistoryStore(string filePath, TimeSpan? debounce = null, Action<Exception>? onError = null)
		{
			this.filePath = filePath;
			this.debounce = debounce ?? TimeSpan.FromSeconds(1);
			this.onError = onError;
		}

		public string BackupPath => filePath + ".bak";

		/// <summary>
		/// Reads the file into <paramref name="log"/>. A missing file leaves it empty; a damaged file is moved to <c>.bak</c> and the log starts empty.
		/// </summary>
		public Task LoadAsync(HistoryLog log) => Task.Run(() => Load(log));

		private void Load(HistoryLog log)
		{
			byte[] bytes;
			try
			{
				if (!File.Exists(filePath))
					return;

				bytes = File.ReadAllBytes(filePath);
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
				onError?.Invoke(ex);
				return;
			}

			try
			{
				HistoryFileDto? data;
				using (var stream = new MemoryStream(bytes))
					data = (HistoryFileDto?)CreateSerializer().ReadObject(stream);

				if (data is null)
					throw new SerializationException("Empty history file.");
				if (data.Version != CurrentVersion)
					throw new SerializationException("Unsupported history version " + data.Version + ".");

				var events = (data.Events ?? new List<HistoryEventDto>()).Select(ToEvent).ToList();
				var imports = new Dictionary<HistorySource, DateTimeOffset>();
				if (data.LastImported is not null)
				{
					foreach (var pair in data.LastImported)
						imports[ParseSource(pair.Key)] = ParseTime(pair.Value);
				}

				log.Load(events, imports);
			}
			catch (Exception ex) when (ex is SerializationException || ex is XmlException || ex is ArgumentException || ex is FormatException || ex is InvalidCastException)
			{
				onError?.Invoke(ex);
				Quarantine();
			}
		}

		/// <summary>
		/// Schedules a write after the debounce interval. Calls made in the meantime restart the interval.
		/// </summary>
		public void ScheduleSave(HistoryLog log)
		{
			CancellationTokenSource cts;
			lock (timerGate)
			{
				pending?.Cancel();
				cts = pending = new CancellationTokenSource();
			}

			Task.Run(async () =>
			{
				try
				{
					await Task.Delay(debounce, cts.Token).ConfigureAwait(false);
					await SaveAsync(log).ConfigureAwait(false);
				}
				catch (OperationCanceledException)
				{
				}
				catch (Exception ex)
				{
					onError?.Invoke(ex);
				}
			});
		}

		/// <summary>
		/// Writes immediately, skipping the debounce. Use on shutdown.
		/// </summary>
		public async Task SaveAsync(HistoryLog log)
		{
			var data = new HistoryFileDto
			{
				Version = CurrentVersion,
				LastImported = log.SnapshotImports().ToDictionary(pair => FormatSource(pair.Key), pair => FormatTime(pair.Value)),
				Events = log.Snapshot().OrderBy(e => e.Time).Select(ToDto).ToList(),
			};

			byte[] bytes;
			using (var stream = new MemoryStream())
			{
				using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, new UTF8Encoding(false), false, true))
				{
					CreateSerializer().WriteObject(writer, data);
					writer.Flush();
				}

				bytes = stream.ToArray();
			}

			await writeLock.WaitAsync().ConfigureAwait(false);
			try
			{
				await Task.Run(() =>
				{
					var directory = Path.GetDirectoryName(filePath);
					if (!string.IsNullOrEmpty(directory))
						Directory.CreateDirectory(directory);

					var temp = filePath + ".tmp";
					File.WriteAllBytes(temp, bytes);

					if (File.Exists(filePath))
						File.Replace(temp, filePath, null);
					else
						File.Move(temp, filePath);
				}).ConfigureAwait(false);
			}
			finally
			{
				writeLock.Release();
			}
		}

		private void Quarantine()
		{
			try
			{
				if (File.Exists(BackupPath))
					File.Delete(BackupPath);

				File.Move(filePath, BackupPath);
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
				onError?.Invoke(ex);
			}
		}

		private static DataContractJsonSerializer CreateSerializer()
			=> new DataContractJsonSerializer(typeof(HistoryFileDto), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });

		private static HistoryEvent ToEvent(HistoryEventDto d)
			=> new HistoryEvent(
				ParseTime(d.Time),
				d.FilePath ?? throw new SerializationException("filePath is missing."),
				d.Folder ?? throw new SerializationException("folder is missing."),
				ParseSource(d.Source));

		private static HistoryEventDto ToDto(HistoryEvent e)
			=> new HistoryEventDto { Time = FormatTime(e.Time), FilePath = e.FilePath, Folder = e.Folder, Source = FormatSource(e.Source) };

		internal static string FormatTime(DateTimeOffset time)
			=> time.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.FFFFFFFZ", CultureInfo.InvariantCulture);

		private static DateTimeOffset ParseTime(string? value)
		{
			if (string.IsNullOrEmpty(value))
				throw new SerializationException("time is missing.");

			return DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
		}

		private static string FormatSource(HistorySource source)
		{
			switch (source)
			{
				case HistorySource.Files: return "files";
				case HistorySource.RecentItems: return "recentItems";
				case HistorySource.WordMru: return "wordMru";
				default: throw new ArgumentOutOfRangeException(nameof(source));
			}
		}

		private static HistorySource ParseSource(string? value)
		{
			switch (value)
			{
				case "files": return HistorySource.Files;
				case "recentItems": return HistorySource.RecentItems;
				case "wordMru": return HistorySource.WordMru;
				default: throw new SerializationException("Unknown source '" + value + "'.");
			}
		}

		[DataContract]
		internal sealed class HistoryFileDto
		{
			[DataMember(Name = "version", Order = 0)]
			public int Version { get; set; }

			[DataMember(Name = "lastImported", Order = 1, EmitDefaultValue = false)]
			public Dictionary<string, string>? LastImported { get; set; }

			[DataMember(Name = "events", Order = 2, EmitDefaultValue = false)]
			public List<HistoryEventDto>? Events { get; set; }
		}

		[DataContract]
		internal sealed class HistoryEventDto
		{
			[DataMember(Name = "time", Order = 0)]
			public string? Time { get; set; }

			[DataMember(Name = "filePath", Order = 1)]
			public string? FilePath { get; set; }

			[DataMember(Name = "folder", Order = 2)]
			public string? Folder { get; set; }

			[DataMember(Name = "source", Order = 3)]
			public string? Source { get; set; }
		}
	}
}
