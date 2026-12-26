using EntityFinder.Core;
using OutwardEnemiesBalancer.Utility.Data;
using OutwardEnemiesBalancer.Utility.Enums;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OutwardEnemiesBalancer.Targeting.Data
{
    /// <summary>
    /// Generic dataset adapter that converts balancer EnemyIdentificationGroupData maps into EntityFinder identity groups.
    /// </summary>
    public sealed class EnemyIdentityDataSet<TEnum> : IEnemyIdentityDataSet where TEnum : Enum
    {
        private readonly IReadOnlyList<EnemyIdentityGroup> _groups;

        public EnemyIdentityDataSet(string category, bool registerAsBossAggregate, Dictionary<TEnum, EnemyIdentificationGroupData> source)
        {
            Category = category ?? string.Empty;
            RegisterAsBossAggregate = registerAsBossAggregate;
            _groups = (source ?? new Dictionary<TEnum, EnemyIdentificationGroupData>())
                .Values
                .Where(g => g != null)
                .Select(g => g.ToEnemyIdentityGroup())
                .Where(g => g != null)
                .ToList();
        }

        public string Category { get; }
        public bool RegisterAsBossAggregate { get; }
        public IEnumerable<EnemyIdentityGroup> Groups => _groups;
    }

    /// <summary>
    /// Default Outward enemy identity datasets used by this mod.
    /// Data only: no matching logic.
    /// </summary>
    public static class OutwardEnemyIdentityDataSets
    {
        public static IEnemyIdentityDataSet StoryBosses() =>
            new EnemyIdentityDataSet<StoryBosseses>(EnemyCategories.StoryBoss, registerAsBossAggregate: true, StoryBossesHelper.Enemies);

        public static IEnemyIdentityDataSet UniqueArenaBosses() =>
            new EnemyIdentityDataSet<UniqueArenaBosses>(EnemyCategories.UniqueArenaBoss, registerAsBossAggregate: true, UniqueArenaBossesHelper.Enemies);

        public static IEnemyIdentityDataSet BossPawns() =>
            new EnemyIdentityDataSet<BossPawns>(EnemyCategories.BossPawn, registerAsBossAggregate: true, BossPawnsHelper.Enemies);

        public static IEnemyIdentityDataSet UniqueEnemies() =>
            new EnemyIdentityDataSet<Utility.Enums.UniqueEnemies>(EnemyCategories.UniqueEnemy, registerAsBossAggregate: false, UniqueEnemiesHelper.Enemies);

        public static IEnumerable<IEnemyIdentityDataSet> CreateDefault()
        {
            yield return StoryBosses();
            yield return UniqueArenaBosses();
            yield return BossPawns();
            yield return UniqueEnemies();
        }
    }
}
