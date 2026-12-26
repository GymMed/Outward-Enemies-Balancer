#if DEBUG
using OutwardEnemiesBalancer.Balancing;
using OutwardEnemiesBalancer.Managers;
using OutwardModsCommunicator.EventBus;
using System.Collections.Generic;
using UnityEngine;

namespace OutwardEnemiesBalancer.Events.Tests
{
    public static class StatDeltaTestRunner
    {
        public static void RunAllTests()
        {
            Debug.Log("[StatDeltaTests] ================== Starting Stat Delta Tests ==================");

            Character character = FindTestCharacter();
            if (character == null)
            {
                Debug.Log("[StatDeltaTests] No alive character found - skipping tests");
                return;
            }

            string uid = character.UID.Value;
            string sourceId = "OutwardEnemiesLevels_Test";

            TestApplyAndUpsert(uid, character, sourceId);
            TestRemove(uid, character, sourceId);
            TestNegativeDelta(uid, character, sourceId);
            TestMaxHealthFloor(uid, character, sourceId);
            TestElementalDeltas(uid, character, sourceId);

            Debug.Log("[StatDeltaTests] ================== Stat Delta Tests Complete ==================");
        }

        private static Character FindTestCharacter()
        {
            CharacterAI[] aiArray = UnityEngine.Object.FindObjectsOfType<CharacterAI>();
            foreach (var ai in aiArray)
            {
                if (ai.Character != null && ai.Character.Alive && ai.Character.Stats != null)
                    return ai.Character;
            }
            return null;
        }

        private static void TestApplyAndUpsert(string uid, Character character, string sourceId)
        {
            Debug.Log("[StatDeltaTests] ----- Apply/Upsert -----");
            BalancingTestValidator.StoreOriginalStat(character, EnemyBalanceStatType.ImpactResistance);
            float original = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.ImpactResistance);

            PublishApply(uid, sourceId, new Dictionary<string, float> { { "ImpactResistance", 10f } }, ValueModifierType.Add);
            float afterApply = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.ImpactResistance);
            bool applied = Mathf.Abs(afterApply - (original + 10f)) < 0.01f;
            Debug.Log($"[StatDeltaTests] Apply delta: {(applied ? "PASS" : "FAIL")} (orig={original}, after={afterApply})");

