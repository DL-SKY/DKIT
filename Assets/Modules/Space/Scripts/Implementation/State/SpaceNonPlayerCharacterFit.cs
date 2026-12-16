using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;

namespace Modules.Space.Scripts.Implementation.State
{
    /// <summary>
    /// Builds a temporary ship from a non-player character so <see cref="SpaceFittedStats"/> can resolve it.
    /// Nothing here is written to the profile.
    /// </summary>
    public static class SpaceNonPlayerCharacterFit
    {
        public static bool TryResolve(SpaceDefinitionsManager definitions, SpaceNonPlayerCharacterDef nonPlayer, out SpacePlayerShipState ship, out SpaceFittedStats stats)
        {
            ship = null;
            stats = null;
            if (definitions == null || nonPlayer == null || !nonPlayer.IsUsable(definitions))
                return false;

            if (!definitions.TryGetHull(nonPlayer.HullId, out var hull) || hull == null)
                return false;

            ship = new SpacePlayerShipState
            {
                Id = nonPlayer.Id,
                HullId = nonPlayer.HullId,
                Slots = new List<SpacePlayerShipSlot>()
            };

            var slots = hull.Slots;
            var slotCount = slots != null ? slots.Count : 0;
            var modules = nonPlayer.ModuleIds;
            for (var i = 0; i < slotCount; i++)
            {
                var moduleId = modules != null && i < modules.Count ? modules[i] : null;
                ship.Slots.Add(new SpacePlayerShipSlot
                {
                    ModuleId = string.IsNullOrWhiteSpace(moduleId) ? null : moduleId
                });
            }

            var profile = new SpaceProfile();
            if (nonPlayer.Skills != null)
            {
                for (var i = 0; i < nonPlayer.Skills.Count; i++)
                {
                    var skill = nonPlayer.Skills[i];
                    if (skill == null)
                        continue;

                    profile.Skills.Add(new SpaceSkillState
                    {
                        SkillId = skill.SkillId,
                        Level = skill.Level
                    });
                }
            }

            stats = SpaceFittedStats.Build(definitions, profile, ship, nonPlayer.PerkIds);
            return stats != null;
        }
    }
}
