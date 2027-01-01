using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Moves every unequipped thing of a character to the common inventory. Not possible in a raid.
    /// What does not fit stays in the backpack.
    /// </summary>
    public sealed class StoreRoguelikeUnequippedItemsStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeStashLogic _logic;
        private readonly string _characterId;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public StoreRoguelikeUnequippedItemsStateAction(RoguelikeStashLogic logic, string characterId)
        {
            _logic = logic;
            _characterId = characterId;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            RoguelikeCharacterState character = state.FindCharacter(_characterId);
            if (character == null || state.Raid?.CharacterId == _characterId)
                return StateActionValidationResult.Fail($"Character '{_characterId}' is not at home.");

            return _logic.CanStoreUnequipped(state, character)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail("The common inventory is full.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            _logic.StoreUnequipped(state, state.FindCharacter(_characterId));
        }
    }
}
