using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;

namespace Modules.Space.Scripts.Implementation.State
{
    /// <summary>
    /// Builds a temporary ship from a craft record so <see cref="SpaceFittedStats"/> can resolve it.
    /// Nothing here is written to the profile.
    /// </summary>
    public static class SpaceCraftFit
    {
        public static bool TryResolve(SpaceDefinitionsManager definitions, SpaceCraftDef craft, out SpacePlayerShipState ship, out SpaceFittedStats stats)
        {
            ship = null;
            stats = null;
            if (definitions == null || craft == null || !craft.IsUsable(definitions))
                return false;

            if (!definitions.TryGetHull(craft.HullId, out var hull) || hull == null)
                return false;

            ship = new SpacePlayerShipState
            {
                Id = craft.Id,
                HullId = craft.HullId,
                Slots = new List<SpacePlayerShipSlot>()
            };

            var slots = hull.Slots;
            var slotCount = slots != null ? slots.Count : 0;
            var modules = craft.ModuleIds;
            for (var i = 0; i < slotCount; i++)
            {
                var moduleId = modules != null && i < modules.Count ? modules[i] : null;
                ship.Slots.Add(new SpacePlayerShipSlot
                {
                    ModuleId = string.IsNullOrWhiteSpace(moduleId) ? null : moduleId
                });
            }

            var profile = new SpaceProfile();
            if (craft.Skills != null)
            {
                for (var i = 0; i < craft.Skills.Count; i++)
                {
                    var skill = craft.Skills[i];
                    if (skill == null)
                        continue;

                    profile.Skills.Add(new SpaceSkillState
                    {
                        SkillId = skill.SkillId,
                        Level = skill.Level
                    });
                }
            }

            stats = SpaceFittedStats.Build(definitions, profile, ship, craft.PerkIds);
            return stats != null;
        }
    }
}
