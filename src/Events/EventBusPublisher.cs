using OutwardModsCommunicator.EventBus;
using System;
using System.Collections.Generic;

namespace OutwardEnemiesBalancer.Events
{
    public static class EventBusPublisher
    {
        public const string Event_BalanceRuleAppended = "BalanceRuleAppended";
        public const string Event_BalanceRuleRemoved = "BalanceRuleRemoved";
        public const string Event_FactionRuleAppended = "FactionRuleAppended";
        public const string Event_FactionRuleRemoved = "FactionRuleRemoved";
        public const string Event_StatDeltasApplied = "StatDeltasApplied";
        public const string Event_StatDeltasRemoved = "StatDeltasRemoved";
        public const string Event_StatDeltasApplyFailed = "StatDeltasApplyFailed";

        public static void SendAppendBalancingRule(string ruleId)
        {
            EventPayload payload = new EventPayload();
            payload.Set("balanceRuleId", ruleId);
            EventBus.Publish(OutwardEnemiesBalancer.GUID, Event_BalanceRuleAppended, payload);
        }

        public static void SendRemoveBalancingRule(string ruleId)
        {
            EventPayload payload = new EventPayload();
            payload.Set("balanceRuleId", ruleId);
            EventBus.Publish(OutwardEnemiesBalancer.GUID, Event_BalanceRuleRemoved, payload);
        }

        public static void SendAppendFactionRule(string ruleId)
        {
            EventPayload payload = new EventPayload();
            payload.Set("factionRuleId", ruleId);
            EventBus.Publish(OutwardEnemiesBalancer.GUID, Event_FactionRuleAppended, payload);
        }

        public static void SendRemoveFactionRule(string ruleId)
        {
            EventPayload payload = new EventPayload();
            payload.Set("factionRuleId", ruleId);
            EventBus.Publish(OutwardEnemiesBalancer.GUID, Event_FactionRuleRemoved, payload);
        }

        public static void SendStatDeltasResult(string eventName, string enemyUid, string sourceId, string scene, int? level, string elementType, bool success, string message, Dictionary<string, float> values)
        {
            EventPayload payload = new EventPayload();
            payload.Set("enemyUid", enemyUid);
            payload.Set("sourceId", sourceId);
            payload.Set("scene", scene);
            payload.Set("level", level);
            payload.Set("elementType", elementType);
            payload.Set("success", success);
            payload.Set("message", message);
            if (values != null)
                payload.Set("appliedValues", values);

            EventBus.Publish(OutwardEnemiesBalancer.GUID, eventName, payload);
        }

#if DEBUG
        public static void PublishTests()
        {
            Tests.BalancingTestRunner.RunAllTests();
            Tests.FactionTestRunner.RunAllTests();
            Tests.EnumStringTestRunner.RunAllTests();
            Tests.StatDeltaTestRunner.RunAllTests();
        }
#endif
    }
}
