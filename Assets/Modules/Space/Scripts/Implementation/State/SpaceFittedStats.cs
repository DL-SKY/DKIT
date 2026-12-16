using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;

namespace Modules.Space.Scripts.Implementation.State
{
    /// <summary>
    /// One fitted weapon. Range and rate keep their own base from the socket size row.
    /// Damage stays at zero until the charge formula is applied. The sheet does not roll a critical hit.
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
    /// Flight reads speed, inertia, and maneuverability from here. Combat spawn reads shield, hull, weapon range, and weapon rate.
    /// </summary>
    public sealed class SpaceFittedStats
    {
        public SpaceStatScale EngineSpeed;
        public SpaceStatScale Inertia;
        public SpaceStatScale Maneuverability;
        public SpaceStatScale Shield;
        public SpaceStatScale ShieldRechargeDelay;
        public SpaceStatScale ShieldRechargeRate;
        public SpaceStatScale HullStrength;
        public SpaceStatScale CargoCells;
        public List<SpaceFittedWeapon> Weapons = new List<SpaceFittedWeapon>();

        public static SpaceFittedStats Build(SpaceDefinitionsManager definitions, SpaceProfile profile, SpacePlayerShipState ship)
        {
            return Build(definitions, profile, ship, null);
        }

        public static SpaceFittedStats Build(SpaceDefinitionsManager definitions, SpaceProfile profile, SpacePlayerShipState ship, IReadOnlyList<string> extraPerkIds)
        {
            var stats = new SpaceFittedStats();
            if (definitions == null || ship == null)
                return stats;

            definitions.TryGetHull(ship.HullId, out var hull);
            var perks = ReadPerks(definitions, profile, ship, hull, extraPerkIds);
            TryEngineRow(definitions, ship, out var engineRow);

            var speedBase = engineRow != null ? engineRow.MaxSpeedMetersPerSecond : 0f;
            var inertiaBase = engineRow != null ? engineRow.InertiaSeconds : 0f;
            var turnBase = hull != null ? hull.ManeuverabilityDegreesPerSecond : 0f;

            stats.EngineSpeed = Scale(perks, SpacePerkStat.EngineSpeed, speedBase);
            stats.Inertia = Scale(perks, SpacePerkStat.Inertia, inertiaBase);
            stats.Maneuverability = Scale(perks, SpacePerkStat.Maneuverability, turnBase);
            if (TryShield(definitions, ship, out var shield))
            {
                stats.Shield = Scale(perks, SpacePerkStat.Shield, shield.ShieldPoints).NonNegative();
                stats.ShieldRechargeDelay = Scale(perks, SpacePerkStat.ShieldRechargeDelay, shield.RechargeDelayMs).NonNegative();
                stats.ShieldRechargeRate = Scale(perks, SpacePerkStat.ShieldRechargeRate, shield.RechargePointsPerSecond).NonNegative();
            }
            stats.HullStrength = Scale(perks, SpacePerkStat.HullStrength, HullStrengthOf(hull));
            stats.CargoCells = Scale(perks, SpacePerkStat.CargoCells, CargoCellsOf(hull));
            stats.Weapons = ReadWeapons(definitions, ship, perks);
            return stats;
        }

        private static SpaceStatScale Scale(IReadOnlyList<SpacePerkDef> perks, SpacePerkStat stat, float baseValue)
        {
            return SpacePerkMath.Scale(baseValue, SpacePerkMath.CombineAbsolute(perks, stat), SpacePerkMath.CombineMilli(perks, stat));
        }

        private static List<SpacePerkDef> ReadPerks(SpaceDefinitionsManager definitions, SpaceProfile profile, SpacePlayerShipState ship, SpaceHullDef hull, IReadOnlyList<string> extraPerkIds)
        {
            var perks = new List<SpacePerkDef>();
            AddPerkIds(definitions, perks, hull != null ? hull.PerkIds : null);
            AddSkillPerks(definitions, profile, perks);
            AddModulePerks(definitions, ship, perks);
            AddPerkIds(definitions, perks, extraPerkIds);
            return perks;
        }

        private static void AddSkillPerks(SpaceDefinitionsManager definitions, SpaceProfile profile, List<SpacePerkDef> perks)
        {
            var skills = profile != null ? profile.Skills : null;
            if (skills == null)
                return;

            for (var i = 0; i < skills.Count; i++)
            {
                var state = skills[i];
                if (state == null || state.Level <= 0 || !definitions.TryGetSkill(state.SkillId, out var skill) || skill == null || skill.Disabled)
                    continue;

                var levels = skill.Levels;
                if (levels == null)
                    continue;

                var reached = state.Level < levels.Count ? state.Level : levels.Count;
                for (var levelIndex = 0; levelIndex < reached; levelIndex++)
                {
                    var level = levels[levelIndex];
                    if (level != null)
                        AddPerkIds(definitions, perks, level.PerkIds);
                }
            }
        }

        private static void AddModulePerks(SpaceDefinitionsManager definitions, SpacePlayerShipState ship, List<SpacePerkDef> perks)
        {
            var slots = ship != null ? ship.Slots : null;
            if (slots == null)
                return;

            for (var i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot == null || string.IsNullOrEmpty(slot.ModuleId))
                    continue;

                if (!SpaceProfile.TryDefinedSlot(definitions, ship, i, out var defined) || defined == null)
                    continue;

                if (!definitions.TryGetModule(slot.ModuleId, out var module) || module == null)
                    continue;

                if (!SpaceSlotTypes.Allows(defined.SlotTypes, module.SlotType) || !module.AllowsSlotSize(defined.SizeType))
                    continue;

                AddPerkIds(definitions, perks, module.PerkIds);
            }
        }

