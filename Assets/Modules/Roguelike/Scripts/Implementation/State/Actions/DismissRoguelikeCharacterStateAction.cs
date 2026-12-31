using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// A character leaves forever. Everything it has goes to the common inventory, except worn cursed things.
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

            return _logic.CanStoreAll(state, character)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail("There is no place for the things of the character.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            RoguelikeCharacterState character = state.FindCharacter(_characterId);
            foreach (RoguelikeItemState item in character.Items.Where(item => !_logic.IsHeld(character, item.Uid)).ToList())
                _logic.Store(state, character, item.Uid);

            state.Characters.Remove(character);
        }
    }
}
