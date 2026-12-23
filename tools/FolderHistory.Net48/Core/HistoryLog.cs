// Copyright (c) koji inoguchi(nagasaki)
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;

namespace FolderHistory.Core
{
	/// <summary>
	/// In-memory usage events, deduplicated across sources and capped at <see cref="HistoryDefaults.HistorySize"/>. Thread-safe.
	/// </summary>
	public sealed class HistoryLog
	{
		private readonly object gate = new object();
		private readonly List<HistoryEvent> events = new List<HistoryEvent>();
		private readonly Dictionary<HistorySource, DateTimeOffset> lastImported = new Dictionary<HistorySource, DateTimeOffset>();
		private int capacity;
		private readonly TimeSpan dedupeWindow;

		public HistoryLog(int capacity = HistoryDefaults.HistorySize, int dedupeSeconds = HistoryDefaults.DedupeSeconds)
		{
			this.capacity = capacity;
			dedupeWindow = TimeSpan.FromSeconds(dedupeSeconds);
		}

		/// <summary>Paths for which this returns true are never recorded, such as the app's own data folder.</summary>
		public Func<string, bool>? Exclude { get; set; }

		/// <summary>The number of events kept. Lowering it drops the oldest events.</summary>
		public int Capacity
		{
			get
			{
				lock (gate)
					return capacity;
			}
			set
			{
				lock (gate)
				{
					capacity = Math.Max(1, value);
					Trim();
				}

				Changed?.Invoke(this, EventArgs.Empty);
			}
		}

		/// <summary>Raised after the event list or import times change.</summary>
		public event EventHandler? Changed;

		/// <summary>
		/// Adds an event. Returns false when it is excluded, or when the same file was already recorded by another source within the dedupe window.
		/// </summary>
		public bool Add(HistoryEvent e)
		{
			var normalized = e.WithPaths(HistoryPath.Normalize(e.FilePath), HistoryPath.Normalize(e.Folder));

			if (Exclude?.Invoke(normalized.FilePath) == true)
				return false;

			lock (gate)
			{
				if (events.Any(x =>
					x.Source != normalized.Source &&
					HistoryPath.Comparer.Equals(x.FilePath, normalized.FilePath) &&
					(x.Time - normalized.Time).Duration() <= dedupeWindow))
					return false;

				events.Add(normalized);
				Trim();
			}

			Changed?.Invoke(this, EventArgs.Empty);
			return true;
		}

		public IReadOnlyList<HistoryEvent> Snapshot()
		{
			lock (gate)
				return events.ToList();
		}

		public DateTimeOffset? GetLastImported(HistorySource source)
		{
			lock (gate)
				return lastImported.TryGetValue(source, out var t) ? t : (DateTimeOffset?)null;
		}

		public void SetLastImported(HistorySource source, DateTimeOffset time)
		{
			lock (gate)
				lastImported[source] = time;

			Changed?.Invoke(this, EventArgs.Empty);
		}

		internal Dictionary<HistorySource, DateTimeOffset> SnapshotImports()
		{
			lock (gate)
				return new Dictionary<HistorySource, DateTimeOffset>(lastImported);
		}

		internal void Load(IEnumerable<HistoryEvent> loaded, IDictionary<HistorySource, DateTimeOffset> imports)
		{
			lock (gate)
			{
				events.Clear();
				events.AddRange(loaded
					.Select(e => e.WithPaths(HistoryPath.Normalize(e.FilePath), HistoryPath.Normalize(e.Folder)))
					.Where(e => Exclude?.Invoke(e.FilePath) != true));
				Trim();

				lastImported.Clear();
				foreach (var pair in imports)
					lastImported[pair.Key] = pair.Value;
			}

			Changed?.Invoke(this, EventArgs.Empty);
		}

		private void Trim()
		{
			var excess = events.Count - capacity;
			if (excess <= 0)
				return;

			foreach (var old in events.OrderBy(e => e.Time).Take(excess).ToList())
				events.Remove(old);
		}
	}
}
