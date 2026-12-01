using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// One charge. The file name is the id.
    /// <see cref="SizeType"/> is the chamber size a weapon accepts.
    /// <see cref="TargetSizeMilli"/> scales damage by the target hull's size after layer modifiers.
    /// A target size with no row contributes multiplier 0.
    /// </summary>
    public sealed class SpaceAmmoDef : AbstractDefinition
    {
        public string Name;
        public string Description;
        public SpaceAmmoType AmmoType;
        public SpaceSizeType SizeType;
        public List<SpaceAmmoTargetSize> TargetSizeMilli;
        public List<SpaceDamageAmount> DamageTypes;
    }
}
