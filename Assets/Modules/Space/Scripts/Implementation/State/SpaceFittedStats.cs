using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;

namespace Modules.Space.Scripts.Implementation.State
{
    /// <summary>
    /// One fitted weapon. Damage, range, and rate each keep their own base. The perk milli comes from the hull.
    /// </summary>
    public sealed class SpaceFittedWeapon
    {
        public int SlotIndex;
        public string ModuleId;
        public SpaceStatScale Damage;
        public SpaceStatScale Range;
        public SpaceStatScale Rate;
    }

    /// <summary>
    /// Resolved stats of one hangar ship. Does not write the profile or the flight world.
    /// Shield, hull strength, and weapon numbers stay at zero until those def fields exist.
    /// </summary>
    public sealed class SpaceFittedStats
    {
        public SpaceStatScale EngineSpeed;
        public SpaceStatScale Inertia;
        public SpaceStatScale Maneuverability;
        public SpaceStatScale Shield;
        public SpaceStatScale HullStrength;
        public List<SpaceFittedWeapon> Weapons = new List<SpaceFittedWeapon>();

        public static SpaceFittedStats Build(SpaceDefinitionsManager definitions, SpacePlayerShipState ship)
        {
            var stats = new SpaceFittedStats();
            if (definitions == null || ship == null)
                return stats;

            definitions.TryGetHull(ship.HullId, out var hull);
            var perks = ReadPerks(definitions, hull);
            TryEngineRow(definitions, ship, out var engineRow);

            var speedBase = engineRow != null ? engineRow.MaxSpeedMetersPerSecond : 0f;
            var inertiaBase = engineRow != null ? engineRow.InertiaSeconds : 0f;
            var turnBase = hull != null ? hull.ManeuverabilityDegreesPerSecond : 0f;

            stats.EngineSpeed = Scale(perks, SpacePerkStat.EngineSpeed, speedBase);
            stats.Inertia = Scale(perks, SpacePerkStat.Inertia, inertiaBase);
            stats.Maneuverability = Scale(perks, SpacePerkStat.Maneuverability, turnBase);
            stats.Shield = Scale(perks, SpacePerkStat.Shield, SumShield(definitions, ship));
            stats.HullStrength = Scale(perks, SpacePerkStat.HullStrength, 0f);
            stats.Weapons = ReadWeapons(definitions, ship, perks);
            return stats;
        }

        private static SpaceStatScale Scale(IReadOnlyList<SpacePerkDef> perks, SpacePerkStat stat, float baseValue)
        {
            return SpacePerkMath.Scale(baseValue, SpacePerkMath.CombineMilli(perks, stat));
        }

        private static List<SpacePerkDef> ReadPerks(SpaceDefinitionsManager definitions, SpaceHullDef hull)
        {
            var perks = new List<SpacePerkDef>();
            var ids = hull != null ? hull.PerkIds : null;
            if (ids == null)
                return perks;

            for (var i = 0; i < ids.Count; i++)
            {
                if (definitions.TryGetPerk(ids[i], out var perk) && perk != null)
                    perks.Add(perk);
            }

            return perks;
        }

        private static bool TryEngineRow(SpaceDefinitionsManager definitions, SpacePlayerShipState ship, out SpaceModuleSizeParameters row)
        {
            row = null;
            var slots = ship.Slots;
            if (slots == null)
                return false;

            for (var i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot == null || string.IsNullOrEmpty(slot.ModuleId))
                    continue;

                if (!SpaceSlotTypes.Allows(slot.SlotTypes, SpaceSlotType.Engine))
                    continue;

                if (!definitions.TryGetModule(slot.ModuleId, out var module) || module == null || module.SlotType != SpaceSlotType.Engine)
                    continue;

                if (!module.AllowsSlotSize(slot.SizeType) || !module.TryGetSizeParameters(slot.SizeType, out row) || row == null)
                    continue;

                return true;
            }

            row = null;
            return false;
        }

        private static float SumShield(SpaceDefinitionsManager definitions, SpacePlayerShipState ship)
        {
            var sum = 0f;
            var slots = ship.Slots;
            if (slots == null)
                return sum;

            for (var i = 0; i < slots.Count; i++)
            {
                if (Fitted(definitions, slots[i], SpaceSlotType.Shield) == null)
                    continue;

                // Shield hit points are not on the module yet.
                sum += 0f;
            }

            return sum;
        }

        private static List<SpaceFittedWeapon> ReadWeapons(SpaceDefinitionsManager definitions, SpacePlayerShipState ship, IReadOnlyList<SpacePerkDef> perks)
        {
            var weapons = new List<SpaceFittedWeapon>();
            var slots = ship.Slots;
            if (slots == null)
                return weapons;

            for (var i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                var module = Fitted(definitions, slot, SpaceSlotType.Weapon);
                if (module == null)
                    continue;

                weapons.Add(new SpaceFittedWeapon
                {
                    SlotIndex = i,
                    ModuleId = module.Id,
                    Damage = Scale(perks, SpacePerkStat.WeaponDamage, 0f),
                    Range = Scale(perks, SpacePerkStat.WeaponRange, 0f),
                    Rate = Scale(perks, SpacePerkStat.WeaponRate, 0f)
                });
            }

            return weapons;
        }

        private static SpaceModuleDef Fitted(SpaceDefinitionsManager definitions, SpacePlayerShipSlot slot, SpaceSlotType slotType)
        {
            if (slot == null || string.IsNullOrEmpty(slot.ModuleId))
                return null;

            if (!SpaceSlotTypes.Allows(slot.SlotTypes, slotType))
                return null;

            if (!definitions.TryGetModule(slot.ModuleId, out var module) || module == null || module.SlotType != slotType)
                return null;

            if (!module.AllowsSlotSize(slot.SizeType))
                return null;

            return module;
        }
    }
}