            // upsert same key/source - should replace, not accumulate
            PublishApply(uid, sourceId, new Dictionary<string, float> { { "ImpactResistance", 20f } }, ValueModifierType.Add);
            float afterUpsert = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.ImpactResistance);
            bool upserted = Mathf.Abs(afterUpsert - (original + 20f)) < 0.01f;
            Debug.Log($"[StatDeltaTests] Upsert no-accumulate: {(upserted ? "PASS" : "FAIL")} (orig={original}, afterUpsert={afterUpsert})");

            PublishRemove(uid, sourceId);
            BalancingTestValidator.RestoreOriginalStats(character);
        }

        private static void TestRemove(string uid, Character character, string sourceId)
        {
            Debug.Log("[StatDeltaTests] ----- Remove -----");
            BalancingTestValidator.StoreOriginalStat(character, EnemyBalanceStatType.ImpactResistance);
            float original = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.ImpactResistance);

            PublishApply(uid, sourceId, new Dictionary<string, float> { { "ImpactResistance", 15f } }, ValueModifierType.Add);
            PublishRemove(uid, sourceId);
            float afterRemove = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.ImpactResistance);
            bool restored = Mathf.Abs(afterRemove - original) < 0.01f;
            Debug.Log($"[StatDeltaTests] Remove restores baseline: {(restored ? "PASS" : "FAIL")} (orig={original}, afterRemove={afterRemove})");

            // idempotent remove
            PublishRemove(uid, sourceId);
            float afterSecondRemove = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.ImpactResistance);
            bool idempotent = Mathf.Abs(afterSecondRemove - original) < 0.01f;
            Debug.Log($"[StatDeltaTests] Remove idempotent: {(idempotent ? "PASS" : "FAIL")} (orig={original}, afterSecond={afterSecondRemove})");

            BalancingTestValidator.RestoreOriginalStats(character);
        }

        private static void TestNegativeDelta(string uid, Character character, string sourceId)
        {
            Debug.Log("[StatDeltaTests] ----- Negative Delta (penalty) -----");
            BalancingTestValidator.StoreOriginalStat(character, EnemyBalanceStatType.ImpactResistance);
            float original = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.ImpactResistance);

            PublishApply(uid, sourceId, new Dictionary<string, float> { { "ImpactResistance", -5f } }, ValueModifierType.Add);
            float after = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.ImpactResistance);
            bool pass = Mathf.Abs(after - (original - 5f)) < 0.01f;
            Debug.Log($"[StatDeltaTests] Negative delta applied: {(pass ? "PASS" : "FAIL")} (orig={original}, after={after})");

            PublishRemove(uid, sourceId);
            BalancingTestValidator.RestoreOriginalStats(character);
        }

        private static void TestMaxHealthFloor(string uid, Character character, string sourceId)
        {
            Debug.Log("[StatDeltaTests] ----- MaxHealth Flat Floor -----");
            BalancingTestValidator.StoreOriginalStat(character, EnemyBalanceStatType.MaxHealth);
            float original = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.MaxHealth);

            var payload = new EventPayload
            {
                ["enemyUid"] = uid,
                ["sourceId"] = sourceId,
                ["modifierType"] = ValueModifierType.Add,
                ["maxHealth"] = -99999f,
                ["maxHealthFlatFloor"] = 25f
            };
            EventBus.Publish(OutwardEnemiesBalancer.EVENTS_LISTENER_GUID, EventBusSubscriber.Event_ApplyStatDeltas, payload);

            float after = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.MaxHealth);
            bool pass = after >= 25f;
            Debug.Log($"[StatDeltaTests] MaxHealth floor respected: {(pass ? "PASS" : "FAIL")} (orig={original}, after={after})");

            PublishRemove(uid, sourceId);
            BalancingTestValidator.RestoreOriginalStats(character);
        }

        private static void TestElementalDeltas(string uid, Character character, string sourceId)
        {
            Debug.Log("[StatDeltaTests] ----- Elemental Deltas (name/index) -----");
            BalancingTestValidator.StoreOriginalStat(character, EnemyBalanceStatType.FireDamage);
            BalancingTestValidator.StoreOriginalStat(character, EnemyBalanceStatType.PhysicalProtection);
            BalancingTestValidator.StoreOriginalStat(character, EnemyBalanceStatType.ElectricResistance);

            float fireOrig = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.FireDamage);
            float physProtOrig = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.PhysicalProtection);
            float elecResOrig = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.ElectricResistance);

            var payload = new EventPayload
            {
                ["enemyUid"] = uid,
                ["sourceId"] = sourceId,
                ["modifierType"] = ValueModifierType.Add,
                ["damageDeltas"] = new Dictionary<string, float> { { "Fire", 7f } },
                ["protectionDeltas"] = new Dictionary<string, float> { { "0", 3f } }, // Physical
                ["resistanceDeltas"] = new Dictionary<string, float> { { "Electric", -2f } }
            };
            EventBus.Publish(OutwardEnemiesBalancer.EVENTS_LISTENER_GUID, EventBusSubscriber.Event_ApplyStatDeltas, payload);

            float fireAfter = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.FireDamage);
            float physProtAfter = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.PhysicalProtection);
            float elecResAfter = BalancingTestValidator.GetStatValue(character, EnemyBalanceStatType.ElectricResistance);

            Debug.Log($"[StatDeltaTests] Fire damage by name: {(Mathf.Abs(fireAfter - (fireOrig + 7f)) < 0.01f ? "PASS" : "FAIL")} ({fireOrig}->{fireAfter})");
            Debug.Log($"[StatDeltaTests] Physical protection by index: {(Mathf.Abs(physProtAfter - (physProtOrig + 3f)) < 0.01f ? "PASS" : "FAIL")} ({physProtOrig}->{physProtAfter})");
            Debug.Log($"[StatDeltaTests] Electric resistance negative: {(Mathf.Abs(elecResAfter - (elecResOrig - 2f)) < 0.01f ? "PASS" : "FAIL")} ({elecResOrig}->{elecResAfter})");

            PublishRemove(uid, sourceId);
            BalancingTestValidator.RestoreOriginalStats(character);
        }

        private static void PublishApply(string uid, string sourceId, Dictionary<string, float> statDeltas, ValueModifierType modifierType)
        {
            var payload = new EventPayload
            {
                ["enemyUid"] = uid,
                ["sourceId"] = sourceId,
                ["modifierType"] = modifierType,
                ["statDeltas"] = statDeltas
            };
            EventBus.Publish(OutwardEnemiesBalancer.EVENTS_LISTENER_GUID, EventBusSubscriber.Event_ApplyStatDeltas, payload);
        }

        private static void PublishRemove(string uid, string sourceId)
        {
            var payload = new EventPayload
            {
                ["enemyUid"] = uid,
                ["sourceId"] = sourceId
            };
            EventBus.Publish(OutwardEnemiesBalancer.EVENTS_LISTENER_GUID, EventBusSubscriber.Event_RemoveStatDeltas, payload);
        }
    }
}
#endif
