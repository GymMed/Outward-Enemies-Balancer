using OutwardEnemiesBalancer.Utility.Helpers.Static;
using EntityFinder.Core;
using EntityFinder.Core.Abstractions;

namespace OutwardEnemiesBalancer.Targeting
{
    /// <summary>
    /// Outward-specific area-family resolver used by EnemyMatcher.
    /// Keeps AreaFamily lookup logic in the balancer (game-specific) while
    /// the matching engine stays in EntityFinder.
    /// </summary>
    public sealed class OutwardAreaFamilyResolver : IAreaFamilyResolver
    {
        public bool IsCurrentAreaInFamily(EnemyContext context, string areaFamilyName)
        {
            if (string.IsNullOrEmpty(areaFamilyName))
                return true;

            AreaFamily family = AreaFamiliesHelpers.GetAreaFamilyByName(areaFamilyName);
            if (family == null)
                return false;

            return AreaFamiliesHelpers.DoesAreaFamilyMatch(family);
        }
    }
}
