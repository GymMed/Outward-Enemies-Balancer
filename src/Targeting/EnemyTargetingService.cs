using EntityFinder.Core;
using EntityFinder.Core.Abstractions;
using OutwardEnemiesBalancer.Targeting.Data;
using System.Collections.Generic;

namespace OutwardEnemiesBalancer.Targeting
{
    /// <summary>
    /// Balancer-side composition root for EntityFinder.
    /// Owns the registry, resolvers and matcher used by all rule matching.
    /// Data sets (known enemy identities) are registered separately.
    /// </summary>
    public sealed class EnemyTargetingService
    {
        private static EnemyTargetingService _instance;
        private bool _initialized;

        private EnemyTargetingService()
        {
            Registry = new EnemyRegistry();
            CategoryResolver = new EnemyRegistryCategoryResolver(Registry);
            AreaFamilyResolver = new OutwardAreaFamilyResolver();
            Matcher = new EnemyMatcher(CategoryResolver, AreaFamilyResolver, EnemyMatchOptions.OlmCompatible());
        }

        public static EnemyTargetingService Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new EnemyTargetingService();
                return _instance;
            }
        }

        public EnemyRegistry Registry { get; }
        public IEnemyCategoryResolver CategoryResolver { get; }
        public IAreaFamilyResolver AreaFamilyResolver { get; }
        public EnemyMatcher Matcher { get; }

        public void Initialize()
        {
            if (_initialized)
                return;

            RegisterDefaultDataSets();
            _initialized = true;
        }

        public void RegisterDefaultDataSets()
        {
            foreach (IEnemyIdentityDataSet dataSet in OutwardEnemyIdentityDataSets.CreateDefault())
            {
                RegisterDataSet(dataSet);
            }
        }

        public void RegisterDataSet(IEnemyIdentityDataSet dataSet)
        {
            if (dataSet == null)
                return;

            foreach (EnemyIdentityGroup group in dataSet.Groups ?? new EnemyIdentityGroup[0])
            {
                if (group == null)
                    continue;

                Registry.Register(dataSet.Category, group);

                if (dataSet.RegisterAsBossAggregate)
                    Registry.Register(EnemyCategories.Boss, group);
            }
        }

        public EnemyContext BuildContext(Character character)
        {
            return EnemyContextFactory.FromCharacter(character);
        }

        public bool Matches(Character character, EnemyTargetRule rule)
        {
            if (character == null || rule == null)
                return false;

            EnemyContext context = BuildContext(character);
            return Matcher.Matches(context, rule);
        }

        /// <summary>
        /// Builds the registry key for a character using the same format as EntityFinder.
        /// </summary>
        public string GetCharacterRegistryKey(Character character)
        {
            EnemyContext context = BuildContext(character);
            return EnemyRegistry.BuildKey(context);
        }
    }
}
