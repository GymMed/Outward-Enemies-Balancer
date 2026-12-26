using OutwardEnemiesBalancer.Utility.Data;
using EntityFinder.Core;
using EntityFinder.Core.Abstractions;
using System.Linq;

namespace OutwardEnemiesBalancer.Targeting
{
    /// <summary>
    /// Maps balancer identity data to EntityFinder identity types.
    /// Keeps existing balancer data definitions while feeding the shared registry.
    /// </summary>
    public static class EnemyIdentityMapping
    {
        public static EnemyIdentity ToEnemyIdentity(this EnemyIdentificationData data)
        {
            if (data == null)
                return null;

            return new EnemyIdentity(
                data.DisplayName,
                data.InternalName,
                data.LocKey,
                data.ID,
                data.WikiLocation,
                data.GameLocation,
                data.SceneName);
        }

        public static EnemyIdentityGroup ToEnemyIdentityGroup(this EnemyIdentificationGroupData group)
        {
            if (group == null || group.Enemies == null)
                return null;

            EnemyIdentity[] identities = group.Enemies
                .Where(e => e != null)
                .Select(e => e.ToEnemyIdentity())
                .ToArray();

            string name = identities.Length > 0 ? identities[0].DisplayName : string.Empty;
            return new EnemyIdentityGroup(name, identities);
        }
    }
}
