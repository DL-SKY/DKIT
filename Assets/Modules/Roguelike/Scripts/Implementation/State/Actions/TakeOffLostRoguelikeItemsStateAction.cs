using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Moves items that may not be worn any more to the backpack, see <see cref="RoguelikeEquipmentRules.FindLost"/>, for characters and candidates.
    /// An item that takes more slots than before stays on if they are free.
    /// </summary>
    public sealed class TakeOffLostRoguelikeItemsStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeEquipmentRules _rules;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public TakeOffLostRoguelikeItemsStateAction(RoguelikeEquipmentRules rules)
        {
            _rules = rules;
        }

        public bool HasWork(RoguelikeProfile state)
        {
            return GetCharacters(state).Any(character => _rules.FindLost(character).Count > 0 || _rules.FindMisplaced(character).Count > 0);
        }

        public override void Execute(RoguelikeProfile state)
        {
            foreach (RoguelikeCharacterState character in GetCharacters(state))
            {
                foreach (string itemUid in _rules.FindLost(character))
                    RoguelikeEquipmentRules.TakeOff(character, itemUid);

                foreach (string itemUid in _rules.FindMisplaced(character))
                    _rules.PutAgain(character, itemUid);
            }

            // What was taken off could give health.
            int? maxHealth = state.Raid?.Hero == null ? null : _rules.GetMaxHealth(state.FindCharacter(state.Raid.CharacterId));
            if (maxHealth.HasValue && state.Raid.Hero.Health > maxHealth.Value)
                state.Raid.Hero.Health = maxHealth.Value;
        }

        private static IEnumerable<RoguelikeCharacterState> GetCharacters(RoguelikeProfile state)
        {
            return state.Characters.Concat(state.Candidates ?? new List<RoguelikeCharacterState>());
        }
    }
}
