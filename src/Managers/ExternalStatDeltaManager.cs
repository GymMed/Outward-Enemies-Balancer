using OutwardEnemiesBalancer.Balancing;
using OutwardEnemiesBalancer.Balancing.External;
using OutwardEnemiesBalancer.Balancing.Internal;
using OutwardEnemiesBalancer.Events;
using OutwardModsCommunicator.EventBus;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace OutwardEnemiesBalancer.Managers
{
    public sealed class ExternalStatDeltaManager
    {
        private static ExternalStatDeltaManager _instance;
        private readonly StatDeltaStore _store = new StatDeltaStore();

        private ExternalStatDeltaManager() { }

        public static ExternalStatDeltaManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new ExternalStatDeltaManager();
                return _instance;
            }
        }

        public StatDeltaStore Store => _store;

        public void ApplyFromPayload(EventPayload payload)
        {
            if (payload == null)
                return;

            string enemyUid = payload.Get<string>("enemyUid", null);
            if (string.IsNullOrEmpty(enemyUid))
                enemyUid = payload.Get<string>("enemyId", null);
            string sourceId = payload.Get<string>("sourceId", null);
            string scene = payload.Get<string>("scene", null);
            int? level = payload.Get<int?>("level", null);
            string elementType = payload.Get<string>("elementType", null);

            if (string.IsNullOrEmpty(enemyUid) || string.IsNullOrEmpty(sourceId))
            {
                EventBusPublisher.SendStatDeltasResult(EventBusPublisher.Event_StatDeltasApplyFailed, enemyUid, sourceId, scene, level, elementType, false, "Missing required enemyUid or sourceId.", null);
                return;
            }

            if (!TryFindAliveCharacterByUid(enemyUid, out Character character))
            {
                EventBusPublisher.SendStatDeltasResult(EventBusPublisher.Event_StatDeltasApplyFailed, enemyUid, sourceId, scene, level, elementType, false, $"Character with UID '{enemyUid}' not found/alive.", null);
                return;
            }

            ValueModifierType modifierType = ParseModifierType(payload.Get<object>("modifierType", null), ValueModifierType.Add);
            float? maxHealthFlatFloor = payload.Get<float?>("maxHealthFlatFloor", null);
            float? minClamp = payload.Get<float?>("minClamp", null);
            float? maxClamp = payload.Get<float?>("maxClamp", null);

            List<StatDeltaRecord> records = BuildRecords(payload, enemyUid, sourceId, scene, level, elementType, modifierType, minClamp, maxClamp, maxHealthFlatFloor);

            if (records.Count == 0)
            {
                EventBusPublisher.SendStatDeltasResult(EventBusPublisher.Event_StatDeltasApplyFailed, enemyUid, sourceId, scene, level, elementType, false, "No valid stat deltas provided.", null);
                return;
            }

            Dictionary<string, float> appliedValues = new Dictionary<string, float>();
            List<string> appliedKeys = new List<string>();

            foreach (StatDeltaRecord record in records)
            {
                UpsertAndApply(character, record);
                appliedKeys.Add(record.StatKey);
                appliedValues[record.StatKey] = StatAccessor.GetStatValue(character.Stats, record.StatType);
            }

            EventBusPublisher.SendStatDeltasResult(EventBusPublisher.Event_StatDeltasApplied, enemyUid, sourceId, scene, level, elementType, true, "Applied stat deltas.", appliedValues);

#if DEBUG
            Debug.Log($"[EnemiesBalancer] Applied {appliedKeys.Count} stat delta(s) for uid={enemyUid} source={sourceId} level={level} element={elementType}");
#endif
        }

        public void RemoveFromPayload(EventPayload payload)
        {
            if (payload == null)
                return;

            string enemyUid = payload.Get<string>("enemyUid", null);
            if (string.IsNullOrEmpty(enemyUid))
                enemyUid = payload.Get<string>("enemyId", null);
            string sourceId = payload.Get<string>("sourceId", null);
            string scene = payload.Get<string>("scene", null);
            int? level = payload.Get<int?>("level", null);
            string elementType = payload.Get<string>("elementType", null);

            if (string.IsNullOrEmpty(enemyUid) || string.IsNullOrEmpty(sourceId))
            {
                EventBusPublisher.SendStatDeltasResult(EventBusPublisher.Event_StatDeltasApplyFailed, enemyUid, sourceId, scene, level, elementType, false, "Missing required enemyUid or sourceId.", null);
                return;
            }

            if (!TryFindAliveCharacterByUid(enemyUid, out Character character))
            {
                EventBusPublisher.SendStatDeltasResult(EventBusPublisher.Event_StatDeltasApplyFailed, enemyUid, sourceId, scene, level, elementType, false, $"Character with UID '{enemyUid}' not found/alive.", null);
                return;
            }

            List<string> statKeys = payload.Get<List<string>>("statKeys", null);
            if (statKeys == null || statKeys.Count == 0)
            {
                statKeys = _store.GetStatKeysForSource(enemyUid, sourceId);
            }

            Dictionary<string, float> restoredValues = new Dictionary<string, float>();
            foreach (string statKey in statKeys)
            {
                if (string.IsNullOrEmpty(statKey))
                    continue;

                if (!TryResolveStatType(statKey, out EnemyBalanceStatType statType, out string canonicalKey))
                    continue;

                bool removed = _store.Remove(enemyUid, sourceId, canonicalKey);
                if (!removed && !_store.TryGetBaseline(enemyUid, canonicalKey, out _))
                {
                    continue; // nothing to do
                }

                RecomputeAndApply(character, enemyUid, canonicalKey, statType);
                restoredValues[canonicalKey] = StatAccessor.GetStatValue(character.Stats, statType);
            }

            EventBusPublisher.SendStatDeltasResult(EventBusPublisher.Event_StatDeltasRemoved, enemyUid, sourceId, scene, level, elementType, true, "Removed stat deltas.", restoredValues);
        }

        private void UpsertAndApply(Character character, StatDeltaRecord record)
        {
            if (character == null || character.Stats == null || record == null)
                return;

            if (!_store.TryGetBaseline(record.EnemyUid, record.StatKey, out _))
            {
                float baseline = StatAccessor.GetStatValue(character.Stats, record.StatType);
                _store.SetBaseline(record.EnemyUid, record.StatKey, baseline);
            }

            _store.Upsert(record);
            RecomputeAndApply(character, record.EnemyUid, record.StatKey, record.StatType);
        }

        private void RecomputeAndApply(Character character, string enemyUid, string statKey, EnemyBalanceStatType statType)
        {
            if (character == null || character.Stats == null)
                return;

            if (!_store.TryGetBaseline(enemyUid, statKey, out float baseline))
            {
                baseline = StatAccessor.GetStatValue(character.Stats, statType);
                _store.SetBaseline(enemyUid, statKey, baseline);
            }

            List<StatDeltaRecord> records = _store.GetRecords(enemyUid, statKey);
            if (records.Count == 0)
            {
                // restore baseline
                StatAccessor.SetStatValue(character, statType, baseline);
                _store.ClearBaselineIfEmpty(enemyUid, statKey);
                return;
            }

            float value = baseline;
            float? maxHealthFlatFloor = null;
            float? minClamp = null;
            float? maxClamp = null;

            foreach (StatDeltaRecord record in records)
            {
                value = StatAccessor.ApplyModification(value, record.ModifierType, record.Value);
                if (record.MinClamp.HasValue)
                    minClamp = minClamp.HasValue ? Mathf.Max(minClamp.Value, record.MinClamp.Value) : record.MinClamp.Value;
                if (record.MaxClamp.HasValue)
                    maxClamp = maxClamp.HasValue ? Mathf.Min(maxClamp.Value, record.MaxClamp.Value) : record.MaxClamp.Value;
                if (record.MaxHealthFlatFloor.HasValue)
                    maxHealthFlatFloor = maxHealthFlatFloor.HasValue ? Mathf.Max(maxHealthFlatFloor.Value, record.MaxHealthFlatFloor.Value) : record.MaxHealthFlatFloor.Value;
            }

            if (maxHealthFlatFloor.HasValue && statType == EnemyBalanceStatType.MaxHealth)
                value = Mathf.Max(value, maxHealthFlatFloor.Value);

            if (minClamp.HasValue)
                value = Mathf.Max(value, minClamp.Value);
            if (maxClamp.HasValue)
                value = Mathf.Min(value, maxClamp.Value);

            StatAccessor.SetStatValue(character, statType, value);
        }

        private static List<StatDeltaRecord> BuildRecords(
            EventPayload payload,
            string enemyUid,
            string sourceId,
            string scene,
            int? level,
            string elementType,
            ValueModifierType defaultModifierType,
            float? minClamp,
            float? maxClamp,
            float? maxHealthFlatFloor)
        {
            List<StatDeltaRecord> records = new List<StatDeltaRecord>();

            // Generic dictionary: statDeltas { "MaxHealth": 1.2, "ImpactResistance": -10 }
            Dictionary<string, float> statDeltas = payload.Get<Dictionary<string, float>>("statDeltas", null);
            if (statDeltas != null)
            {
                foreach (var kvp in statDeltas)
                {
                    AddRecord(records, enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp, maxHealthFlatFloor, kvp.Key, kvp.Value);
                }
            }

            // Also accept object dictionary (from OMC payload deserialization)
            Dictionary<string, object> statDeltasObj = payload.Get<Dictionary<string, object>>("statDeltas", null);
            if (statDeltasObj != null && statDeltas == null)
            {
                foreach (var kvp in statDeltasObj)
                {
                    if (TryToFloat(kvp.Value, out float v))
                        AddRecord(records, enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp, maxHealthFlatFloor, kvp.Key, v);
                }
            }

            // Explicit convenience fields
            AddFloatField(payload, records, "maxHealth", EnemyBalanceStatType.MaxHealth, "MaxHealth", enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp, maxHealthFlatFloor);
            AddFloatField(payload, records, "maxHealthDelta", EnemyBalanceStatType.MaxHealth, "MaxHealth", enemyUid, sourceId, scene, level, elementType, ValueModifierType.Add, minClamp, maxClamp, maxHealthFlatFloor);
            AddFloatField(payload, records, "maxHealthMultiplier", EnemyBalanceStatType.MaxHealth, "MaxHealth", enemyUid, sourceId, scene, level, elementType, ValueModifierType.Scale, minClamp, maxClamp, maxHealthFlatFloor);
            AddFloatField(payload, records, "maxStamina", EnemyBalanceStatType.MaxStamina, "MaxStamina", enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp, null);
            AddFloatField(payload, records, "maxMana", EnemyBalanceStatType.MaxMana, "MaxMana", enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp, null);
            AddFloatField(payload, records, "impactResistance", EnemyBalanceStatType.ImpactResistance, "ImpactResistance", enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp, null);
            AddFloatField(payload, records, "impact", EnemyBalanceStatType.Impact, "Impact", enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp, null);
            AddFloatField(payload, records, "movementSpeed", EnemyBalanceStatType.MovementSpeed, "MovementSpeed", enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp, null);

            // Elemental dicts by name or index
            AddDamageTypeDictionary(payload, records, "damageDeltas", "Damage", enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp);
            AddDamageTypeDictionary(payload, records, "protectionDeltas", "Protection", enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp);
            AddDamageTypeDictionary(payload, records, "resistanceDeltas", "Resistance", enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp);

            // Single statType + value
            string statTypeName = payload.Get<string>("statType", null);
            float? singleValue = payload.Get<float?>("value", null);
            if (!string.IsNullOrEmpty(statTypeName) && singleValue.HasValue)
            {
                AddRecord(records, enemyUid, sourceId, scene, level, elementType, defaultModifierType, minClamp, maxClamp, maxHealthFlatFloor, statTypeName, singleValue.Value);
            }

            return records;
        }

        private static void AddFloatField(EventPayload payload, List<StatDeltaRecord> records, string fieldKey, EnemyBalanceStatType statType, string canonicalKey,
            string enemyUid, string sourceId, string scene, int? level, string elementType,
            ValueModifierType modifierType, float? minClamp, float? maxClamp, float? maxHealthFlatFloor)
        {
            float? value = payload.Get<float?>(fieldKey, null);
            if (!value.HasValue)
                return;

            records.Add(new StatDeltaRecord
            {
                EnemyUid = enemyUid,
                SourceId = sourceId,
                StatKey = canonicalKey,
                StatType = statType,
                ModifierType = modifierType,
                Value = value.Value,
                MinClamp = minClamp,
                MaxClamp = maxClamp,
                MaxHealthFlatFloor = maxHealthFlatFloor,
                Level = level,
                ElementType = elementType,
                Scene = scene
            });
        }

        private static void AddDamageTypeDictionary(EventPayload payload, List<StatDeltaRecord> records, string payloadKey, string suffix,
            string enemyUid, string sourceId, string scene, int? level, string elementType,
            ValueModifierType modifierType, float? minClamp, float? maxClamp)
        {
            Dictionary<string, float> dict = payload.Get<Dictionary<string, float>>(payloadKey, null);
            if (dict != null)
            {
                foreach (var kvp in dict)
                    AddDamageTypeRecord(records, enemyUid, sourceId, scene, level, elementType, modifierType, minClamp, maxClamp, suffix, kvp.Key, kvp.Value);
                return;
            }

            Dictionary<string, object> dictObj = payload.Get<Dictionary<string, object>>(payloadKey, null);
            if (dictObj == null)
                return;

            foreach (var kvp in dictObj)
            {
                if (TryToFloat(kvp.Value, out float v))
                    AddDamageTypeRecord(records, enemyUid, sourceId, scene, level, elementType, modifierType, minClamp, maxClamp, suffix, kvp.Key, v);
            }
        }

        private static void AddDamageTypeRecord(List<StatDeltaRecord> records, string enemyUid, string sourceId, string scene, int? level, string elementType,
            ValueModifierType modifierType, float? minClamp, float? maxClamp, string suffix, string elementKey, float value)
        {
            if (!TryResolveDamageTypeStat(elementKey, suffix, out EnemyBalanceStatType statType, out string canonicalKey))
                return;

            records.Add(new StatDeltaRecord
            {
                EnemyUid = enemyUid,
                SourceId = sourceId,
                StatKey = canonicalKey,
                StatType = statType,
                ModifierType = modifierType,
                Value = value,
                MinClamp = minClamp,
                MaxClamp = maxClamp,
                Level = level,
                ElementType = elementType,
                Scene = scene
            });
        }

        private static void AddRecord(List<StatDeltaRecord> records, string enemyUid, string sourceId, string scene, int? level, string elementType,
            ValueModifierType modifierType, float? minClamp, float? maxClamp, float? maxHealthFlatFloor, string statKey, float value)
        {
            if (!TryResolveStatType(statKey, out EnemyBalanceStatType statType, out string canonicalKey))
                return;

            records.Add(new StatDeltaRecord
            {
                EnemyUid = enemyUid,
                SourceId = sourceId,
                StatKey = canonicalKey,
                StatType = statType,
                ModifierType = modifierType,
                Value = value,
                MinClamp = minClamp,
                MaxClamp = maxClamp,
                MaxHealthFlatFloor = statType == EnemyBalanceStatType.MaxHealth ? maxHealthFlatFloor : null,
                Level = level,
                ElementType = elementType,
                Scene = scene
            });
        }

        private static bool TryResolveStatType(string key, out EnemyBalanceStatType statType, out string canonicalKey)
        {
            statType = default;
            canonicalKey = null;
            if (string.IsNullOrEmpty(key))
                return false;

            if (Enum.TryParse(key, true, out statType))
            {
                canonicalKey = statType.ToString();
                return true;
            }

            // allow aliases
            string normalized = key.Trim().Replace(" ", "");
            if (Enum.TryParse(normalized, true, out statType))
            {
                canonicalKey = statType.ToString();
                return true;
            }

            return false;
        }

        private static bool TryResolveDamageTypeStat(string elementKey, string suffix, out EnemyBalanceStatType statType, out string canonicalKey)
        {
            statType = default;
            canonicalKey = null;
            if (string.IsNullOrEmpty(elementKey))
                return false;

            string name = elementKey.Trim();
            // index mapping: 0 Physical,1 Ethereal,2 Decay,3 Electric,4 Frost,5 Fire
            if (int.TryParse(name, out int index))
            {
                name = index switch
                {
                    0 => "Physical",
                    1 => "Ethereal",
                    2 => "Decay",
                    3 => "Electric",
                    4 => "Frost",
                    5 => "Fire",
                    _ => null
                };
            }

            if (string.IsNullOrEmpty(name))
                return false;

            // accept "Physical" or "PhysicalDamage"
            if (name.EndsWith("Damage", StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith("Protection", StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith("Resistance", StringComparison.OrdinalIgnoreCase))
            {
                return TryResolveStatType(name, out statType, out canonicalKey);
            }

            string statName = name + suffix; // e.g. Physical + Damage
            return TryResolveStatType(statName, out statType, out canonicalKey);
        }

        private static ValueModifierType ParseModifierType(object value, ValueModifierType defaultValue)
        {
            if (value == null)
                return defaultValue;

            if (value is ValueModifierType vt)
                return vt;

            if (value is int i && Enum.IsDefined(typeof(ValueModifierType), i))
                return (ValueModifierType)i;

            string s = value.ToString();
            if (!string.IsNullOrEmpty(s) && Enum.TryParse(s, true, out ValueModifierType parsed))
                return parsed;

            return defaultValue;
        }

        private static bool TryToFloat(object value, out float result)
        {
            result = 0f;
            if (value == null) return false;
            try
            {
                switch (value)
                {
                    case float f: result = f; return true;
                    case double d: result = (float)d; return true;
                    case int i: result = i; return true;
                    case long l: result = l; return true;
                    case decimal m: result = (float)m; return true;
                    case string s: return float.TryParse(s, out result);
                    default:
                        result = Convert.ToSingle(value);
                        return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool TryFindAliveCharacterByUid(string uid, out Character character)
        {
            character = null;
            if (string.IsNullOrEmpty(uid))
                return false;

            CharacterAI[] aiArray = UnityEngine.Object.FindObjectsOfType<CharacterAI>();
            foreach (CharacterAI ai in aiArray)
            {
                Character c = ai.Character;
                if (c == null || !c.Alive)
                    continue;

                if (c.UID != null && string.Equals(c.UID.Value, uid, StringComparison.Ordinal))
                {
                    character = c;
                    return true;
                }
            }

            return false;
        }
    }
}
