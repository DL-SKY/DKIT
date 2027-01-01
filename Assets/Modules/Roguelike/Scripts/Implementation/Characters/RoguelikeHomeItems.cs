using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Scrolls and holy water at home. They work on things of every hired character and of the common inventory and take no turn.
    /// A character in a raid is not at home: neither its things can be used nor changed.
    /// </summary>
    public sealed class RoguelikeHomeItems
    {
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeDefinitionsManager _definitions;

        public RoguelikeHomeItems(RoguelikeStateManager stateManager, RoguelikeDefinitionsManager definitions)
        {
            _stateManager = stateManager;
            _definitions = definitions;
        }

        /// <summary>The thing may be in the common inventory or with any character at home. Null when there is no such thing.</summary>
        public RoguelikeItemTarget? Find(string itemUid)
        {
            return Find(_stateManager.State, itemUid);
        }

        /// <param name="firstCharacterId">Things of this character go first, the common inventory goes last.</param>
        public List<RoguelikeItemTarget> FindTargets(RoguelikeActivationKind kind, string firstCharacterId)
        {
            RoguelikeProfile profile = _stateManager.State;
            return GetCharacters(profile)
                .OrderBy(character => character.Id == firstCharacterId ? 0 : 1)
                .SelectMany(character => RoguelikeItemUse.FindTargets(kind, character, _definitions))
                .Concat(profile.Stash.Items
                    .Where(item => RoguelikeItemUse.Fits(kind, item, _definitions))
                    .Select(item => new RoguelikeItemTarget(item, null)))
                .ToList();
        }

        public bool TryApply(string sourceUid, string targetUid)
        {
            return CanApply(_stateManager.State, sourceUid, targetUid) && _stateManager.ApplyItemAtHome(this, sourceUid, targetUid);
        }

        public bool CanApply(RoguelikeProfile profile, string sourceUid, string targetUid)
        {
            RoguelikeItemTarget? source = Find(profile, sourceUid);
            RoguelikeItemTarget? target = Find(profile, targetUid);
            if (source == null || target == null)
                return false;

            RoguelikeItemDef definition = FindDefinition(source.Value.Item);
            RoguelikeCharacterState owner = source.Value.Owner;
            return RoguelikeItemUse.NeedsTarget(definition)
                && (owner == null || definition.IsFor(owner.ClassId, owner.RaceId))
                && RoguelikeItemUse.Fits(definition.Activation.Kind, target.Value.Item, _definitions);
        }

        /// <summary>Spends one piece. It changes the profile, so only a state-action may call it.</summary>
        public void Apply(RoguelikeProfile profile, string sourceUid, string targetUid)
        {
            RoguelikeItemTarget source = Find(profile, sourceUid).Value;
            RoguelikeItemUse.Apply(FindDefinition(source.Item).Activation.Kind, Find(profile, targetUid).Value.Item, _definitions);
            source.Item.Count--;
            if (source.Item.Count <= 0)
                (source.Owner?.Items ?? profile.Stash.Items).Remove(source.Item);
        }

        private RoguelikeItemDef FindDefinition(RoguelikeItemState item)
        {
            return item.ItemId != null && _definitions.Items.TryGetValue(item.ItemId, out RoguelikeItemDef definition) ? definition : null;
        }

        private static RoguelikeItemTarget? Find(RoguelikeProfile profile, string itemUid)
        {
            if (itemUid == null)
                return null;

            foreach (RoguelikeCharacterState character in GetCharacters(profile))
            {
                RoguelikeItemState item = character.FindItem(itemUid);
                if (item != null)
                    return new RoguelikeItemTarget(item, character);
            }

            RoguelikeItemState stored = profile.Stash.FindItem(itemUid);
            return stored == null ? (RoguelikeItemTarget?)null : new RoguelikeItemTarget(stored, null);
        }

        private static IEnumerable<RoguelikeCharacterState> GetCharacters(RoguelikeProfile profile)
        {
            return profile.Characters.Where(character => character.Id != profile.Raid?.CharacterId);
        }
    }
}
