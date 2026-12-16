using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// One non-player character that can appear in a sector. The file name is the id.
    /// Hull, fitted modules, extra perks, and skill levels resolve through the same fitted-stat pass as a hangar ship.
    /// </summary>
    public sealed class SpaceNonPlayerCharacterDef : AbstractDefinition
    {
        public string HullId;
        public List<string> ModuleIds;
        public List<string> PerkIds;
        public List<SpaceNonPlayerCharacterSkill> Skills;
        public SpaceRelation Relation;

        public bool IsUsable(SpaceDefinitionsManager definitions)
        {
            if (definitions == null || !definitions.TryGetHull(HullId, out var hull) || hull == null)
                return false;

            if (!ModulesFit(definitions, hull))
                return false;

            if (!PerksFit(definitions))
                return false;

            return SkillsFit(definitions);
        }

        private bool ModulesFit(SpaceDefinitionsManager definitions, SpaceHullDef hull)
        {
            if (ModuleIds == null || ModuleIds.Count == 0)
                return true;

            var slots = hull.Slots;
            var slotCount = slots != null ? slots.Count : 0;
            for (var i = 0; i < ModuleIds.Count; i++)
            {
                var moduleId = ModuleIds[i];
                if (string.IsNullOrWhiteSpace(moduleId))
                    continue;

                if (i >= slotCount || slots[i] == null)
                    return false;

                if (!definitions.TryGetModule(moduleId, out var module) || module == null)
                    return false;

                if (!SpaceSlotTypes.Allows(slots[i].SlotTypes, module.SlotType) || !module.AllowsSlotSize(slots[i].SizeType))
                    return false;
            }

            return true;
        }

        private bool PerksFit(SpaceDefinitionsManager definitions)
        {
            if (PerkIds == null || PerkIds.Count == 0)
                return true;

            for (var i = 0; i < PerkIds.Count; i++)
            {
                var perkId = PerkIds[i];
                if (string.IsNullOrWhiteSpace(perkId) || !definitions.TryGetPerk(perkId, out var perk) || perk == null)
                    return false;
            }

            return true;
        }

        private bool SkillsFit(SpaceDefinitionsManager definitions)
        {
            if (Skills == null || Skills.Count == 0)
                return true;

            for (var i = 0; i < Skills.Count; i++)
            {
                var skill = Skills[i];
                if (skill == null || string.IsNullOrWhiteSpace(skill.SkillId))
                    return false;

                if (!definitions.TryGetSkill(skill.SkillId, out var def) || def == null)
                    return false;

                var max = def.Levels != null ? def.Levels.Count : 0;
                if (skill.Level < 0 || skill.Level > max)
                    return false;
            }

            return true;
        }
    }

    /// <summary>
    /// One skill level on a non-player character. Level 0 grants no perks. Disabled skills still count as present and add nothing.
    /// </summary>
    public sealed class SpaceNonPlayerCharacterSkill
    {
        public string SkillId;
        public int Level;
    }
}
