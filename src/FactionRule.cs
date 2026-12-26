using OutwardEnemiesBalancer.Targeting;
using OutwardEnemiesBalancer.Utility.Helpers.Static;
using EntityFinder.Core;
using EntityFinder.Core.Abstractions;
using System.Collections.Generic;

namespace OutwardEnemiesBalancer
{
    public class FactionRule
    {
        public EnemyTargetRule Target { get; } = new EnemyTargetRule();

        /// <summary>
        /// The faction to apply to matched characters.
        /// </summary>
        public Character.Factions newFaction;

        public FactionRule(string id = null)
        {
            Target.Id = string.IsNullOrEmpty(id) ? UID.Generate().Value : id;
            Target.ExceptNames = new List<string>();
            Target.ExceptIds = new List<string>();
        }

        public string id
        {
            get => Target.Id;
            set => Target.Id = value;
        }

        public string enemyID
        {
            get => Target.EnemyID;
            set => Target.EnemyID = value;
        }

        public string enemyName
        {
            get => Target.EnemyName;
            set => Target.EnemyName = value ?? string.Empty;
        }

        public AreaFamily areaFamily
        {
            get => AreaFamiliesHelpers.GetAreaFamilyByName(Target.AreaFamilyName);
            set => Target.AreaFamilyName = value?.FamilyName;
        }

        public AreaManager.AreaEnum? area
        {
            get => Target.AreaId.HasValue ? (AreaManager.AreaEnum)Target.AreaId.Value : null;
            set
            {
                Target.AreaId = value.HasValue ? (int)value.Value : null;
                Target.AreaName = value.HasValue ? value.Value.ToString() : null;
            }
        }

        /// <summary>
        /// Faction filter used for matching (who to target).
        /// </summary>
        public Character.Factions? targetFaction
        {
            get => Target.FactionIndex.HasValue ? (Character.Factions)Target.FactionIndex.Value : null;
            set
            {
                Target.FactionIndex = value.HasValue ? (int)value.Value : null;
                Target.FactionName = value.HasValue ? value.Value.ToString() : null;
            }
        }

        public bool isBoss
        {
            get => Target.IsBoss;
            set => Target.IsBoss = value;
        }

        public bool isBossPawn
        {
            get => Target.IsBossPawn;
            set => Target.IsBossPawn = value;
        }

        public bool isStoryBoss
        {
            get => Target.IsStoryBoss;
            set => Target.IsStoryBoss = value;
        }

        public bool isUniqueArenaBoss
        {
            get => Target.IsUniqueArenaBoss;
            set => Target.IsUniqueArenaBoss = value;
        }

        public bool isUniqueEnemy
        {
            get => Target.IsUniqueEnemy;
            set => Target.IsUniqueEnemy = value;
        }

        public List<string> exceptNames
        {
            get => Target.ExceptNames;
            set => Target.ExceptNames = value;
        }

        public List<string> exceptIds
        {
            get => Target.ExceptIds;
            set => Target.ExceptIds = value;
        }

        public bool Matches(Character character)
        {
            return EnemyTargetingService.Instance.Matches(character, Target);
        }
    }
}