        private static void AddPerkIds(SpaceDefinitionsManager definitions, List<SpacePerkDef> perks, IReadOnlyList<string> ids)
        {
            if (ids == null)
                return;

            for (var i = 0; i < ids.Count; i++)
            {
                if (definitions.TryGetPerk(ids[i], out var perk) && perk != null)
                    perks.Add(perk);
            }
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

                if (!SpaceProfile.TryDefinedSlot(definitions, ship, i, out var defined))
                    continue;

                if (!SpaceSlotTypes.Allows(defined.SlotTypes, SpaceSlotType.Engine))
                    continue;

                if (!definitions.TryGetModule(slot.ModuleId, out var module) || module == null || module.SlotType != SpaceSlotType.Engine)
                    continue;

                if (!module.AllowsSlotSize(defined.SizeType) || !module.TryGetSizeParameters(defined.SizeType, out row) || row == null)
                    continue;

                return true;
            }

            row = null;
            return false;
        }

        private static float NonNegative(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
                return 0f;

            return value;
        }

        private static float CargoCellsOf(SpaceHullDef hull)
        {
            if (hull == null || hull.CargoCells <= 0)
                return 0f;

            return hull.CargoCells;
        }

        private static float HullStrengthOf(SpaceHullDef hull)
        {
            if (hull == null || float.IsNaN(hull.HullStrength) || float.IsInfinity(hull.HullStrength) || hull.HullStrength <= 0f)
                return 0f;

            return hull.HullStrength;
        }

        private static bool TryShield(SpaceDefinitionsManager definitions, SpacePlayerShipState ship, out SpaceModuleDef module)
        {
            module = null;
            var slots = ship != null ? ship.Slots : null;
            if (slots == null)
                return false;

            for (var i = 0; i < slots.Count; i++)
            {
                var fitted = Fitted(definitions, ship, i, SpaceSlotType.Shield);
                if (fitted == null)
                    continue;

                module = fitted;
                return true;
            }

            return false;
        }

        private static List<SpaceFittedWeapon> ReadWeapons(SpaceDefinitionsManager definitions, SpacePlayerShipState ship, IReadOnlyList<SpacePerkDef> perks)
        {
            var weapons = new List<SpaceFittedWeapon>();
            var slots = ship.Slots;
            if (slots == null)
                return weapons;

            for (var i = 0; i < slots.Count; i++)
            {
                var module = Fitted(definitions, ship, i, SpaceSlotType.Weapon);
                if (module == null)
                    continue;

                float range = 0f;
                float rate = 0f;
                if (SpaceProfile.TryDefinedSlot(definitions, ship, i, out var defined)
                    && defined != null
                    && module.TryGetSizeParameters(defined.SizeType, out var row)
                    && row != null)
                {
                    range = NonNegative(row.RangeMeters);
                    rate = row.ShotsPerSecond();
                }

                weapons.Add(new SpaceFittedWeapon
                {
                    SlotIndex = i,
                    ModuleId = module.Id,
                    Damage = Scale(perks, SpacePerkStat.WeaponDamage, 0f),
                    Range = Scale(perks, SpacePerkStat.WeaponRange, range),
                    Rate = Scale(perks, SpacePerkStat.WeaponRate, rate)
                });
            }

            return weapons;
        }

        private static SpaceModuleDef Fitted(SpaceDefinitionsManager definitions, SpacePlayerShipState ship, int slotIndex, SpaceSlotType slotType)
        {
            var slots = ship != null ? ship.Slots : null;
            if (slots == null || slotIndex < 0 || slotIndex >= slots.Count)
                return null;

            var slot = slots[slotIndex];
            if (slot == null || string.IsNullOrEmpty(slot.ModuleId))
                return null;

            if (!SpaceProfile.TryDefinedSlot(definitions, ship, slotIndex, out var defined))
                return null;

            if (!SpaceSlotTypes.Allows(defined.SlotTypes, slotType))
                return null;

            if (!definitions.TryGetModule(slot.ModuleId, out var module) || module == null || module.SlotType != slotType)
                return null;

            if (!module.AllowsSlotSize(defined.SizeType))
                return null;

            return module;
        }

        public static bool TryAttackGap(SpaceDefinitionsManager definitions, SpacePlayerShipState ship, out float gap)
        {
            gap = 0f;
            var slots = ship != null ? ship.Slots : null;
            if (slots == null)
                return false;

            var found = false;
            for (var i = 0; i < slots.Count; i++)
            {
                var module = Fitted(definitions, ship, i, SpaceSlotType.Weapon);
                if (module == null)
                    continue;

                var range = 0f;
                if (SpaceProfile.TryDefinedSlot(definitions, ship, i, out var defined)
                    && defined != null
                    && module.TryGetSizeParameters(defined.SizeType, out var row)
                    && row != null)
                    range = row.RangeMeters;

                if (float.IsNaN(range) || float.IsInfinity(range) || range < 0f)
                    range = 0f;

                if (!found || range < gap)
                    gap = range;

                found = true;
            }

            return found;
        }
    }
}
