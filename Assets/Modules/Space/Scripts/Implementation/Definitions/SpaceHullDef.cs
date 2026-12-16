using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    public sealed class SpaceHullDef : AbstractDefinition
    {
        public string Name;
        public string Description;
        public List<SpaceHullSlotDef> Slots;
        public List<string> CommandIds;

        /// <summary>
        /// Optional perk def ids. Empty or missing means the hull has no perks.
        /// </summary>
        public List<string> PerkIds;
        public string VisualResourcesPath;

        /// <summary>
        /// Resources path of this hull's wreck prefab. Empty means a destroyed copy of this hull is not replaced.
        /// </summary>
        public string Wreck;
        public string IconResourcesPath;
        public float CameraDistance;
        public float Radius;
        public float ManeuverabilityDegreesPerSecond;

        /// <summary>
        /// Hull hit points. Perks scale this number. Flight copies the scaled value into the hull pool at spawn.
        /// </summary>
        public float HullStrength;

        /// <summary>
        /// Incoming damage modifiers for the hull layer. Empty or missing leaves every damage type neutral.
        /// </summary>
        public List<SpaceDamageModifier> DamageModifiers;

        /// <summary>
        /// How many cargo cells this hull has. Each occupied cell is one stack in the profile.
        /// </summary>
        public int CargoCells;
        public SpaceSizeType SizeType;

        public bool HasFlightRates()
        {
            return IsFinite(Radius)
                && IsFinite(ManeuverabilityDegreesPerSecond)
                && Radius >= 0f
                && ManeuverabilityDegreesPerSecond > 0f;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
