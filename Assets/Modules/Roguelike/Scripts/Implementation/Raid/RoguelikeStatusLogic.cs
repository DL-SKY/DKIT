using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Temporary states of the hero and the enemies.
    /// </summary>
    public sealed class RoguelikeStatusLogic
    {
        private readonly RoguelikeDefinitionsManager _definitions;

        public RoguelikeStatusLogic(RoguelikeDefinitionsManager definitions)
        {
            _definitions = definitions;
        }

        /// <summary>Changes of the armor class from all statuses of the creature.</summary>
        public int GetArmorClass(RoguelikeCreatureState creature)
        {
            return creature.Statuses.Sum(status => Find(status)?.ArmorClass ?? 0);
        }

        /// <summary>Changes of the attack rolls from all statuses of the creature.</summary>
        public int GetAttackBonus(RoguelikeCreatureState creature)
        {
            return creature.Statuses.Sum(status => Find(status)?.AttackBonus ?? 0);
        }

        /// <summary>
        /// A second status of the same kind does not add up: the longer time is left.
        /// False when the creature is protected from the status.
        /// </summary>
        public bool TryApply(RoguelikeCreatureState creature, string statusId)
        {
            if (!_definitions.Statuses.TryGetValue(statusId, out RoguelikeStatusDef definition)
                || creature.Statuses.Exists(status => definition.BlockedBy.Contains(status.StatusId)))
                return false;

            RoguelikeStatusState current = creature.Statuses.Find(status => status.StatusId == statusId);
            if (current == null)
                creature.Statuses.Add(new RoguelikeStatusState { StatusId = statusId, TurnsLeft = definition.Turns, IsNew = true });
            else if (current.TurnsLeft < definition.Turns)
                current.TurnsLeft = definition.Turns;

            return true;
        }

        /// <summary>From an own skill or a potion.</summary>
        public void ApplyToHero(RoguelikeTurnContext context, string statusId)
        {
            if (!TryApply(context.Raid.Hero, statusId))
                return;

            // The turn that renews the status is not one of its turns either.
            context.Raid.Hero.Statuses.Find(status => status.StatusId == statusId).IsNew = true;
            context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.HeroStatusApplied, 0, statusId: statusId));
        }

        public bool IsStunned(RoguelikeCreatureState creature)
        {
            return creature.Statuses.Exists(status => Find(status)?.SkipsAction == true);
        }

        /// <summary>Spends one skipped action. False when the creature acts.</summary>
        public bool TrySkipAction(RoguelikeCreatureState creature)
        {
            RoguelikeStatusState stun = creature.Statuses.Find(status => Find(status)?.SkipsAction == true);
            if (stun == null)
                return false;

            Shorten(creature, stun);
            return true;
        }

        /// <summary>The end of a common turn. Skipped actions are counted apart, see <see cref="TrySkipAction"/>.</summary>
        /// <returns>Damage from the status.</returns>
        public int Tick(RoguelikeCreatureState creature, RoguelikeStatusState status, RoguelikeRandom random)
        {
            RoguelikeStatusDef definition = Find(status);
            if (definition == null)
            {
                creature.Statuses.Remove(status);
                return 0;
            }

            if (status.IsNew)
            {
                status.IsNew = false;
                return 0;
            }

            if (definition.SkipsAction)
                return 0;

            int damage = RoguelikeDamage.TryParse(definition.Damage, out RoguelikeDamage dice, out _) ? dice.Roll(random) : 0;
            Shorten(creature, status);
            return damage;
        }

        private void Shorten(RoguelikeCreatureState creature, RoguelikeStatusState status)
        {
            status.TurnsLeft = Mathf.Max(status.TurnsLeft - 1, 0);
            if (status.TurnsLeft > 0)
                return;

            creature.Statuses.Remove(status);
            string next = Find(status)?.NextStatus;
            if (next != null)
                TryApply(creature, next);
        }

        private RoguelikeStatusDef Find(RoguelikeStatusState status)
        {
            RoguelikeStatusDef definition = null;
            return status.StatusId != null && _definitions.Statuses.TryGetValue(status.StatusId, out definition) ? definition : null;
        }
    }
}
