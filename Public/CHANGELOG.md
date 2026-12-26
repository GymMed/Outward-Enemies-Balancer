## Changelog

### Release 0.1.0 Version

-   Added EntityFinder as a dependency and moved reusable enemy targeting/matching logic to the shared library (logic separated from enemy data sets).
-   Added external UID-targeted stat delta API for other mods via Mods Communicator: `ApplyStatDeltas` and `RemoveStatDeltas` (no scene-wide scan; applies/removes by specific enemy UID).
-   Stat deltas are source-tagged and idempotent (`enemyUid + sourceId + statKey` upsert): reapplying replaces previous value (no accumulation), and remove only affects that source's records (optional `statKeys`).
-   Delta support includes signed values (penalties), `Add`/`Scale`/`Direct` modifier types, `maxHealthFlatFloor`, min/max clamps, generic `statDeltas`, convenience stat fields, and elemental damage/protection/resistance deltas by name or index (`Physical/Ethereal/Decay/Electric/Frost/Fire` or `0-5`).
-   Added result events for integration/debugging: `StatDeltasApplied`, `StatDeltasRemoved`, `StatDeltasApplyFailed` (includes success/message/applied values and echoes caller context metadata like `scene`/`level`/`elementType`).
-   `modifierType` can be passed as a string (`"Scale"`, `"Add"`, `"Direct"`) in Mods Communicator payloads, so callers do not need to reference the balancer enum DLL type.

### Release 0.0.1 Version

-   Initial release.
