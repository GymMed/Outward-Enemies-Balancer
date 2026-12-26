using OutwardEnemiesBalancer.Balancing;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OutwardEnemiesBalancer.Balancing.External
{
    /// <summary>
    /// In-memory store for source-tagged external stat deltas.
    /// Keyed by (enemyUid, statKey) with per-source records for idempotent upsert/remove.
    /// </summary>
    public sealed class StatDeltaStore
    {
        private readonly object _lock = new object();

        private sealed class StatState
        {
            public float Baseline;
            public readonly Dictionary<string, StatDeltaRecord> RecordsBySource = new Dictionary<string, StatDeltaRecord>(StringComparer.Ordinal);
        }

        private readonly Dictionary<string, StatState> _states = new Dictionary<string, StatState>(StringComparer.Ordinal);

        private static string MakeKey(string enemyUid, string statKey)
        {
            return (enemyUid ?? string.Empty) + "|" + (statKey ?? string.Empty);
        }

        public bool TryGetBaseline(string enemyUid, string statKey, out float baseline)
        {
            lock (_lock)
            {
                if (_states.TryGetValue(MakeKey(enemyUid, statKey), out StatState state))
                {
                    baseline = state.Baseline;
                    return true;
                }
            }

            baseline = 0f;
            return false;
        }

        public void EnsureBaseline(string enemyUid, string statKey, float baseline)
        {
            lock (_lock)
            {
                string key = MakeKey(enemyUid, statKey);
                if (!_states.TryGetValue(key, out StatState state))
                {
                    state = new StatState { Baseline = baseline };
                    _states[key] = state;
                }
            }
        }

        public void Upsert(StatDeltaRecord record)
        {
            if (record == null || string.IsNullOrEmpty(record.EnemyUid) || string.IsNullOrEmpty(record.SourceId) || string.IsNullOrEmpty(record.StatKey))
                return;

            lock (_lock)
            {
                string key = MakeKey(record.EnemyUid, record.StatKey);
                if (!_states.TryGetValue(key, out StatState state))
                {
                    state = new StatState { Baseline = 0f };
                    _states[key] = state;
                }

                state.RecordsBySource[record.SourceId] = record;
            }
        }

        public List<StatDeltaRecord> GetRecords(string enemyUid, string statKey)
        {
            lock (_lock)
            {
                if (_states.TryGetValue(MakeKey(enemyUid, statKey), out StatState state))
                {
                    return state.RecordsBySource.Values
                        .OrderBy(r => r.SourceId, StringComparer.Ordinal)
                        .ToList();
                }
            }

            return new List<StatDeltaRecord>();
        }

        public bool Remove(string enemyUid, string sourceId, string statKey)
        {
            lock (_lock)
            {
                string key = MakeKey(enemyUid, statKey);
                if (!_states.TryGetValue(key, out StatState state))
                    return false;

                bool removed = state.RecordsBySource.Remove(sourceId);
                if (removed && state.RecordsBySource.Count == 0)
                {
                    // Keep baseline entry? no - caller will restore baseline then we can clear.
                }
                return removed;
            }
        }

        public List<string> GetStatKeysForSource(string enemyUid, string sourceId)
        {
            lock (_lock)
            {
                List<string> keys = new List<string>();
                foreach (var kvp in _states)
                {
                    if (kvp.Value.RecordsBySource.ContainsKey(sourceId))
                    {
                        // key format enemyUid|statKey
                        string prefix = (enemyUid ?? string.Empty) + "|";
                        if (kvp.Key.StartsWith(prefix, StringComparison.Ordinal))
                        {
                            keys.Add(kvp.Key.Substring(prefix.Length));
                        }
                    }
                }
                return keys;
            }
        }

        public bool HasRecords(string enemyUid, string statKey)
        {
            lock (_lock)
            {
                if (_states.TryGetValue(MakeKey(enemyUid, statKey), out StatState state))
                    return state.RecordsBySource.Count > 0;
            }
            return false;
        }

        public void ClearBaselineIfEmpty(string enemyUid, string statKey)
        {
            lock (_lock)
            {
                string key = MakeKey(enemyUid, statKey);
                if (_states.TryGetValue(key, out StatState state) && state.RecordsBySource.Count == 0)
                {
                    _states.Remove(key);
                }
            }
        }

        public void SetBaseline(string enemyUid, string statKey, float baseline)
        {
            lock (_lock)
            {
                string key = MakeKey(enemyUid, statKey);
                if (!_states.TryGetValue(key, out StatState state))
                {
                    state = new StatState { Baseline = baseline };
                    _states[key] = state;
                }
                else
                {
                    state.Baseline = baseline;
                }
            }
        }
    }
}
