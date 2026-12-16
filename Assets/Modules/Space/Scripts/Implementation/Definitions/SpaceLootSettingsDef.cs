using Modules.Definitions.Scripts.Defs;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Single record for looting a wreck or container.
    /// <see cref="LootMeters"/> is the surface gap at which the loot command opens the hold.
    /// Farther than that, the same command uses ordinary approach to contact.
    /// </summary>
    public sealed class SpaceLootSettingsDef : AbstractDefinition
    {
        public float LootMeters;

        public bool IsUsable()
        {
            return !float.IsNaN(LootMeters) && !float.IsInfinity(LootMeters) && LootMeters > 0f;
        }
    }
}
