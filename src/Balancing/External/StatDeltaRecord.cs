using OutwardEnemiesBalancer.Balancing;

namespace OutwardEnemiesBalancer.Balancing.External
{
    public sealed class StatDeltaRecord
    {
        public string EnemyUid { get; set; }
        public string SourceId { get; set; }
        public string StatKey { get; set; }
        public EnemyBalanceStatType StatType { get; set; }
        public ValueModifierType ModifierType { get; set; }
        public float Value { get; set; }
        public float? MinClamp { get; set; }
        public float? MaxClamp { get; set; }
        public float? MaxHealthFlatFloor { get; set; }
        public int? Level { get; set; }
        public string ElementType { get; set; }
        public string Scene { get; set; }
    }
}
