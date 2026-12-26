using EntityFinder.Core;
using System.Collections.Generic;

namespace OutwardEnemiesBalancer.Targeting.Data
{
    /// <summary>
    /// Data-only contract for a named enemy identity dataset.
    /// Separates "which enemies exist" (data) from "how matching/registry works" (logic).
    /// </summary>
    public interface IEnemyIdentityDataSet
    {
        string Category { get; }
        bool RegisterAsBossAggregate { get; }
        IEnumerable<EnemyIdentityGroup> Groups { get; }
    }
}
