using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// A character leaves forever. Things with a price go to the common inventory in backpack order, as far as they fit.
    /// </summary>
    public sealed class DismissRoguelikeCharacterStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeStashLogic _logic;
        private readonly string _characterId;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public DismissRoguelikeCharacterStateAction(RoguelikeStashLogic logic, string characterId)
        {
            _logic = logic;
            _characterId = characterId;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            RoguelikeCharacterState character = state.FindCharacter(_characterId);
            if (character == null || state.Raid?.CharacterId == _characterId)
                return StateActionValidationResult.Fail($"Character '{_characterId}' is not at home.");

            return StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            RoguelikeCharacterState character = state.FindCharacter(_characterId);
            foreach (RoguelikeItemState item in character.Items.Where(_logic.HasPrice).ToList())
                _logic.Store(state, character, item.Uid);

            state.Characters.Remove(character);
        }
    }
}
