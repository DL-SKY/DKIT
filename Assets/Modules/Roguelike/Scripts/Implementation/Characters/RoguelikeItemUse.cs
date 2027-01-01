using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Items that are applied to other items: a scroll of identification and holy water.
    /// The player always chooses the target in a window of its own. A new kind needs a line in every method here,
    /// a text in RoguelikeItemDescriber.GetNoTargetKey and a command of the hero for a raid.
    /// </summary>
    public static class RoguelikeItemUse
    {
        public static bool NeedsTarget(RoguelikeItemDef definition)
        {
            return definition?.Activation != null
                && (definition.Activation.Kind == RoguelikeActivationKind.Identify || definition.Activation.Kind == RoguelikeActivationKind.RemoveCurse);
        }

        /// <summary>It looks only at what the player knows: the list of targets must not give a hidden curse away.</summary>
        public static bool Fits(RoguelikeActivationKind kind, RoguelikeItemState target, RoguelikeDefinitionsManager definitions)
        {
            switch (kind)
            {
                case RoguelikeActivationKind.Identify:
                    return RoguelikeItemProperties.HasUnknown(target, definitions);
                case RoguelikeActivationKind.RemoveCurse:
                    return RoguelikeItemProperties.IsKnownCursed(target, definitions);
                default:
                    return false;
            }
        }

        /// <summary>It changes the profile, so only state-actions may call it. The target must fit.</summary>
        public static void Apply(RoguelikeActivationKind kind, RoguelikeItemState target, RoguelikeDefinitionsManager definitions)
        {
            switch (kind)
            {
                case RoguelikeActivationKind.Identify:
                    RoguelikeItemProperties.LearnAll(target, definitions);
                    break;
                case RoguelikeActivationKind.RemoveCurse:
                    RoguelikeItemProperties.RemoveCurse(target, definitions);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        /// <summary>What the character has. Worn things go first.</summary>
        public static IEnumerable<RoguelikeItemTarget> FindTargets(
            RoguelikeActivationKind kind, RoguelikeCharacterState character, RoguelikeDefinitionsManager definitions)
        {
            return character.Items
                .Where(item => Fits(kind, item, definitions))
                .Select(item => new RoguelikeItemTarget(item, character))
                .OrderBy(target => target.IsWorn ? 0 : 1);
        }
    }
}
